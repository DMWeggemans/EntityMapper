using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Generations;
using EntityMapper.Generator.Diagnostics;
using EntityMapper.Generator.Functions;
using EntityMapper.Generator.Models;
using EntityMapper.Generator.Enums;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace EntityMapper.Generator
{
    /// <summary>
    /// Incremental Roslyn source generator that inspects repositories, templates, and <c>Mapper.Create</c> calls,
    /// reports <c>EM0001</c>–<c>EM0009</c> diagnostics, and emits internal proxy and extension types.
    /// </summary>
    [Generator]
    public sealed class MappingSourceGenerator : IIncrementalGenerator
    {
        /// <summary>
        /// Registers incremental syntax/compilation providers and source-output callbacks.
        /// </summary>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValueProvider<bool> isDisabledByMsBuild = context.AnalyzerConfigOptionsProvider
                .Select(static (optionsProvider, _) => optionsProvider.GlobalOptions.TryGetValue("build_property.EntityMapper_DisableGenerator", out string? value) && string.Equals(value, "true", StringComparison.OrdinalIgnoreCase));

            IncrementalValueProvider<(RepositoryTemplateInfo Template, ImmutableArray<Diagnostic> Diagnostics)> templateProvider = context.CompilationProvider.Select(static (compilation, _) =>
            {
                List<Diagnostic> diagnostics = [];
                RepositoryTemplateInfo template = MapperFunctions.TryInspectTemplate(compilation, diagnostics);
                return (template, diagnostics.ToImmutableArray());
            });

            context.RegisterSourceOutput(templateProvider.Combine(isDisabledByMsBuild), static (sourceContext, pair) =>
            {
                if (pair.Right)
                    return;

                foreach (Diagnostic diagnostic in pair.Left.Diagnostics)
                    sourceContext.ReportDiagnostic(diagnostic);
            });

            IncrementalValuesProvider<(InterfaceDeclarationSyntax Node, SemanticModel Model)> interfaceCandidates = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is InterfaceDeclarationSyntax,
                static (syntaxContext, _) => ((InterfaceDeclarationSyntax)syntaxContext.Node, syntaxContext.SemanticModel)
            );

            IncrementalValuesProvider<RepositoryInfo> interfaceRepositories = interfaceCandidates
                .Combine(templateProvider)
                .Select(static (pair, _) => MapperFunctions.TryInspectRepository(pair.Left.Node, pair.Left.Model, pair.Right.Template))
                .Where(static info => info.HasValue)
                .Select(static (info, _) => info!.Value);

            IncrementalValuesProvider<(ClassDeclarationSyntax Node, SemanticModel Model)> classCandidates = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                static (syntaxContext, _) => ((ClassDeclarationSyntax)syntaxContext.Node, syntaxContext.SemanticModel)
            );

            IncrementalValuesProvider<RepositoryInfo> classRepositories = classCandidates
                .Combine(templateProvider)
                .Select(static (pair, _) => MapperFunctions.TryInspectConcreteRepository(pair.Left.Node, pair.Left.Model, pair.Right.Template))
                .Where(static info => info.HasValue)
                .Select(static (info, _) => info!.Value);

            IncrementalValuesProvider<MapperInfo> mappers = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Create" } },
                static (syntaxContext, _) => MapperFunctions.TryInspectMapper((InvocationExpressionSyntax)syntaxContext.Node, syntaxContext.SemanticModel)
            )
                .Where(static info => info.HasValue)
                .Select(static (info, _) => info!.Value);

            IncrementalValuesProvider<ImmutableArray<Diagnostic>> callDiagnostics = context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Map" } },
                    static (syntaxContext, _) => (InvocationExpressionSyntax)syntaxContext.Node
            )
                .Combine(context.CompilationProvider)
                .Combine(templateProvider)
                .Select(static (tuple, _) =>
                {
                    InvocationExpressionSyntax mapInvocation = tuple.Left.Left;
                    Compilation compilation = tuple.Left.Right;
                    RepositoryTemplateInfo template = tuple.Right.Template;

                    SemanticModel semanticModel = compilation.GetSemanticModel(mapInvocation.SyntaxTree);
                    if (mapInvocation.Expression is not MemberAccessExpressionSyntax mapAccess)
                        return [];

                    if (semanticModel.GetTypeInfo(mapAccess.Expression).Type is not INamedTypeSymbol receiverType)
                        return [];

                    IMethodSymbol? chainedMethod = null;
                    Location? methodLocation = null;

                    if (mapInvocation.Parent is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax chainedInvocation })
                    {
                        chainedMethod = semanticModel.GetSymbolInfo(chainedInvocation).Symbol as IMethodSymbol;
                        methodLocation = chainedInvocation.GetLocation();
                    }

                    List<Diagnostic> diagnostics = [];
                    MapperFunctions.ValidateDirectConcreteInvocation(receiverType, chainedMethod, mapInvocation.GetLocation(), methodLocation, template, diagnostics);
                    return diagnostics.ToImmutableArray();
                });

            IncrementalValuesProvider<RepositoryInfo> referencedInterfaceRepositories = context.CompilationProvider
                .Combine(templateProvider)
                .SelectMany(static (pair, _) =>
                {
                    Compilation compilation = pair.Left;
                    RepositoryTemplateInfo template = pair.Right.Template;

                    ImmutableArray<RepositoryInfo>.Builder results = ImmutableArray.CreateBuilder<RepositoryInfo>();
                    HashSet<IAssemblySymbol> seenAssemblies = [with(SymbolEqualityComparer.Default)];
                    HashSet<string> seenInterfaces = [with(StringComparer.Ordinal)];

                    foreach (MetadataReference reference in compilation.References)
                    {
                        if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly)
                            continue;

                        if (!seenAssemblies.Add(assembly) || SymbolEqualityComparer.Default.Equals(assembly, compilation.Assembly))
                            continue;

                        if (assembly.Name.StartsWith("System", StringComparison.Ordinal)
                            || assembly.Name.StartsWith("Microsoft", StringComparison.Ordinal)
                            || assembly.Name.StartsWith("EntityMapper.", StringComparison.Ordinal)
                            || assembly.Name == "EntityMapper"
                            || assembly.Name is "netstandard" or "mscorlib" or "WindowsBase")
                            continue;

                        foreach (INamedTypeSymbol type in GetAllTypes(assembly.GlobalNamespace))
                        {
                            if (type.TypeKind != TypeKind.Interface || type.DeclaredAccessibility != Accessibility.Public)
                                continue;

                            bool openGen = type.IsGenericType && type.TypeArguments.Any(static t => t.TypeKind == TypeKind.TypeParameter);
                            if (openGen)
                                continue;

                            RepositoryInfo? info = MapperFunctions.TryInspectRepositorySymbol(type, compilation, Location.None, template);
                            if (!info.HasValue || info.Value.Kind == RepositoryKind.Unknown)
                                continue;

                            if (!seenInterfaces.Add(info.Value.FullyQualifiedInterfaceName))
                                continue;

                            results.Add(info.Value);
                        }
                    }

                    return results.ToImmutable();
                });

            IncrementalValueProvider<ImmutableArray<RepositoryInfo>> allInterfaceRepositories = interfaceRepositories
                .Collect()
                .Combine(referencedInterfaceRepositories.Collect())
                .Select(static (pair, _) =>
                {
                    ImmutableArray<RepositoryInfo>.Builder merged = ImmutableArray.CreateBuilder<RepositoryInfo>();
                    HashSet<string> seen = [with(StringComparer.Ordinal)];

                    foreach (RepositoryInfo repo in pair.Left)
                    {
                        if (seen.Add(repo.FullyQualifiedInterfaceName))
                            merged.Add(repo);
                    }

                    foreach (RepositoryInfo repo in pair.Right)
                    {
                        if (seen.Add(repo.FullyQualifiedInterfaceName))
                            merged.Add(repo);
                    }

                    return merged.ToImmutable();
                });

            context.RegisterSourceOutput(allInterfaceRepositories.Combine(isDisabledByMsBuild), static (sourceContext, pair) =>
            {
                if (pair.Right)
                    return;

                foreach (RepositoryInfo repo in pair.Left)
                    EmitRepository(sourceContext, repo);
            });

            context.RegisterSourceOutput(callDiagnostics.Combine(isDisabledByMsBuild), static (sourceContext, pair) =>
            {
                if (pair.Right)
                    return;

                foreach (Diagnostic diagnostic in pair.Left)
                    sourceContext.ReportDiagnostic(diagnostic);
            });

            context.RegisterSourceOutput(classRepositories.Combine(isDisabledByMsBuild), static (sourceContext, pair) =>
            {
                if (pair.Right)
                    return;

                foreach (DiagnosticReport report in pair.Left.Diagnostics)
                    ReportDiagnostic(sourceContext, report);
            });

            context.RegisterSourceOutput(mappers.Combine(isDisabledByMsBuild), static (sourceContext, pair) =>
            {
                if (!pair.Right && pair.Left.Diagnostic.HasValue)
                    ReportDiagnostic(sourceContext, pair.Left.Diagnostic.Value);
            });

            IncrementalValueProvider<bool> hasRepositoryOptions = context.CompilationProvider
                .Select(static (compilation, _) => compilation.GetTypeByMetadataName("EntityMapper.Core.Options.RepositoryOptions") is not null);

            context.RegisterSourceOutput(allInterfaceRepositories.Combine(hasRepositoryOptions).Combine(isDisabledByMsBuild), static (sourceContext, tuple) =>
            {
                if (tuple.Right)
                    return;

                ImmutableArray<RepositoryInfo> interfaceRepos = tuple.Left.Left;
                bool canEmitRegistry = tuple.Left.Right;
                if (interfaceRepos.IsEmpty)
                    return;

                ReportDuplicateExtensionClasses(sourceContext, interfaceRepos, RepositoryKind.Custom);
                if (canEmitRegistry)
                    sourceContext.AddSource("GeneratedRepositoryRegistry.g.cs", GenerateServiceRegistrations.Generate(interfaceRepos));
            });

            context.RegisterSourceOutput(classRepositories.Collect().Combine(isDisabledByMsBuild), static (sourceContext, pair) =>
            {
                if (!pair.Right && !pair.Left.IsEmpty)
                    ReportDuplicateExtensionClasses(sourceContext, pair.Left, RepositoryKind.Custom);
            });

            context.RegisterSourceOutput(mappers.Collect().Combine(isDisabledByMsBuild), static (sourceContext, pair) =>
            {
                if (!pair.Right && !pair.Left.IsEmpty)
                    sourceContext.AddSource("GeneratedMapperRegistry.g.cs", GenerateMappingConfiguration.Generate(pair.Left));
            });
        }

        private static void ReportDiagnostic(SourceProductionContext sourceContext, DiagnosticReport report)
        {
            Diagnostic diagnostic = report.ArgumentThree is not null
                ? Diagnostic.Create(report.Descriptor, report.Location, report.ArgumentOne, report.ArgumentTwo, report.ArgumentThree)
                : Diagnostic.Create(report.Descriptor, report.Location, report.ArgumentOne, report.ArgumentTwo);

            sourceContext.ReportDiagnostic(diagnostic);
        }

        private static void EmitRepository(SourceProductionContext sourceContext, RepositoryInfo repository)
        {
            foreach (DiagnosticReport report in repository.Diagnostics)
                ReportDiagnostic(sourceContext, report);

            if (repository.Kind == RepositoryKind.Unknown || string.IsNullOrEmpty(repository.ProxyClassName))
                return;

            string filePrefix = $"{repository.NamespaceName}.{repository.ProxyClassName}".Replace('<', '_').Replace('>', '_');
            sourceContext.AddSource($"{filePrefix}.MapProxy.g.cs", GenerateRepositoryMapProxy.Generate(repository));
            sourceContext.AddSource($"{filePrefix}.MapExtensions.g.cs", GenerateRepositoryMapExtensions.Generate(repository));
        }

        private static void ReportDuplicateExtensionClasses(SourceProductionContext sourceContext, ImmutableArray<RepositoryInfo> repositories, RepositoryKind expectedKind)
        {
            Dictionary<string, RepositoryInfo> seenExtensions = [with(StringComparer.Ordinal)];
            HashSet<string> seenRepositories = [with(StringComparer.Ordinal)];
            HashSet<string> reportedPairs = [with(StringComparer.Ordinal)];

            foreach (RepositoryInfo repository in repositories)
            {
                if (repository.Kind != expectedKind || string.IsNullOrEmpty(repository.ExtensionsClassName))
                    continue;

                string repositoryKey = $"{repository.NamespaceName}.{repository.InterfaceName}|{repository.ExtensionsClassName}";
                if (!seenRepositories.Add(repositoryKey))
                    continue;

                if (!seenExtensions.TryGetValue(repository.ExtensionsClassName, out RepositoryInfo existingRepository))
                {
                    seenExtensions[repository.ExtensionsClassName] = repository;
                    continue;
                }

                string first = $"{existingRepository.NamespaceName}.{existingRepository.InterfaceName}";
                string second = $"{repository.NamespaceName}.{repository.InterfaceName}";
                string pairKey = $"{repository.ExtensionsClassName}|{first}|{second}";
                if (!reportedPairs.Add(pairKey))
                    continue;

                sourceContext.ReportDiagnostic(Diagnostic.Create(MappingDiagnostics.DuplicateRepositoryExtensionClass, Location.None, repository.ExtensionsClassName, first, second));
            }
        }

        private static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol rootNamespace)
        {
            foreach (INamedTypeSymbol type in rootNamespace.GetTypeMembers())
                yield return type;

            foreach (INamespaceSymbol childNamespace in rootNamespace.GetNamespaceMembers())
            {
                foreach (INamedTypeSymbol nestedType in GetAllTypes(childNamespace))
                    yield return nestedType;
            }
        }
    }
}
