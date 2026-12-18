using System.Collections.Immutable;

namespace EntityMapper.Generator.Models
{
    public record struct MapperInfo(
        string Namespace,
        string SourceType,
        string ResultType,
        string MethodName,
        ImmutableArray<string> ParameterSignatures
    );
}
