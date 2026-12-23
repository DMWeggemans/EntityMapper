using Microsoft.CodeAnalysis;
using Xunit;

namespace EntityMapper.Generator.Tests;

public sealed class MappingSourceGeneratorTests
{
    [Fact]
    public void GeneratesTypedProxyAndExtensions_ForRepositoryShapes()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;

            namespace Sample.Data;

            public sealed class User { public Guid Id { get; set; } }

            public interface IRepository<TEntity>
            {
                Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
                Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
            }

            public interface IUserRepository : IRepository<User>
            {
                Task<List<User>> ListAsync(CancellationToken cancellationToken = default);
                IQueryable<User> Query();
            }
            """;

        var (runResult, diagnostics, outputCompilation) = GeneratorTestHelper.RunGenerator(source);

        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Contains(diagnostics, d => d.Id == "EM0003" && d.GetMessage().Contains("SaveChangesAsync"));

        string[] generatedPaths = [.. runResult.GeneratedTrees.Select(t => t.FilePath)];
        string diagSummary = string.Join(" | ", diagnostics.Select(d => $"{d.Id}: {d.GetMessage()}"));

        var proxyTree = Assert.Single(
            runResult.GeneratedTrees,
            t => t.ToString().Contains("public sealed class UserMapProxy<TResult>", StringComparison.Ordinal));
        var extTree = Assert.Single(
            runResult.GeneratedTrees,
            t => t.ToString().Contains("public static class UserMapExtensions", StringComparison.Ordinal));

        string proxyText = proxyTree.ToString();
        string extText = extTree.ToString();

        Assert.Contains("public sealed class UserMapProxy<TResult>", proxyText);
        Assert.Contains("public Task<TResult?> GetByIdAsync(", proxyText);
        Assert.Contains("public Task<List<TResult>> ListAsync(", proxyText);
        Assert.Contains("public IQueryable<TResult> Query()", proxyText);
        Assert.Contains("=> Queryable.Select(_repository.Query(), _projection);", proxyText);
        Assert.Contains("=> _repository.SaveChangesAsync(cancellationToken);", proxyText);

        Assert.Contains("namespace EntityMapper.Extensions", extText);
        Assert.Contains("public static global::Sample.Data.UserMapProxy<TResult> Map<TResult>(this global::Sample.Data.IUserRepository repository, Expression<Func<global::Sample.Data.User, TResult>> selector)", extText);
        Assert.Contains("public static global::Sample.Data.UserMapProxy<TResult> Map<TResult>(this global::Sample.Data.IUserRepository repository, Expression<Func<global::Sample.Data.User, MapperExpression<global::Sample.Data.User, TResult>>> selector)", extText);

        var compileErrors = outputCompilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.Empty(compileErrors);
    }

    [Fact]
    public void EmitsEM0001_ForNonLambdaMapperCreate()
    {
        const string source = """
            using System;
            using System.Linq.Expressions;
            using EntityMapper.Extensions;
            using EntityMapper.Models;

            namespace Sample.Mappers;

            public sealed class User { public int Id { get; set; } }
            public sealed class UserDto { public int Id { get; set; } }

            public static class UserMappers
            {
                private static readonly Expression<Func<User, UserDto>> Expr = u => new UserDto { Id = u.Id };
                public static readonly MapperExpression<User, UserDto> ToDto = Mapper.Create(Expr);
            }
            """;

        var (_, diagnostics, _) = GeneratorTestHelper.RunGenerator(source);

        Assert.Contains(diagnostics, d => d.Id == "EM0001");
    }

    [Fact]
    public void EmitsEM0002_ForAmbiguousRepositoryEntityTypes()
    {
        const string source = """
            namespace Sample.Data;

            public sealed class User { }
            public sealed class Role { }
            public interface IRepository<TEntity> { }
            public interface ICombinedRepository : IRepository<User>, IRepository<Role> { }
            """;

        var (runResult, diagnostics, _) = GeneratorTestHelper.RunGenerator(source);

        Assert.Contains(diagnostics, d => d.Id == "EM0002");
        Assert.DoesNotContain(runResult.GeneratedTrees, t => t.FilePath.Contains("ICombinedRepository.MapProxy.g.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void EmitsGeneratedMapperRegistry_ForValidMapperCreate()
    {
        const string source = """
            using EntityMapper.Extensions;
            using EntityMapper.Models;

            namespace Sample.Mappers;

            public sealed class User { public int Id { get; set; } }
            public sealed class UserDto { public int Id { get; set; } }

            public static class UserMappers
            {
                public static readonly MapperExpression<User, UserDto> ToDto =
                    Mapper.Create<User, UserDto>(u => new UserDto { Id = u.Id });
            }
            """;

        var (runResult, diagnostics, _) = GeneratorTestHelper.RunGenerator(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "EM0001");
        var registryTree = runResult.GeneratedTrees.Single(t => t.FilePath.EndsWith("GeneratedMapperRegistry.g.cs", StringComparison.Ordinal));
        Assert.Contains("DiscoveredMapperCount = 1", registryTree.ToString());
    }

    [Fact]
    public void EmitsEM0007_ForDuplicateInterfaceExtensionClass()
    {
        const string source = """
            namespace Sample.A { public sealed class User { } public interface IRepository<T> where T : class { } public interface IUserRepository : IRepository<User> { } }
            namespace Sample.B { public sealed class User { } public interface IRepository<T> where T : class { } public interface IUserRepository : IRepository<User> { } }
            """;

        var (_, diagnostics, _) = GeneratorTestHelper.RunGenerator(source);

        Assert.Contains(diagnostics, d => d.Id == "EM0007");
    }

    [Fact]
    public void DoesNotEmitEM0007_ForMatchingInterfaceAndClassPair()
    {
        const string source = """
            namespace Sample.Data;
            public sealed class User { }
            public interface IRepository<T> where T : class { }
            public interface IUserRepository : IRepository<User> { }
            public class UserRepository : IUserRepository { }
            """;

        var (_, diagnostics, _) = GeneratorTestHelper.RunGenerator(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "EM0007");
    }

    [Fact]
    public void EmitsEM0008_ForIdenticalTemplates()
    {
        const string source = """
            namespace Sample;
            public sealed class RepositoryOptions { public void SetTemplate(string a, string b) { } }
            public static class Config
            {
                public static void Setup(RepositoryOptions options) => options.SetTemplate("{repositoryName}Repo", "{repositoryName}Repo");
            }
            """;

        var (_, diagnostics, _) = GeneratorTestHelper.RunGenerator(source);

        Assert.Contains(diagnostics, d => d.Id == "EM0008");
    }

    [Fact]
    public void EmitsEM0009_ForTemplateWithoutPrefixOrSuffix()
    {
        const string source = """
            namespace Sample;
            public sealed class RepositoryOptions { public void SetTemplate(string a, string b) { } }
            public static class Config
            {
                public static void Setup(RepositoryOptions options) => options.SetTemplate("{repositoryName}", "I{repositoryName}Repository");
            }
            """;

        var (_, diagnostics, _) = GeneratorTestHelper.RunGenerator(source);

        Assert.Contains(diagnostics, d => d.Id == "EM0009");
    }
}
