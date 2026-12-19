using Microsoft.CodeAnalysis;

namespace EntityMapper.Generator.Models
{
    public record struct DiagnosticReport(
        DiagnosticDescriptor Descriptor,
        Location Location,
        string Arg1,
        string Arg2,
        string? Arg3 = null
    );
}
