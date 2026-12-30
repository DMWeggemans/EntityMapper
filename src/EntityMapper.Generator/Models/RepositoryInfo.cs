using EntityMapper.Generator.Enums;
using System.Collections.Immutable;

namespace EntityMapper.Generator.Models
{
    public readonly record struct RepositoryInfo(
        string NamespaceName,
        string InterfaceName,
        string FullyQualifiedInterfaceName,
        string EntityTypeName,
        string ProxyClassName,
        string ExtensionsClassName,
        RepositoryKind Kind,
        bool HasExpressionExpander,
        bool HasMappingScope,
        ImmutableArray<RepositoryMethodInfo> Methods,
        ImmutableArray<DiagnosticReport> Diagnostics
    );
}
