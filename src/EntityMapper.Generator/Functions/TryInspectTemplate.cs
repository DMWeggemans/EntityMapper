using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Diagnostics;
using EntityMapper.Generator.Models;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using System.Linq;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static RepositoryTemplateInfo TryInspectTemplate(Compilation compilation, List<Diagnostic> diagnostics)
        {
            foreach (SyntaxTree tree in compilation.SyntaxTrees)
            {
                SemanticModel semanticModel = compilation.GetSemanticModel(tree);
                SyntaxNode root = tree.GetRoot();

                foreach (InvocationExpressionSyntax invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess || memberAccess.Name.Identifier.Text != "SetTemplate")
                        continue;

                    if (invocation.ArgumentList.Arguments.Count != 2)
                        continue;

                    ExpressionSyntax implementationExpression = invocation.ArgumentList.Arguments[0].Expression;
                    ExpressionSyntax interfaceExpression = invocation.ArgumentList.Arguments[1].Expression;

                    Optional<object?> implementationConst = semanticModel.GetConstantValue(implementationExpression);
                    Optional<object?> interfaceConst = semanticModel.GetConstantValue(interfaceExpression);

                    if (!implementationConst.HasValue || implementationConst.Value is not string implementationTemplate || !interfaceConst.HasValue || interfaceConst.Value is not string interfaceTemplate)
                    {
                        diagnostics.Add(Diagnostic.Create(MappingDiagnostics.NonConstantRepositoryTemplate, invocation.GetLocation()));
                        return RepositoryTemplateInfo.Default;
                    }

                    if (!HasExactRepositoryNameToken(implementationTemplate) || !HasExactRepositoryNameToken(interfaceTemplate))
                    {
                        diagnostics.Add(Diagnostic.Create(MappingDiagnostics.NonConstantRepositoryTemplate, invocation.GetLocation()));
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

            int count = 0;
            int index = 0;

            while (true)
            {
                int found = template.IndexOf(token, index, System.StringComparison.Ordinal);
                if (found < 0)
                {
                    break;
                }

                count++;
                index = found + token.Length;
            }

            return count == 1;
        }
    }
}
