using EntityMapper.Generator.Enums;

namespace EntityMapper.Generator.Models
{
    public readonly record struct RepositoryMethodInfo(
        string Name,
        string ParameterList,
        string ArgumentList,
        string OriginalReturnType,
        bool ReturnIsNullable,
        MappedReturnKind ReturnKind
    );
}
