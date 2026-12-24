using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Diagnostics;
using EntityMapper.Generator.Models;
using Microsoft.CodeAnalysis;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static MapperInfo? TryInspectMapper(InvocationExpressionSyntax node, SemanticModel semanticModel)
        {
            if (node.Expression is not MemberAccessExpressionSyntax memberAccess || memberAccess.Name.Identifier.Text != "Create")
                return null;

            if (semanticModel.GetSymbolInfo(node).Symbol is not IMethodSymbol methodSymbol)
                return null;

            if (methodSymbol.ContainingType?.ToDisplayString() != "EntityMapper.Extensions.Mapper")
                return null;

            string namespaceName = node.FirstAncestorOrSelf<BaseNamespaceDeclarationSyntax>()?.Name.ToString() ?? "EntityMapper.Generated";
            int argumentCount = node.ArgumentList.Arguments.Count;

            if (argumentCount != 1 && argumentCount != 2)
                return new MapperInfo(
                    namespaceName,
                    string.Empty,
                    string.Empty,
                    false,
                    new DiagnosticReport(MappingDiagnostics.UnsupportedMapperCreate, node.GetLocation(), node.ToString(), $"Expected 1 (unbound) or 2 (bound) arguments, found {argumentCount}.")
                );

            bool isBound = argumentCount == 2;
            if (methodSymbol.ReturnType is not INamedTypeSymbol namedReturnType || namedReturnType.TypeArguments.Length != 2)
                return new MapperInfo(
                    namespaceName,
                    string.Empty,
                    string.Empty,
                    isBound,
                    new DiagnosticReport(MappingDiagnostics.UnsupportedMapperCreate, node.GetLocation(), node.ToString(), "Return type could not be resolved to MapperExpression<TSource, TResult>.")
                );

            ExpressionSyntax expressionArgument = node.ArgumentList.Arguments[isBound ? 1 : 0].Expression;
            string sourceTypeName = namedReturnType.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string resultTypeName = namedReturnType.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            if (expressionArgument is not LambdaExpressionSyntax)
                return new MapperInfo(
                    namespaceName,
                    sourceTypeName,
                    resultTypeName,
                    isBound,
                    new DiagnosticReport(MappingDiagnostics.UnsupportedMapperCreate, expressionArgument.GetLocation(), node.ToString(), "Expression argument should be an inline lambda expression for SQL translation.")
                );

            return new MapperInfo(namespaceName, sourceTypeName, resultTypeName, isBound, null);
        }
    }
}
