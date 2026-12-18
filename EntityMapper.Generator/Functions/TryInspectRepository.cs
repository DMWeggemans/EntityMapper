using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Models;
using EntityMapper.Generator.Enums;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using System.Linq;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static RepositoryInfo? TryInspectRepository(ClassDeclarationSyntax node, SemanticModel model)
        {
            if (model.GetDeclaredSymbol(node) is not INamedTypeSymbol symbol)
                return null;

            if (!symbol.Name.EndsWith("Repository") && !symbol.AllInterfaces.Any(i => i.Name.EndsWith("Repository")))
                return null;

            INamedTypeSymbol? face = symbol.AllInterfaces.FirstOrDefault(i => i.Name.EndsWith("Repository"));
            string entityTypeName = face?.TypeArguments.FirstOrDefault()?.ToDisplayString() ?? symbol.BaseType?.TypeArguments.FirstOrDefault()?.ToDisplayString() ?? "object";
            RepositoryKind kind = symbol.IsGenericType ? RepositoryKind.Generic : RepositoryKind.Custom;

            ImmutableArray<string> methods = [..symbol.GetMembers()
                .OfType<IMethodSymbol>()
                .Where(m => m.DeclaredAccessibility == Accessibility.Public && m.MethodKind == MethodKind.Ordinary)
                .Select(m => m.Name)
                .Distinct()];

            return new RepositoryInfo(symbol.ContainingNamespace.ToDisplayString(), symbol.Name, face?.Name, entityTypeName, kind, methods);
        }
    }
}
