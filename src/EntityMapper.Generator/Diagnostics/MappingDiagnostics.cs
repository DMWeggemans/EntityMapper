using Microsoft.CodeAnalysis;

namespace EntityMapper.Generator.Diagnostics
{
    public static class MappingDiagnostics
    {
        private const string Category = "EntityMapper";

        public static readonly DiagnosticDescriptor UnsupportedMapperCreate = new DiagnosticDescriptor(
            id: "EM0001",
            title: "Unsupported Mapper.Create signature",
            messageFormat: "Mapper.Create call '{0}' cannot be inspected: {1}",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        public static readonly DiagnosticDescriptor AmbiguousRepositoryEntity = new DiagnosticDescriptor(
            id: "EM0002",
            title: "Ambiguous or unresolved repository entity type",
            messageFormat: "Repository interface '{0}' could not resolve a unique entity type: {1}",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        public static readonly DiagnosticDescriptor UnmappedRepositoryMethod = new DiagnosticDescriptor(
            id: "EM0003",
            title: "Repository method is forwarded without projection rewriting",
            messageFormat: "Method '{0}' on repository '{1}' does not return a supported entity shape ({2}) and will be forwarded directly without mapping",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true
        );

        public static readonly DiagnosticDescriptor NonVirtualConcreteRepositoryMethod = new DiagnosticDescriptor(
            id: "EM0004",
            title: "Concrete repository method must be virtual or abstract for direct mapping",
            messageFormat: "Method '{0}' on concrete repository '{1}' cannot be proxied directly because it is not virtual or abstract; use the interface or mark the method virtual",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true
        );

        public static readonly DiagnosticDescriptor SealedConcreteRepositoryDirectMap = new DiagnosticDescriptor(
            id: "EM0005",
            title: "Sealed concrete repository cannot be mapped directly",
            messageFormat: "Concrete repository '{0}' is sealed and cannot be subclass-proxied directly; map through its interface instead",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true
        );

        public static readonly DiagnosticDescriptor NonConstantRepositoryTemplate = new DiagnosticDescriptor(
            id: "EM0006",
            title: "SetTemplate arguments must be constant strings",
            messageFormat: "SetTemplate arguments must be compile-time constant strings containing '{{repositoryName}}' exactly once; falling back to default templates",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        public static readonly DiagnosticDescriptor DuplicateRepositoryExtensionClass = new DiagnosticDescriptor(
            id: "EM0007",
            title: "Duplicate generated repository extension class name",
            messageFormat: "Generated extension class 'EntityMapper.Extensions.{0}' is produced by multiple repositories ({1} and {2}); rename or scope one repository to avoid CS0101",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        public static readonly DiagnosticDescriptor DuplicateRepositoryTemplate = new DiagnosticDescriptor(
            id: "EM0008",
            title: "Implementation and interface templates must differ",
            messageFormat: "SetTemplate cannot use the same template '{0}' for both implementation and interface; provide distinct templates",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true
        );

        public static readonly DiagnosticDescriptor MissingRepositoryTemplateAffix = new DiagnosticDescriptor(
            id: "EM0009",
            title: "Repository template must include a prefix or suffix",
            messageFormat: "Template '{0}' must include a prefix or suffix in addition to '{{repositoryName}}'",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true
        );
    }
}
