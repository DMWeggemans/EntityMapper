using System.Collections.Immutable;
using EntityMapper.Generator.Enums;

namespace EntityMapper.Generator.Models
{
    public record struct RepositoryInfo(
        string Namespace,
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
