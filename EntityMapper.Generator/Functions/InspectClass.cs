using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Models;
using EntityMapper.Generator.Enums;
using Microsoft.CodeAnalysis;
using System.Linq;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static RepositoryInfo? InspectClass(ClassDeclarationSyntax declaration, SemanticModel model)
        {
            if (model.GetDeclaredSymbol(declaration) is not INamedTypeSymbol symbol)
                return null;

            string fullName = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            if (symbol.IsGenericType && symbol.Name == "Repository")
                return new RepositoryInfo(RepositoryKind.GenericImplementation, fullName, null);

            if (symbol.IsAbstract || !symbol.AllInterfaces.Any(i => i.Name == "IRepository"))
                return null;

            INamedTypeSymbol? face = symbol.Interfaces.FirstOrDefault(i => i.Name != "IRepository" && i.Name.StartsWith("I"));
            string? interfaceFullName = face?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            return new RepositoryInfo(RepositoryKind.CustomRepository, fullName, interfaceFullName);
        }
    }
}
