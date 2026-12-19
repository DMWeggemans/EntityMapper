# EntityMapper — Project Context & Engineering Guide

> **Current Status:** Implementation is **PAUSED**. Do not modify repository or package files until the user explicitly unpauses.

---

## 1. What We Have Done (Decisions & Design Analysis)

- **Audited the mock `.txt` sketch** against C# language rules and EF Core query translation:
  - Confirmed the package dependency graph (`Models` → `Extensions` → `Core`) and EF Core `AddDbContext` configuration hook (`UseGenericRepository<IRepository, Repository>().UseMapping()`) are viable.
  - Identified why returning `IUserRepository` directly from `.Map(...)` cannot morph `GetByEmailAsync` from `Task<User?>` to `Task<UserLoginDTO?>` (C# binds method return types statically), validating the need for a Roslyn incremental source generator to emit typed proxy/forwarding methods without a `.Repository` hop.
  - Confirmed C# does **not** support overloading the `()` invocation operator, so a single identifier cannot simultaneously be a zero-arg method (`token.ToTokenExpiryDTO()`) and a property with `.InMemory()` (`token.ToTokenExpiryDTO.InMemory()`).
  - Rejected runtime mode-checking (`if (isSql)` / `AsyncLocal` inside a method) as a fix for EF Core SQL translation, because EF Core translates the `MethodCallExpression` before the method body ever runs.
  - Rejected `.Compile()` inside nested projection expression trees because EF Core cannot translate it to SQL.
- **Finalized the `Mapper.Create` duality:**
  - Unbound template overload: `Mapper.Create<TSource, TResult>(Expression<Func<TSource, TResult>> expression)` with `.InMemory(TSource source)` (supports `public static readonly MapperExpression<TSource, TResult>` fields).
  - Value-bound overload: `Mapper.Create<TSource, TResult>(TSource source, Expression<Func<TSource, TResult>> expression)` with `.InMemory()`.
- **Inspected the current GitHub snapshot** (`dmweggemans/entitymapper`, commit `cfe1cfecaa7afe3ff9568a3b61d2df9695aa2f32`):
  - Currently contains only `EntityMapper.Core`, `EntityMapper.Generator`, and `EntityMapper.slnx`.
  - `EntityMapper.Models`, `EntityMapper.Extensions`, tests, and `/examples` do not exist yet.
- **Confirmed NuGet & Roslyn strategy:**
  - Shipping Roslyn incremental generators in NuGet packages under `analyzers/dotnet/cs` is standard .NET practice.
  - Local development/testing must use direct analyzer `<ProjectReference>` (`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`) instead of packing `.nupkg` on every edit.

---

## 2. Coding Conventions & Hard Constraints

- **Implementation Gate:** Stay paused until explicitly told to build.
- **Namespaces:**
  - Core package namespaces are strictly:
    - `EntityMapper.Models`
    - `EntityMapper.Extensions`
    - `EntityMapper.Core`
  - Example namespaces (`Project.Application.Extensions`, `Project.Domain.Interfaces`, `Project.Infrastructure.Repositories`) are **only** for `/examples` and should be ignored until `/examples` is built.
- **Architecture-Agnostic / Programmer-Friendly:**
  - Must work outside Clean Architecture (single-project apps, minimal APIs, vertical slices, etc.). Do not require `Domain`/`Application`/`Infrastructure` splits or special DI layouts.
- **Repository Structure:**
  - Do not cling to the old repo structure/file contents if a clean reset is better, **but keep readable folders** (e.g., `Extensions`, `Functions`, `Interfaces`, `Models`, `Enums`, `Generations`).
  - Keep `/examples` excluded from `.nupkg` packing.
- **API Ergonomics:**
  - **No manual generic boilerplate** (`<TRepository, TEntity, TResult>`) at call sites—infer types from the repository and expression.
  - **No `.Repository` hop** on `.Map(...)` chains (e.g., `await _userRepository.Map(u => u.ToUserLoginDTO()).GetByEmailAsync(...)`).
  - **No discarded `this` parameter** workaround forced on consumers for mapper definitions.
  - Support both:
    - `static readonly MapperExpression<TSource, TResult>` templates with `.InMemory(entity)`.
    - Extension/method-style calls (`user.ToUserLoginDTO().InMemory()` and `t.ToTokenExpiryDTO()` inside queries).
- **Expression Expansion & EF Core:**
  - **EF Core 10.0.16 (`net10.0`)** is the minimum baseline.
  - Do **not** depend on internal EF Core helpers (such as `ReplacingExpressionVisitor`); use a custom standalone parameter-replacement visitor.
  - `.Map(...)` must **auto-inline and recursively expand** (fixed-point) all nested `MapperExpression`s, bound/unbound `InMemory()` markers, and `static readonly` mapper references before EF Core 10 translates the query.
  - Strip/ignore bound `source` values during SQL expansion, preserve outside parameters as queryable values, and fail loudly on untranslatable nodes instead of falling back silently to client evaluation.
- **Compiler & Roslyn Compatibility:**
  - Target the **lowest compiler/Roslyn version** compatible with EF Core 10.0.16 and `IIncrementalGenerator`.
  - Keep `EntityMapper.Generator` on `netstandard2.0` with `PrivateAssets="all"` on `Microsoft.CodeAnalysis.*` references.
  - Avoid requiring C# 14-only features (such as `extension(...)` blocks) in public APIs/examples so programmers on lower `<LangVersion>` settings aren't blocked.
  - **Zero generator lag:** One build must pick up generated types cleanly.

---

## 3. What We Need To Do Next (Action Checklist)

### Phase 1: Repository & Package Layout
- [ ] Add `EntityMapper.Models` (zero dependencies) and `EntityMapper.Extensions` (depends on `EntityMapper.Models`).
- [ ] Wire `EntityMapper.Core` to `EntityMapper.Extensions` (transitive `Models`) and update `EntityMapper.slnx`.
- [ ] Remove Clean Architecture assumptions from the core API and refactor/drop legacy scope/proxy files that don't match the new `.Map(...)` contract while keeping readable folders.
- [ ] Reserve `/examples` (excluded from packing) for after core + generator are verified.

### Phase 2: Core API & `MapperExpression`
- [ ] Implement `MapperExpression<TSource, TResult>` with:
  - Unbound `InMemory(TSource source)` overload.
  - Bound `InMemory()` overload.
  - Expression tree kept as the single source of truth (no `.Compile()` inside nested query trees).
- [ ] Implement `Mapper.Create(...)` overloads for both unbound `(expression)` and bound `(source, expression)` usage.
- [ ] Resolve `ToUserLoginDTO` / `ToTokenExpiryDTO` field-vs-call naming cleanly under C# rules without requiring discarded `this` parameters.
- [ ] Enforce `IRepository<TEntity>` inference so callers never write `<TRepository, TEntity, TResult>`.

### Phase 3: Recursive SQL Expansion (EF Core 10.0.16)
- [ ] Pin `EntityMapper.Core` to EF Core `10.0.16` (`net10.0`).
- [ ] Audit/replace `ExpandingVisitor`, `ExpressionExpander`, and `ParameterReplacer` with a standalone parameter-mapping visitor.
- [ ] Implement fixed-point recursive inlining for nested `MapperExpression` calls, `InMemory()` markers, and `static readonly` templates.
- [ ] Strip bound `source` receivers during expansion and surface explicit diagnostics for untranslatable/unregistered expressions.

### Phase 4: Incremental Source Generator (`EntityMapper.Generator`)
- [ ] Audit `MappingSourceGenerator.cs`, `TryInspectMapper.cs`, `TryInspectRepository.cs`, `GenerateMappingConfiguration.cs`, and `GenerateServiceRegistrations.cs` against the finalized `.Map(...)` contract.
- [ ] Narrow incremental triggers and minimize heavy `Collect()` pipelines for single-build speed.
- [ ] Enable `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` during local development.
- [ ] Keep `EntityMapper.Generator` on `netstandard2.0` with `PrivateAssets="all"` pinned to the lowest needed Roslyn API version.

### Phase 5: Testing, `/examples`, & Release Hygiene
- [ ] Wire test projects to `EntityMapper.Generator` using direct analyzer `<ProjectReference>` (`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`).
- [ ] Add unit tests for `InMemory()` / `InMemory(source)` and generator diagnostics.
- [ ] Add EF Core 10 SQLite/provider integration tests for flat, nested, and `static readonly` `.Map(...)` projections.
- [ ] Build `/examples` using `Project.*` namespaces (excluded from `.nupkg` packing).
- [ ] Smoke-test `.nupkg` packaging (`analyzers/dotnet/cs` and any `buildTransitive/` wiring) only after all project-reference tests pass.