using Microsoft.CodeAnalysis;

namespace EntityMapper.Generator.Diagnostics
{
    public static class MappingDiagnostics
    {
        public static readonly DiagnosticDescriptor UnsupportedMapperCreate = new DiagnosticDescriptor(
            id: "EM0001",
            title: "Unsupported Mapper.Create signature",
            messageFormat: "Mapper.Create call '{0}' cannot be inspected: {1}",
            category: "EntityMapper",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public static readonly DiagnosticDescriptor AmbiguousRepositoryEntity = new DiagnosticDescriptor(
            id: "EM0002",
            title: "Ambiguous or unresolved repository entity type",
            messageFormat: "Repository interface '{0}' could not resolve a unique entity type: {1}",
            category: "EntityMapper",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public static readonly DiagnosticDescriptor UnmappedRepositoryMethod = new DiagnosticDescriptor(
            id: "EM0003",
            title: "Repository method is forwarded without projection rewriting",
            messageFormat: "Method '{0}' on repository '{1}' does not return a supported entity shape ({2}) and will be forwarded directly without mapping",
            category: "EntityMapper",
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true);
    }
}
