namespace EntityMapper.Generator.Models
{
    public record struct MapperInfo(
        string Namespace,
        string SourceType,
        string ResultType,
        bool IsBound,
        DiagnosticReport? Diagnostic
    );
}
