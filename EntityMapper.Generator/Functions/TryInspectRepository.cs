using EntityMapper.Generator.Diagnostics;
using EntityMapper.Generator.Enums;
using EntityMapper.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static RepositoryInfo? TryInspectRepository(InterfaceDeclarationSyntax node, SemanticModel model)
        {
            if (model.GetDeclaredSymbol(node) is not INamedTypeSymbol symbol)
                return null;

            if (symbol.TypeKind != TypeKind.Interface || symbol.IsGenericType)
                return null;

            var genericBases = symbol.AllInterfaces
                .Where(i => i.IsGenericType && i.TypeArguments.Length == 1 && i.Name.EndsWith("Repository", System.StringComparison.Ordinal))
                .ToList();

            if (genericBases.Count == 0)
                return null;

            var diagnostics = ImmutableArray.CreateBuilder<DiagnosticReport>();

            var distinctEntities = genericBases
                .Select(i => i.TypeArguments[0])
                .Distinct(SymbolEqualityComparer.Default)
                .ToList();

            if (distinctEntities.Count != 1 || distinctEntities[0] is not ITypeSymbol entityType)
            {
                diagnostics.Add(new DiagnosticReport(
                    MappingDiagnostics.AmbiguousRepositoryEntity,
                    node.GetLocation(),
                    symbol.ToDisplayString(),
                    $"Found {distinctEntities.Count} distinct entity type arguments across inherited generic repository interfaces."));

                return new RepositoryInfo(
                    symbol.ContainingNamespace.IsGlobalNamespace ? "EntityMapper.Generated" : symbol.ContainingNamespace.ToDisplayString(),
                    symbol.Name,
                    symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    RepositoryKind.Unknown,
                    false,
                    false,
                    ImmutableArray<RepositoryMethodInfo>.Empty,
                    diagnostics.ToImmutable());
            }

            string baseName = symbol.Name.StartsWith("I", System.StringComparison.Ordinal) && symbol.Name.Length > 1 && char.IsUpper(symbol.Name[1])
                ? symbol.Name.Substring(1)
                : symbol.Name;

            string ns = symbol.ContainingNamespace.IsGlobalNamespace ? "EntityMapper.Generated" : symbol.ContainingNamespace.ToDisplayString();
            string fullyQualifiedInterface = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            string fullyQualifiedEntity = entityType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            bool hasExpander = model.Compilation.GetTypeByMetadataName("EntityMapper.Core.Functions.ExpressionExpander") is not null;
            bool hasMappingScope = model.Compilation.GetTypeByMetadataName("EntityMapper.Core.Models.MappingScope") is not null;

            var seenSignatures = new HashSet<string>(System.StringComparer.Ordinal);
            var methods = ImmutableArray.CreateBuilder<RepositoryMethodInfo>();

            IEnumerable<INamedTypeSymbol> hierarchy = new[] { symbol }.Concat(symbol.AllInterfaces);
            foreach (INamedTypeSymbol iface in hierarchy)
            {
                foreach (IMethodSymbol method in iface.GetMembers().OfType<IMethodSymbol>())
                {
                    if (method.MethodKind != MethodKind.Ordinary)
                        continue;

                    string paramList = FormatParameterList(method);
                    string signatureKey = $"{method.Name}({paramList})";
                    if (!seenSignatures.Add(signatureKey))
                        continue;

                    string argList = FormatArgumentList(method);
                    string originalReturn = method.ReturnType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    (MappedReturnKind kind, bool isNullable) = ClassifyReturnType(method.ReturnType, entityType);

                    if (kind == MappedReturnKind.PassThrough)
                    {
                        diagnostics.Add(new DiagnosticReport(
                            MappingDiagnostics.UnmappedRepositoryMethod,
                            method.Locations.FirstOrDefault() ?? node.GetLocation(),
                            method.Name,
                            symbol.Name,
                            method.ReturnType.ToDisplayString()));
                    }

                    methods.Add(new RepositoryMethodInfo(
                        method.Name,
                        paramList,
                        argList,
                        originalReturn,
                        isNullable,
                        kind));
                }
            }

            return new RepositoryInfo(
                ns,
                symbol.Name,
                fullyQualifiedInterface,
                fullyQualifiedEntity,
                $"{baseName}MapProxy",
                $"{baseName}MapExtensions",
                RepositoryKind.Custom,
                hasExpander,
                hasMappingScope,
                methods.ToImmutable(),
                diagnostics.ToImmutable());
        }

        private static (MappedReturnKind Kind, bool IsNullable) ClassifyReturnType(ITypeSymbol returnType, ITypeSymbol entityType)
        {
            if (IsEntityMatch(returnType, entityType))
                return (MappedReturnKind.Entity, returnType.NullableAnnotation == NullableAnnotation.Annotated);

            if (returnType is not INamedTypeSymbol named || named.TypeArguments.Length != 1)
                return (MappedReturnKind.PassThrough, false);

            ITypeSymbol inner = named.TypeArguments[0];
            string constructedFrom = named.ConstructedFrom.ToDisplayString();

            if (constructedFrom == "System.Threading.Tasks.Task<TResult>")
            {
                if (IsEntityMatch(inner, entityType))
                    return (MappedReturnKind.TaskOfEntity, inner.NullableAnnotation == NullableAnnotation.Annotated);

                if (inner is INamedTypeSymbol innerNamed && innerNamed.TypeArguments.Length == 1 && IsEntityMatch(innerNamed.TypeArguments[0], entityType))
                {
                    string innerFrom = innerNamed.ConstructedFrom.ToDisplayString();
                    bool innerNullable = innerNamed.NullableAnnotation == NullableAnnotation.Annotated;
                    if (innerFrom == "System.Collections.Generic.List<T>")
                        return (MappedReturnKind.TaskOfList, innerNullable);
                    if (innerFrom == "System.Collections.Generic.IReadOnlyList<T>")
                        return (MappedReturnKind.TaskOfReadOnlyList, innerNullable);
                    if (innerFrom == "System.Collections.Generic.IEnumerable<T>")
                        return (MappedReturnKind.TaskOfEnumerable, innerNullable);
                }
            }
            else if (IsEntityMatch(inner, entityType))
            {
                bool nullable = named.NullableAnnotation == NullableAnnotation.Annotated;
                if (constructedFrom == "System.Linq.IQueryable<T>")
                    return (MappedReturnKind.Queryable, nullable);
                if (constructedFrom == "System.Collections.Generic.IEnumerable<T>")
                    return (MappedReturnKind.Enumerable, nullable);
                if (constructedFrom == "System.Collections.Generic.List<T>")
                    return (MappedReturnKind.List, nullable);
            }

            return (MappedReturnKind.PassThrough, false);
        }

        private static bool IsEntityMatch(ITypeSymbol candidate, ITypeSymbol entityType)
            => SymbolEqualityComparer.Default.Equals(
                candidate.WithNullableAnnotation(NullableAnnotation.NotAnnotated),
                entityType.WithNullableAnnotation(NullableAnnotation.NotAnnotated));

        private static string FormatParameterList(IMethodSymbol method)
        {
            return string.Join(", ", method.Parameters.Select(p =>
            {
                string type = p.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                string defaultSuffix = string.Empty;

                if (p.HasExplicitDefaultValue)
                {
                    if (p.ExplicitDefaultValue is null)
                        defaultSuffix = " = default";
                    else if (p.ExplicitDefaultValue is string s)
                        defaultSuffix = $" = {SymbolDisplay.FormatLiteral(s, true)}";
                    else if (p.ExplicitDefaultValue is bool b)
                        defaultSuffix = b ? " = true" : " = false";
                    else
                        defaultSuffix = $" = {p.ExplicitDefaultValue}";
                }

                return $"{type} {p.Name}{defaultSuffix}";
            }));
        }

        private static string FormatArgumentList(IMethodSymbol method)
            => string.Join(", ", method.Parameters.Select(p => p.Name));
    }
}
