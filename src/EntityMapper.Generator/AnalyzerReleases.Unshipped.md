; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|--------------------
EM0001 | EntityMapper | Warning | Unsupported Mapper.Create signature
EM0002 | EntityMapper | Warning | Ambiguous or unresolved repository entity type
EM0003 | EntityMapper | Info | Repository method is forwarded without projection rewriting
EM0004 | EntityMapper | Error | Concrete repository method must be virtual or abstract for direct mapping
EM0005 | EntityMapper | Error | Sealed concrete repository cannot be mapped directly
EM0006 | EntityMapper | Warning | SetTemplate arguments must be constant strings
