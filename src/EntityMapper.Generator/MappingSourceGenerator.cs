using EntityMapper.Generator.Enums;
using EntityMapper.Generator.Functions;
using EntityMapper.Generator.Generations;
using EntityMapper.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Immutable;

namespace EntityMapper.Generator
{
    [Generator]
    public sealed class MappingSourceGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<RepositoryInfo> repositories = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is InterfaceDeclarationSyntax { BaseList.Types.Count: > 0 } iface
                                    && iface.Identifier.Text.EndsWith("Repository", StringComparison.Ordinal),
                static (ctx, _) => MapperFunctions.TryInspectRepository((InterfaceDeclarationSyntax)ctx.Node, ctx.SemanticModel))
                .Where(static info => info.HasValue)
                .Select(static (info, _) => info!.Value);

            IncrementalValuesProvider<MapperInfo> mappers = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Create" } },
                static (ctx, _) => MapperFunctions.TryInspectMapper((InvocationExpressionSyntax)ctx.Node, ctx.SemanticModel))
                .Where(static info => info.HasValue)
                .Select(static (info, _) => info!.Value);

            // Emit per-repository proxy, extensions, and diagnostics without Collect().
            context.RegisterSourceOutput(repositories, static (source, repo) =>
            {
                foreach (DiagnosticReport report in repo.Diagnostics)
                    ReportDiagnostic(source, report);

                if (repo.Kind == RepositoryKind.Unknown || string.IsNullOrEmpty(repo.ProxyClassName))
                    return;

                string filePrefix = $"{repo.Namespace}.{repo.InterfaceName}".Replace('<', '_').Replace('>', '_');
                source.AddSource($"{filePrefix}.MapProxy.g.cs", GenerateRepositoryMapProxy.Generate(repo));
                source.AddSource($"{filePrefix}.MapExtensions.g.cs", GenerateRepositoryMapExtensions.Generate(repo));
            });

            // Emit per-mapper diagnostics without Collect().
            context.RegisterSourceOutput(mappers, static (source, mapper) =>
            {
                if (mapper.Diagnostic.HasValue)
                    ReportDiagnostic(source, mapper.Diagnostic.Value);
            });

            IncrementalValueProvider<bool> hasRepositoryOptions = context.CompilationProvider
                .Select(static (compilation, _) => compilation.GetTypeByMetadataName("EntityMapper.Core.Models.RepositoryOptions") is not null);

            context.RegisterSourceOutput(repositories.Collect().Combine(hasRepositoryOptions), static (source, pair) =>
            {
                ImmutableArray<RepositoryInfo> allRepos = pair.Left;
                bool canEmitRegistry = pair.Right;

                if (!canEmitRegistry || allRepos.IsEmpty)
                    return;

                source.AddSource("GeneratedRepositoryRegistry.g.cs", GenerateServiceRegistrations.Generate(allRepos));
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
    }
}
