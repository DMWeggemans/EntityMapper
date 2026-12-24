namespace EntityMapper.Generator.Models
{
    public readonly record struct MapperInfo(
        string NamespaceName,
        string SourceTypeName,
        string ResultTypeName,
        bool IsBound,
        DiagnosticReport? Diagnostic
    );
}
