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
            IncrementalValuesProvider<bool> calls = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is InvocationExpressionSyntax invocation && invocation.Expression.ToString().Contains("UseGenericRepository"),
                static (context, _) => ((InvocationExpressionSyntax) context.Node).ToString().Contains("UseMapping()")
            );

            IncrementalValuesProvider<RepositoryInfo> types = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                static (context, _) => MapperFunctions.InspectClass((ClassDeclarationSyntax) context.Node, context.SemanticModel)
            ).Where(static info => info is not null).Select(static (info, _) => info!.Value);

            IncrementalValueProvider<(ImmutableArray<bool>, ImmutableArray<RepositoryInfo>)> combinations = calls.Collect().Combine(types.Collect());

            context.RegisterSourceOutput(combinations, static (context, data) =>
            {
                (ImmutableArray<bool> calls, ImmutableArray<RepositoryInfo> classes) = data;
                if (calls.IsEmpty)
                    return;

                bool usesMapping = calls.Any(isEnabled => isEnabled);

                RepositoryInfo genericImplementation = classes.FirstOrDefault(info => info.Kind == RepositoryKind.GenericImplementation);
                RepositoryInfo genericInterface = classes.FirstOrDefault(info => info.Kind == RepositoryKind.GenericInterface);
                ImmutableArray<RepositoryInfo> customRepositories = classes.Where(info => info.Kind == RepositoryKind.CustomRepository).Distinct().ToImmutableArray();

                context.AddSource("GeneratedServiceRegistrations.g.cs", GenerateServiceRegistrations.Build(genericInterface.FullName, genericImplementation.FullName, customRepositories));
                context.AddSource("GeneratedMappingConfiguration.g.cs", GenerateMappingConfiguration.Build(usesMapping));
            });
        }
    }
}
