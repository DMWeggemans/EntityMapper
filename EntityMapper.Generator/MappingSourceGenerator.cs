using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Functions;
using EntityMapper.Generator.Models;
using EntityMapper.Generator.Enums;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using System.Linq;
using EntityMapper.Generator.Extensions;

namespace EntityMapper.Generator
{
    [Generator]
    public sealed partial class MappingSourceGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValueProvider<ImmutableArray<RepositoryInfo>> repositories = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax,
                static (context, _) => MapperFunctions.TryInspectRepository((ClassDeclarationSyntax) context.Node, context.SemanticModel)
            ).Where(static info => info is not null).Select(static (info, _) => info!.Value).Collect();

            IncrementalValueProvider<ImmutableArray<MapperInfo>> mappers = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is InvocationExpressionSyntax,
                static (context, _) => MapperFunctions.TryInspectMapper((InvocationExpressionSyntax) context.Node, context.SemanticModel)
            ).Where(static info => info is not null).Select(static (info, _) => info!.Value).Collect();

            context.RegisterSourceOutput(repositories, static (source, repositories) =>
            {
                source.AddSource(
                    "GeneratedRepositoryRegistry.g.cs",
                    GenerateServiceRegistrations.Generate(repositories)
                );
            });

            context.RegisterSourceOutput(mappers, static (source, mappers) =>
            {
                source.AddSource(
                    "GeneratedMapperExtensions.g.cs",
                    GenerateMappingConfiguration.Generate(mappers)
                );
            });
        }
    }
}
