# EntityMapper — Project Context & Engineering Guide

> **Current Status:** All core phases, generator validations, diagnostics (`EM0001`–`EM0009`), XML documentation, tests, samples, and `README.md` are **complete and verified**.

---

## 1. What We Have Done (Architecture & Key Decisions)

- **Multi-package layout (`package.slnf`):**
  - `EntityMapper.Models` (`net10.0`, zero dependencies): `IMapperExpression` and `MapperExpression<TSource, TResult>`.
  - `EntityMapper.Extensions` (`net10.0`, depends on `Models`): `Mapper.Create(...)` unbound and value-bound overloads.
  - `EntityMapper.Core` (`net10.0`, depends on `Extensions` & EF Core `10.0.16`): `UseMapping()`, `RepositoryOptions`, `ExpressionExpander`, `ExpandingVisitor`, `ParameterReplacer`, `ExpandedTreeValidator`, `EntityMapperOptionsExtension`, `EntityMapperQueryCompiler`, `MappingScope`, `MapperScope`, `MappingCache`, and `QueryProjectionRewriter`.
  - `EntityMapper.Generator` (`netstandard2.0`, `Microsoft.CodeAnalysis.CSharp` with `PrivateAssets="all"`): incremental Roslyn source generator shipped under `analyzers/dotnet/cs`.
- **`Mapper.Create` duality & in-memory execution:**
  - Unbound template overload: `Mapper.Create<TSource, TResult>(Expression<Func<TSource, TResult>> expression)` with `.InMemory(TSource source)`.
  - Value-bound overload: `Mapper.Create<TSource, TResult>(TSource source, Expression<Func<TSource, TResult>> expression)` with parameterless `.InMemory()`.
  - Expression tree stays the single source of truth; `.Compile()` is only used lazily for in-memory execution and rejected inside SQL projection trees.
- **Recursive fixed-point SQL expansion:**
  - `ExpressionExpander` expands nested `MapperExpression` calls, `.InMemory(...)` markers, and `static readonly` templates to a fixed point, stripping bound `source` instances in favor of the query root parameter.
  - `ExpressionExpander.ConfiguredMaxExpansionIterations` syncs directly with `RepositoryOptions.MaxExpansionIterations` configured during `UseMapping(...)`, with validation requiring values `>= 1`.
  - Uses standalone `ParameterReplacer` (no EF Core internal helpers).
- **EF Core query interception:**
  - `options.UseMapping(...)` registers `EntityMapperOptionsExtension` and wraps `IQueryCompiler` with `EntityMapperQueryCompiler`.
  - Generated proxies execute mapped queryable and async/scalar repository methods inside `MappingScope`, rewriting projections to SQL via `QueryProjectionRewriter` (applying predicates before projection on scalar queries).
- **Roslyn incremental source generator & diagnostics (`EM0001`–`EM0009`):**
  - Generic repository contracts use arity suffixes (`_1`, etc.) for proxy and extension names to prevent `CS0101` collisions.
  - Duplicate extension class checks (`EM0007`) run separately across interfaces and classes so matching interface/implementation pairs don't conflict.
  - Repository template rules enforce exact `{repositoryName}` token usage, distinct implementation/interface templates (`EM0008`), and required prefix/suffix affixes (`EM0009`).
- **Documentation & tests:**
  - Complete XML documentation applied to all public APIs across `Models`, `Extensions`, `Core`, `MappingSourceGenerator`, and generated `*MapProxy` / `*MapExtensions` templates.
  - `README.md` updated with setup requirements (required vs. optional `UseMapping`), `MaxExpansionIterations`, `SetTemplate`, `.Map(...)`, `.InMemory(...)`, `ExpressionExpander`, `MapperScope.Enter(...)`, and diagnostics table.
  - Unit, generator, and EF Core SQLite integration tests established in `tests/EntityMapper.Tests` and `tests/EntityMapper.Generator.Tests`.
  - Sample apps (`examples/EntityMapper.APISample` and `examples/EntityMapper.MinimalSample`) kept excluded from `.nupkg` packing via `package.slnf`.

---

## 2. Coding Conventions & Hard Constraints

- **Control & Edits:** Retain complete code and architecture control via direct chat instructions. Do not modify `.csproj` or `.slnx` files unless explicitly requested.
- **Namespaces:**
  - Core packages: `EntityMapper.Models`, `EntityMapper.Extensions`, `EntityMapper.Core`.
  - Examples use sample namespaces and remain excluded from `.nupkg` packing.
- **Architecture-Agnostic:** Works in single-project apps, minimal APIs, vertical slices, or Clean Architecture without enforcing DI or folder layouts.
- **API Ergonomics:**
  - No manual `<TRepository, TEntity, TResult>` boilerplate at call sites.
  - No `.Repository` hop on `.Map(...)` chains.
  - No discarded `this` parameter workaround forced on consumers.
  - Avoid requiring C# 14-only features in public APIs/examples.
- **EF Core & Roslyn:**
  - Minimum baseline: **EF Core `10.0.16` (`net10.0`)**.
  - Keep `EntityMapper.Generator` on `netstandard2.0` with `PrivateAssets="all"` on `Microsoft.CodeAnalysis.*`.
  - Local development/testing uses direct analyzer `<ProjectReference>` (`OutputItemType="Analyzer" ReferenceOutputAssembly="false" PrivateAssets="all"`).

---

## 3. Diagnostics Reference (`EM0001`–`EM0009`)

| ID | Severity | Description |
| :--- | :--- | :--- |
| `EM0001` | Warning | Unsupported `Mapper.Create` signature or non-lambda expression argument |
| `EM0002` | Warning | Ambiguous or unresolved repository entity type |
| `EM0003` | Info | Repository method is forwarded without projection rewriting |
| `EM0004` | Error | Concrete repository method must be `virtual`, `abstract`, or `override` for direct mapping |
| `EM0005` | Error | Sealed concrete repository cannot be subclass-proxied directly |
| `EM0006` | Warning | `SetTemplate` arguments must be constant strings containing `{repositoryName}` exactly once |
| `EM0007` | Warning | Duplicate generated repository extension class name (checked separately for interfaces and classes) |
| `EM0008` | Error | Implementation and interface templates must differ |
| `EM0009` | Error | Repository template must include a prefix or suffix around `{repositoryName}` |

---

## 4. Phase Status Checklist

- [x] **Phase 1: Repository & Package Layout** — `Models`, `Extensions`, `Core`, `Generator`, `package.slnf`, and `/examples` configured.
- [x] **Phase 2: Core API & `MapperExpression`** — Unbound/bound `Mapper.Create` and `.InMemory(...)` implemented with XML docs.
- [x] **Phase 3: Recursive SQL Expansion (EF Core 10.0.16)** — Fixed-point expansion, standalone `ParameterReplacer`, validation, and `MaxExpansionIterations` runtime sync complete.
- [x] **Phase 4: Incremental Source Generator** — Arity suffixes, template validation, diagnostics `EM0001`–`EM0009`, and XML docs on generated proxies/extensions complete.
- [x] **Phase 5: Testing, `/examples`, & Documentation** — Test suites, SQLite integration tests, sample apps, and `README.md` complete.