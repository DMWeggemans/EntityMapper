using EntityMapper.Generator.Diagnostics;
using EntityMapper.Generator.Enums;
using EntityMapper.Generator.Functions;
using EntityMapper.Generator.Generations;
using EntityMapper.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace EntityMapper.Generator
{
    /// <summary>
    /// Incremental Roslyn source generator that discovers repositories, templates, and <c>Mapper.Create</c>
    /// calls, reports <c>EM0001</c>–<c>EM0009</c> diagnostics, and emits proxy and extension types.
    /// </summary>
    [Generator]
    public sealed class MappingSourceGenerator : IIncrementalGenerator
    {
        /// <summary>
        /// Registers syntax/compilation providers and source-output callbacks for the generator.
        /// </summary>
        /// <param name="context">Incremental generator initialization context.</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValueProvider<(RepositoryTemplateInfo Template, ImmutableArray<Diagnostic> Diagnostics)> templateProvider =
                context.CompilationProvider.Select(static (compilation, _) =>
                {
                    List<Diagnostic> diagnostics = new();
                    RepositoryTemplateInfo template = MapperFunctions.TryInspectTemplate(compilation, diagnostics);
                    return (template, diagnostics.ToImmutableArray());
                });

            context.RegisterSourceOutput(templateProvider, static (source, pair) =>
            {
                foreach (Diagnostic diagnostic in pair.Diagnostics)
                    source.ReportDiagnostic(diagnostic);
            });

            IncrementalValuesProvider<(InterfaceDeclarationSyntax Node, SemanticModel Model)> interfaceCandidates =
                context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is InterfaceDeclarationSyntax,
                    static (ctx, _) => ((InterfaceDeclarationSyntax)ctx.Node, ctx.SemanticModel));

            IncrementalValuesProvider<RepositoryInfo> interfaceRepositories = interfaceCandidates
                .Combine(templateProvider)
                .Select(static (pair, _) =>
                {
                    (InterfaceDeclarationSyntax node, SemanticModel model) = pair.Left;
                    RepositoryTemplateInfo template = pair.Right.Template;
                    return MapperFunctions.TryInspectRepository(node, model, template);
                })
                .Where(static info => info.HasValue)
                .Select(static (info, _) => info!.Value);

            IncrementalValuesProvider<(ClassDeclarationSyntax Node, SemanticModel Model)> classCandidates =
                context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                    static (ctx, _) => ((ClassDeclarationSyntax)ctx.Node, ctx.SemanticModel));

            IncrementalValuesProvider<RepositoryInfo> classRepositories = classCandidates
                .Combine(templateProvider)
                .Select(static (pair, _) =>
                {
                    (ClassDeclarationSyntax node, SemanticModel model) = pair.Left;
                    RepositoryTemplateInfo template = pair.Right.Template;
                    return MapperFunctions.TryInspectConcreteRepository(node, model, template);
                })
                .Where(static info => info.HasValue)
                .Select(static (info, _) => info!.Value);

            IncrementalValuesProvider<MapperInfo> mappers = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Create" } },
                static (ctx, _) => MapperFunctions.TryInspectMapper((InvocationExpressionSyntax)ctx.Node, ctx.SemanticModel))
                .Where(static info => info.HasValue)
                .Select(static (info, _) => info!.Value);

            // Caller-side EM0004 / EM0005 checks on direct concrete repository .Map(...) calls.
            IncrementalValuesProvider<ImmutableArray<Diagnostic>> callDiagnostics = context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Map" } },
                    static (ctx, _) => (InvocationExpressionSyntax)ctx.Node)
                .Combine(context.CompilationProvider)
                .Combine(templateProvider)
                .Select(static (tuple, _) =>
                {
                    InvocationExpressionSyntax mapInvocation = tuple.Left.Left;
                    Compilation compilation = tuple.Left.Right;
                    RepositoryTemplateInfo template = tuple.Right.Template;

                    SemanticModel model = compilation.GetSemanticModel(mapInvocation.SyntaxTree);
                    if (mapInvocation.Expression is not MemberAccessExpressionSyntax mapAccess)
                        return ImmutableArray<Diagnostic>.Empty;

                    if (model.GetTypeInfo(mapAccess.Expression).Type is not INamedTypeSymbol receiverType)
                        return ImmutableArray<Diagnostic>.Empty;

                    IMethodSymbol? chainedMethod = null;
                    Location? methodLocation = null;

                    if (mapInvocation.Parent is MemberAccessExpressionSyntax chainedAccess &&
                        chainedAccess.Parent is InvocationExpressionSyntax chainedInvocation)
                    {
                        chainedMethod = model.GetSymbolInfo(chainedInvocation).Symbol as IMethodSymbol;
                        methodLocation = chainedInvocation.GetLocation();
                    }

                    List<Diagnostic> diags = new();
                    MapperFunctions.ValidateDirectConcreteInvocation(
                        receiverType,
                        chainedMethod,
                        mapInvocation.GetLocation(),
                        methodLocation,
                        template,
                        diags);

                    return diags.ToImmutableArray();
                });

            context.RegisterSourceOutput(callDiagnostics, static (source, diags) =>
            {
                foreach (Diagnostic diagnostic in diags)
                    source.ReportDiagnostic(diagnostic);
            });

            // Emit per-repository proxy, extensions, and diagnostics without Collect().
            context.RegisterSourceOutput(interfaceRepositories, static (source, repo) => EmitRepository(source, repo));
            context.RegisterSourceOutput(classRepositories, static (source, repo) =>
            {
                foreach (DiagnosticReport report in repo.Diagnostics)
                    ReportDiagnostic(source, report);
            });

            // Emit per-mapper diagnostics without Collect().
            context.RegisterSourceOutput(mappers, static (source, mapper) =>
            {
                if (mapper.Diagnostic.HasValue)
                    ReportDiagnostic(source, mapper.Diagnostic.Value);
            });

            IncrementalValueProvider<bool> hasRepositoryOptions = context.CompilationProvider
                .Select(static (compilation, _) => compilation.GetTypeByMetadataName("EntityMapper.Core.Models.RepositoryOptions") is not null);

            context.RegisterSourceOutput(
                interfaceRepositories.Collect().Combine(hasRepositoryOptions),
                static (source, pair) =>
                {
                    ImmutableArray<RepositoryInfo> ifaceRepos = pair.Left;
                    bool canEmitRegistry = pair.Right;

                    if (ifaceRepos.IsEmpty)
                        return;

                    ReportDuplicateExtensionClasses(source, ifaceRepos, RepositoryKind.Custom);

                    if (!canEmitRegistry)
                        return;

                    source.AddSource("GeneratedRepositoryRegistry.g.cs", GenerateServiceRegistrations.Generate(ifaceRepos));
                });

            context.RegisterSourceOutput(
                classRepositories.Collect(),
                static (source, classRepos) =>
                {
                    if (classRepos.IsEmpty)
                        return;

                    ReportDuplicateExtensionClasses(source, classRepos, RepositoryKind.Custom);
                });

            context.RegisterSourceOutput(mappers.Collect(), static (source, allMappers) =>
            {
                if (allMappers.IsEmpty)
                    return;

                source.AddSource("GeneratedMapperRegistry.g.cs", GenerateMappingConfiguration.Generate(allMappers));
            });
        }

        private static void ReportDiagnostic(SourceProductionContext context, DiagnosticReport report)
        {
            Diagnostic diagnostic = report.Arg3 is not null
                ? Diagnostic.Create(report.Descriptor, report.Location, report.Arg1, report.Arg2, report.Arg3)
                : Diagnostic.Create(report.Descriptor, report.Location, report.Arg1, report.Arg2);

            context.ReportDiagnostic(diagnostic);
        }

        private static void EmitRepository(SourceProductionContext source, RepositoryInfo repo)
        {
            foreach (DiagnosticReport report in repo.Diagnostics)
                ReportDiagnostic(source, report);

            if (repo.Kind == RepositoryKind.Unknown || string.IsNullOrEmpty(repo.ProxyClassName))
                return;

            string filePrefix = $"{repo.Namespace}.{repo.ProxyClassName}".Replace('<', '_').Replace('>', '_');
            source.AddSource($"{filePrefix}.MapProxy.g.cs", GenerateRepositoryMapProxy.Generate(repo));
            source.AddSource($"{filePrefix}.MapExtensions.g.cs", GenerateRepositoryMapExtensions.Generate(repo));
        }

        private static void ReportDuplicateExtensionClasses(SourceProductionContext source, ImmutableArray<RepositoryInfo> repositories, RepositoryKind expectedKind)
        {
            Dictionary<string, RepositoryInfo> seenExtensions = new(StringComparer.Ordinal);
            HashSet<string> seenRepos = new(StringComparer.Ordinal);
            HashSet<string> reportedPairs = new(StringComparer.Ordinal);

            foreach (RepositoryInfo repo in repositories)
            {
                if (repo.Kind == RepositoryKind.Unknown || repo.Kind != expectedKind || string.IsNullOrEmpty(repo.ExtensionsClassName))
                    continue;

                string repoKey = $"{repo.Namespace}.{repo.InterfaceName}|{repo.ExtensionsClassName}";
                if (!seenRepos.Add(repoKey))
                    continue;

                if (!seenExtensions.TryGetValue(repo.ExtensionsClassName, out RepositoryInfo existing))
                {
                    seenExtensions[repo.ExtensionsClassName] = repo;
                    continue;
                }

                string first = $"{existing.Namespace}.{existing.InterfaceName}";
                string second = $"{repo.Namespace}.{repo.InterfaceName}";
                string pairKey = $"{repo.ExtensionsClassName}|{first}|{second}";
                if (!reportedPairs.Add(pairKey))
                    continue;

                source.ReportDiagnostic(Diagnostic.Create(
                    MappingDiagnostics.DuplicateRepositoryExtensionClass,
                    Location.None,
                    repo.ExtensionsClassName,
                    first,
                    second));
            }
        }
    }
}