using Microsoft.CodeAnalysis.CSharp.Syntax;
using EntityMapper.Generator.Diagnostics;
using Microsoft.CodeAnalysis.CSharp;
using EntityMapper.Generator.Models;
using EntityMapper.Generator.Enums;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace EntityMapper.Generator.Functions
{
    public static partial class MapperFunctions
    {
        public static RepositoryInfo? TryInspectRepository(InterfaceDeclarationSyntax node, SemanticModel semanticModel, RepositoryTemplateInfo? template = null)
        {
            if (semanticModel.GetDeclaredSymbol(node) is not INamedTypeSymbol symbol || symbol.TypeKind != TypeKind.Interface)
                return null;

            RepositoryTemplateInfo effectiveTemplate = template ?? RepositoryTemplateInfo.Default;
            if (!MatchesTemplate(symbol.Name, effectiveTemplate.InterfacePrefix, effectiveTemplate.InterfaceSuffix))
                return null;

            ImmutableArray<DiagnosticReport>.Builder diagnostics = ImmutableArray.CreateBuilder<DiagnosticReport>();
            ITypeSymbol? entityType = ResolveEntityType(symbol, effectiveTemplate, node.GetLocation(), diagnostics);
            string namespaceName = GetNamespace(symbol);

            if (entityType is null)
                return new RepositoryInfo(
                    namespaceName,
                    symbol.Name,
                    symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    RepositoryKind.Unknown,
                    false,
                    false,
                    false,
                    [],
                    diagnostics.ToImmutable()
                );

            HashSet<string> seenSignatures = [with(StringComparer.Ordinal)];
            ImmutableArray<RepositoryMethodInfo>.Builder methods = ImmutableArray.CreateBuilder<RepositoryMethodInfo>();

            foreach (INamedTypeSymbol iface in new INamedTypeSymbol[] { symbol }.Concat(symbol.AllInterfaces))
            {
                foreach (IMethodSymbol method in iface.GetMembers().OfType<IMethodSymbol>())
                {
                    if (method.MethodKind != MethodKind.Ordinary)
                        continue;

                    string parameterList = FormatParameterList(method);
                    string signatureKey = $"{method.Name}({parameterList})";
                    if (!seenSignatures.Add(signatureKey))
                        continue;

                    string argumentList = FormatArgumentList(method);
                    string originalReturnType = method.ReturnType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                    (MappedReturnKind kind, bool isNullable) = ClassifyReturnType(method.ReturnType, entityType);

                    if (kind == MappedReturnKind.PassThrough)
                        diagnostics.Add(new DiagnosticReport(
                            MappingDiagnostics.UnmappedRepositoryMethod,
                            method.Locations.FirstOrDefault() ?? node.GetLocation(),
                            method.Name,
                            symbol.Name,
                            method.ReturnType.ToDisplayString())
                        );

                    methods.Add(new RepositoryMethodInfo(method.Name, parameterList, argumentList, originalReturnType, isNullable, kind));
                }
            }

            string baseName = StripTemplateAffixes(symbol.Name, effectiveTemplate.InterfacePrefix, effectiveTemplate.InterfaceSuffix);
            string aritySuffix = symbol.Arity > 0 ? $"_{symbol.Arity}" : string.Empty;
            bool hasExpressionExpander = semanticModel.Compilation.GetTypeByMetadataName("EntityMapper.Models.Expressions.ExpressionExpander") is not null;
            bool hasMappingScope = semanticModel.Compilation.GetTypeByMetadataName("EntityMapper.Models.Scopes.MappingScope") is not null;
            //bool hasInternalsVisibleTo = HasInternalsVisibleTo(semanticModel.Compilation, "EntityMapper.Extensions");

            return new RepositoryInfo(
                namespaceName,
                symbol.Name,
                symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                entityType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                $"{baseName}{aritySuffix}MapProxy",
                $"{baseName}{aritySuffix}MapExtensions",
                RepositoryKind.Custom,
                hasExpressionExpander,
                hasMappingScope,
                false,
                methods.ToImmutable(),
                diagnostics.ToImmutable()
            );
        }

        public static RepositoryInfo? TryInspectConcreteRepository(ClassDeclarationSyntax node, SemanticModel semanticModel, RepositoryTemplateInfo? template = null)
        {
            if (semanticModel.GetDeclaredSymbol(node) is not INamedTypeSymbol symbol || symbol.TypeKind != TypeKind.Class || symbol.IsAbstract)
                return null;

            RepositoryTemplateInfo effectiveTemplate = template ?? RepositoryTemplateInfo.Default;
            if (!MatchesTemplate(symbol.Name, effectiveTemplate.ImplementationPrefix, effectiveTemplate.ImplementationSuffix))
                return null;

            ImmutableArray<DiagnosticReport>.Builder diagnostics = ImmutableArray.CreateBuilder<DiagnosticReport>();
            ITypeSymbol? entityType = ResolveEntityType(symbol, effectiveTemplate, node.GetLocation(), diagnostics);
            if (entityType is null)
                return null;

            string baseName = StripTemplateAffixes(symbol.Name, effectiveTemplate.ImplementationPrefix, effectiveTemplate.ImplementationSuffix);
            //bool hasInternalsVisibleTo = HasInternalsVisibleTo(semanticModel.Compilation, "EntityMapper.Extensions");

            return new RepositoryInfo(
                GetNamespace(symbol),
                symbol.Name,
                symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                entityType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                $"{baseName}MapProxy",
                $"{baseName}MapExtensions",
                RepositoryKind.Custom,
                false,
                false,
                false,
                [],
                diagnostics.ToImmutable()
            );
        }

        public static void ValidateDirectConcreteInvocation(INamedTypeSymbol receiverType, IMethodSymbol? invokedMethod, Location mapCallLocation, Location? methodCallLocation, RepositoryTemplateInfo? template, ICollection<Diagnostic> diagnostics)
        {
            if (receiverType.TypeKind != TypeKind.Class)
                return;

            RepositoryTemplateInfo effectiveTemplate = template ?? RepositoryTemplateInfo.Default;
            if (!MatchesTemplate(receiverType.Name, effectiveTemplate.ImplementationPrefix, effectiveTemplate.ImplementationSuffix))
                return;

            if (receiverType.IsSealed)
            {
                diagnostics.Add(Diagnostic.Create(MappingDiagnostics.SealedConcreteRepositoryDirectMap, mapCallLocation, receiverType.Name));
                return;
            }

            if (invokedMethod is null || CanProxyMethod(invokedMethod))
                return;

            diagnostics.Add(Diagnostic.Create(MappingDiagnostics.NonVirtualConcreteRepositoryMethod, methodCallLocation ?? mapCallLocation, invokedMethod.Name, receiverType.Name));
        }

        private static bool HasInternalsVisibleTo(Compilation compilation, string assemblyName)
        {
            foreach (AttributeData attribute in compilation.Assembly.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.InternalsVisibleToAttribute" && attribute.ConstructorArguments.Length > 0 && attribute.ConstructorArguments[0].Value is string targetAssembly)
                {
                    string shortName = targetAssembly.Split(',')[0].Trim();
                    if (string.Equals(shortName, assemblyName, StringComparison.Ordinal))
                        return true;
                }
            }

            return false;
        }

        private static ITypeSymbol? ResolveEntityType(INamedTypeSymbol symbol, RepositoryTemplateInfo template, Location fallbackLocation, ImmutableArray<DiagnosticReport>.Builder diagnostics)
        {
            if (symbol.IsGenericType && symbol.TypeArguments.Length == 1)
                return symbol.TypeArguments[0];

            List<INamedTypeSymbol> genericBases = [..symbol.AllInterfaces.Where(i => i.IsGenericType && i.TypeArguments.Length == 1 && MatchesTemplate(i.Name, template.InterfacePrefix, template.InterfaceSuffix))];
            if (genericBases.Count == 0)
                return null;

            List<ISymbol?> distinctEntities = [..genericBases.Select(i => i.TypeArguments[0]).Distinct(SymbolEqualityComparer.Default)];
            if (distinctEntities.Count == 1 && distinctEntities[0] is ITypeSymbol entityType)
                return entityType;

            diagnostics.Add(new DiagnosticReport(MappingDiagnostics.AmbiguousRepositoryEntity, fallbackLocation, symbol.ToDisplayString(), $"Found {distinctEntities.Count} distinct entity type arguments across inherited generic repository interfaces."));
            return null;
        }

        private static bool MatchesTemplate(string name, string prefix, string suffix)
            => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(suffix, StringComparison.Ordinal) && name.Length >= prefix.Length + suffix.Length;

        private static string StripTemplateAffixes(string name, string prefix, string suffix)
        {
            string result = name;
            if (prefix.Length > 0 && result.StartsWith(prefix, StringComparison.Ordinal))
                result = result.Substring(prefix.Length);

            if (suffix.Length > 0 && result.EndsWith(suffix, StringComparison.Ordinal) && result.Length > suffix.Length)
                result = result.Substring(0, result.Length - suffix.Length);

            return result.Length > 0 ? result : name;
        }

        private static bool CanProxyMethod(IMethodSymbol method)
            => method.IsVirtual || method.IsAbstract || method.IsOverride;

        private static string GetNamespace(INamedTypeSymbol symbol)
            => symbol.ContainingNamespace.IsGlobalNamespace ? "EntityMapper.Generated" : symbol.ContainingNamespace.ToDisplayString();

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
                    return innerFrom switch
                    {
                        "System.Collections.Generic.List<T>" => (MappedReturnKind.TaskOfList, innerNullable),
                        "System.Collections.Generic.IReadOnlyList<T>" => (MappedReturnKind.TaskOfReadOnlyList, innerNullable),
                        "System.Collections.Generic.IEnumerable<T>" => (MappedReturnKind.TaskOfEnumerable, innerNullable),
                        _ => (MappedReturnKind.PassThrough, false)
                    };
                }
            }
            else if (IsEntityMatch(inner, entityType))
            {
                bool nullable = named.NullableAnnotation == NullableAnnotation.Annotated;
                return constructedFrom switch
                {
                    "System.Linq.IQueryable<T>" => (MappedReturnKind.Queryable, nullable),
                    "System.Collections.Generic.IEnumerable<T>" => (MappedReturnKind.Enumerable, nullable),
                    "System.Collections.Generic.List<T>" => (MappedReturnKind.List, nullable),
                    _ => (MappedReturnKind.PassThrough, false)
                };
            }

            return (MappedReturnKind.PassThrough, false);
        }

        private static bool IsEntityMatch(ITypeSymbol candidate, ITypeSymbol entityType)
            => SymbolEqualityComparer.Default.Equals(candidate.WithNullableAnnotation(NullableAnnotation.NotAnnotated), entityType.WithNullableAnnotation(NullableAnnotation.NotAnnotated));

        private static string FormatParameterList(IMethodSymbol method)
            => string.Join(", ", method.Parameters.Select(parameter =>
            {
                string typeName = parameter.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                string defaultSuffix = parameter.HasExplicitDefaultValue
                    ? parameter.ExplicitDefaultValue switch
                    {
                        null => " = default",
                        string text => $" = {SymbolDisplay.FormatLiteral(text, true)}",
                        bool isTrue => isTrue ? " = true" : " = false",
                        object value => $" = {value}"
                    }
                    : string.Empty;

                return $"{typeName} {parameter.Name}{defaultSuffix}";
            }));

        private static string FormatArgumentList(IMethodSymbol method)
            => string.Join(", ", method.Parameters.Select(parameter => parameter.Name));
    }
}
