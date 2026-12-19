using EntityMapper.Generator.Diagnostics;
using EntityMapper.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static MapperInfo? TryInspectMapper(InvocationExpressionSyntax node, SemanticModel model)
        {
            if (node.Expression is not MemberAccessExpressionSyntax memberAccess || memberAccess.Name.Identifier.Text != "Create")
                return null;

            if (model.GetSymbolInfo(node).Symbol is not IMethodSymbol methodSymbol)
                return null;

            if (methodSymbol.ContainingType?.ToDisplayString() != "EntityMapper.Extensions.Mapper")
                return null;

            string ns = node.FirstAncestorOrSelf<BaseNamespaceDeclarationSyntax>()?.Name.ToString() ?? "EntityMapper.Generated";
            int argCount = node.ArgumentList.Arguments.Count;

            if (argCount != 1 && argCount != 2)
            {
                return new MapperInfo(
                    ns,
                    string.Empty,
                    string.Empty,
                    false,
                    new DiagnosticReport(
                        MappingDiagnostics.UnsupportedMapperCreate,
                        node.GetLocation(),
                        node.ToString(),
                        $"Expected 1 (unbound) or 2 (bound) arguments, found {argCount}."));
            }

            bool isBound = argCount == 2;
            ITypeSymbol? returnType = methodSymbol.ReturnType;
            if (returnType is not INamedTypeSymbol namedReturn || namedReturn.TypeArguments.Length != 2)
            {
                return new MapperInfo(
                    ns,
                    string.Empty,
                    string.Empty,
                    isBound,
                    new DiagnosticReport(
                        MappingDiagnostics.UnsupportedMapperCreate,
                        node.GetLocation(),
                        node.ToString(),
                        "Return type could not be resolved to MapperExpression<TSource, TResult>."));
            }

            ExpressionSyntax expressionArg = node.ArgumentList.Arguments[isBound ? 1 : 0].Expression;
            if (expressionArg is not LambdaExpressionSyntax)
            {
                return new MapperInfo(
                    ns,
                    namedReturn.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    namedReturn.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    isBound,
                    new DiagnosticReport(
                        MappingDiagnostics.UnsupportedMapperCreate,
                        expressionArg.GetLocation(),
                        node.ToString(),
                        "Expression argument should be an inline lambda expression for SQL translation."));
            }

            string sourceType = namedReturn.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string resultType = namedReturn.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            return new MapperInfo(ns, sourceType, resultType, isBound, null);
        }
    }
}
