using Microsoft.CodeAnalysis;

namespace EntityMapper.Generator.Models
{
    public readonly record struct DiagnosticReport(
        DiagnosticDescriptor Descriptor,
        Location Location,
        string ArgumentOne,
        string ArgumentTwo,
        string? ArgumentThree = null
    );
}
