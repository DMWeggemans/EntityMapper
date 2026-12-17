using EntityMapper.Generator.Enums;

namespace EntityMapper.Generator.Models
{
    public record struct RepositoryInfo(
        RepositoryKind Kind,
        string FullName,
        string? InterfaceFullName
    );
}
