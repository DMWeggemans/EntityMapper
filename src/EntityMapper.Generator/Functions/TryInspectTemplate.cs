using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Diagnostics;
using EntityMapper.Generator.Models;
using Microsoft.CodeAnalysis;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static RepositoryTemplateInfo TryInspectTemplate(Compilation compilation, List<Diagnostic> diagnostics)
        {
            foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
            {
                SemanticModel semanticModel = compilation.GetSemanticModel(syntaxTree);
                SyntaxNode rootNode = syntaxTree.GetRoot();

                foreach (InvocationExpressionSyntax invocation in rootNode.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess || memberAccess.Name.Identifier.Text != "SetTemplate")
                        continue;

                    if (invocation.ArgumentList.Arguments.Count != 2)
                        continue;

                    ExpressionSyntax implementationExpression = invocation.ArgumentList.Arguments[0].Expression;
                    ExpressionSyntax interfaceExpression = invocation.ArgumentList.Arguments[1].Expression;

                    Optional<object?> implementationConstant = semanticModel.GetConstantValue(implementationExpression);
                    Optional<object?> interfaceConstant = semanticModel.GetConstantValue(interfaceExpression);

                    if (!implementationConstant.HasValue || implementationConstant.Value is not string implementationTemplate || !interfaceConstant.HasValue || interfaceConstant.Value is not string interfaceTemplate)
                    {
                        diagnostics.Add(Diagnostic.Create(MappingDiagnostics.NonConstantRepositoryTemplate, invocation.GetLocation()));
                        return RepositoryTemplateInfo.Default;
                    }

                    if (!HasExactRepositoryNameToken(implementationTemplate) || !HasExactRepositoryNameToken(interfaceTemplate))
                    {
                        diagnostics.Add(Diagnostic.Create(MappingDiagnostics.NonConstantRepositoryTemplate, invocation.GetLocation()));
                        return RepositoryTemplateInfo.Default;
                    }

                    if (string.Equals(implementationTemplate, interfaceTemplate, StringComparison.Ordinal))
                    {
                        diagnostics.Add(Diagnostic.Create(MappingDiagnostics.DuplicateRepositoryTemplate, invocation.GetLocation(), implementationTemplate));
                        return RepositoryTemplateInfo.Default;
                    }

                    if (!HasPrefixOrSuffix(implementationTemplate))
                    {
                        diagnostics.Add(Diagnostic.Create(MappingDiagnostics.MissingRepositoryTemplateAffix, invocation.GetLocation(), implementationTemplate));
                        return RepositoryTemplateInfo.Default;
                    }

                    if (!HasPrefixOrSuffix(interfaceTemplate))
                    {
                        diagnostics.Add(Diagnostic.Create(MappingDiagnostics.MissingRepositoryTemplateAffix, invocation.GetLocation(), interfaceTemplate));
                        return RepositoryTemplateInfo.Default;
                    }

                    return RepositoryTemplateInfo.Create(implementationTemplate, interfaceTemplate);
                }
            }

            return RepositoryTemplateInfo.Default;
        }

        private static bool HasExactRepositoryNameToken(string template)
        {
            const string token = RepositoryTemplateInfo.RepositoryNameToken;
            if (string.IsNullOrWhiteSpace(template))
                return false;

            int tokenCount = 0;
            int searchIndex = 0;

            while (true)
            {
                int foundIndex = template.IndexOf(token, searchIndex, StringComparison.Ordinal);
                if (foundIndex < 0)
                    break;

                tokenCount++;
                searchIndex = foundIndex + token.Length;
            }

            return tokenCount == 1;
        }

        private static bool HasPrefixOrSuffix(string template)
        {
            const string token = RepositoryTemplateInfo.RepositoryNameToken;
            int tokenIndex = template.IndexOf(token, StringComparison.Ordinal);
            if (tokenIndex < 0)
                return false;

            bool hasPrefix = tokenIndex > 0;
            bool hasSuffix = tokenIndex + token.Length < template.Length;
            return hasPrefix || hasSuffix;
        }
    }
}
