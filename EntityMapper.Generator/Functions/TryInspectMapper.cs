using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Models;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using System.Linq;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static MapperInfo? TryInspectMapper(InvocationExpressionSyntax node, SemanticModel model)
        {
            if (node.Expression is not GenericNameSyntax generic || generic.Identifier.Text != "Mapper" || generic.TypeArgumentList.Arguments.Count != 2)
                return null;

            string sourceType = model.GetTypeInfo(generic.TypeArgumentList.Arguments[0]).Type?.ToDisplayString() ?? generic.TypeArgumentList.Arguments[0].ToString();
            string resultType = model.GetTypeInfo(generic.TypeArgumentList.Arguments[1]).Type?.ToDisplayString() ?? generic.TypeArgumentList.Arguments[1].ToString();

            string result = resultType.Split('.').Last();
            ImmutableArray<string> parameters = ImmutableArray<string>.Empty;

            if (node.ArgumentList.Arguments.Count > 1)
                parameters = [..node.ArgumentList.Arguments
                    .Skip(1)
                    .Select((argument, index) =>
                    {
                        string type = model.GetTypeInfo(argument.Expression).Type?.ToDisplayString() ?? "object?";
                        return $"{type} p{index}";
                    })];

            string name = node.FirstAncestorOrSelf<BaseNamespaceDeclarationSyntax>()?.Name.ToString() ?? "EntityMapper.Generated";
            return new MapperInfo(name, sourceType, resultType, $"To{result}", parameters);
        }
    }
}
