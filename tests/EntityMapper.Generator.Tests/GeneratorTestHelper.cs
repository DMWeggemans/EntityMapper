using System.Collections.Immutable;
using System.Linq.Expressions;
using EntityMapper.Core.Functions;
using EntityMapper.Extensions;
using EntityMapper.Generator;
using EntityMapper.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EntityMapper.Generator.Tests;

internal static class GeneratorTestHelper
{
    public static (GeneratorDriverRunResult RunResult, ImmutableArray<Diagnostic> Diagnostics, Compilation OutputCompilation) RunGenerator(string source)
    {
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

        var references = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .Cast<MetadataReference>()
            .ToList();

        EnsureReference(references, typeof(object));
        EnsureReference(references, typeof(Task));
        EnsureReference(references, typeof(Expression));
        EnsureReference(references, typeof(IQueryable));
        EnsureReference(references, typeof(Queryable));
        EnsureReference(references, typeof(Mapper));
        EnsureReference(references, typeof(MapperExpression<,>));
        EnsureReference(references, typeof(ExpressionExpander));

        CSharpCompilation compilation = CSharpCompilation.Create(
            assemblyName: "GeneratorTestAssembly",
            syntaxTrees: [syntaxTree],
            references: references.Distinct(),
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        MappingSourceGenerator generator = new MappingSourceGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> diagnostics);

        return (driver.GetRunResult(), diagnostics, outputCompilation);
    }

    private static void EnsureReference(List<MetadataReference> references, Type type)
    {
        string location = type.Assembly.Location;
        if (!string.IsNullOrWhiteSpace(location) && references.All(r => !string.Equals(r.Display, location, StringComparison.OrdinalIgnoreCase)))
            references.Add(MetadataReference.CreateFromFile(location));
    }
}
