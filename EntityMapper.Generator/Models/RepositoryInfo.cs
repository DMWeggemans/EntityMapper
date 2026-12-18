using System.Collections.Immutable;
using EntityMapper.Generator.Enums;

namespace EntityMapper.Generator.Models
{
    public record struct RepositoryInfo(
        string Namespace,
        string TypeName,
        string? InterfaceName,
        string EntityTypeName,
        RepositoryKind Kind,
        ImmutableArray<string> QueryMethods
    );
}
