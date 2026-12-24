# EntityMapper

EntityMapper lets you write projection expressions once, reuse them in memory or inside EF Core queries, and map repository results without manual generic boilerplate or an extra `.Repository` hop. Install it through the NuGet Package Manager (`EntityMapper.Core` for EF Core and repository mapping, or `EntityMapper.Extensions` / `EntityMapper.Models` if you only need mapping expressions).

## How It Works

You define projections with `Mapper.Create(...)`, which returns a `MapperExpression<TSource, TResult>` that keeps its expression tree intact. In memory, `.InMemory(...)` evaluates that projection directly. In EF Core, `UseMapping()` hooks into query execution so calls to `.Map(...)` on your repositories expand nested mappers and `.InMemory(...)` markers into SQL projections before the query runs.

## Usage

### 1. Define Mappers

#### Unbound `static readonly` Templates

Use unbound templates for reusable definitions that can be called with `.InMemory(entity)` both in memory and inside nested SQL queries:

```csharp
using EntityMapper.Extensions;
using EntityMapper.Models;

public static class UserMappers
{
    public static readonly MapperExpression<RefreshToken, TokenExpiryDto> TokenExpiryTemplate =
        Mapper.Create<RefreshToken, TokenExpiryDto>(rt => new TokenExpiryDto
        {
            ExpiresOn = rt.ExpiresOn
        });

    public static readonly MapperExpression<User, UserLoginDto> UserLoginTemplate =
        Mapper.Create<User, UserLoginDto>(user => new UserLoginDto
        {
            Id = user.Id,
            Email = user.Email,
            UserName = user.UserName,
            RefreshTokens = user.RefreshTokens
                .Select(rt => TokenExpiryTemplate.InMemory(rt))
                .ToList()
        });
}
```

#### Value-Bound Extension Methods

Bind a source instance when you want fluent extension-method calls with parameterless `.InMemory()`:

```csharp
using EntityMapper.Extensions;
using EntityMapper.Models;

public static class UserMappings
{
    public static MapperExpression<RefreshToken, TokenExpiryDTO> ToTokenExpiryDTO(this RefreshToken refreshToken)
        => Mapper.Create(refreshToken, rt => new TokenExpiryDTO(rt.ExpiresOn));

    public static MapperExpression<User, UserLoginDTO> ToUserLoginDTO(this User user)
        => Mapper.Create(user, u => new UserLoginDTO(
            u.Id,
            u.UserName,
            u.Email,
            u.RefreshTokens
                .Select(rt => rt.ToTokenExpiryDTO().InMemory())
                .ToList()));
}
```

When expanded for SQL, any bound source captured by `Mapper.Create(source, expression)` is ignored in favor of the query root parameter.

### 2. Map In Memory

```csharp
// Unbound template: pass the source entity to InMemory(source)
UserLoginDto fromTemplate = UserMappers.UserLoginTemplate.InMemory(user);

// Value-bound mapper: call parameterless InMemory()
UserLoginDTO fromExtension = user.ToUserLoginDTO().InMemory();

// Bound null source: HasBoundSource is true and InMemory() runs safely
MapperExpression<User?, int> boundNull = Mapper.Create<User?, int>(null, u => u == null ? -1 : u.Id);
int id = boundNull.InMemory(); // -1
```

Calling parameterless `.InMemory()` on an unbound template throws `InvalidOperationException`.

### 3. Enable on `DbContext`

Only `options.UseMapping()` is **required** to enable EF Core SQL projection rewriting. The configuration callback, `MaxExpansionIterations`, and `SetTemplate(...)` are all **optional**:

```csharp
using EntityMapper.Core.Extensions;
using Microsoft.EntityFrameworkCore;

// Minimal setup (required)
services.AddDbContext<ApplicationDBContext>(options =>
{
    options.UseSqlite(connectionString);
    options.UseMapping();
});

// Customized setup (optional)
services.AddDbContext<ApplicationDBContext>(options =>
{
    options.UseSqlite(connectionString);
    options.UseMapping(repoOptions =>
    {
        repoOptions.MaxExpansionIterations = 32;
        repoOptions.SetTemplate("{repositoryName}Repository", "I{repositoryName}Repository");
    });
});
```

#### Configuration Options

* **`MaxExpansionIterations`** *(optional, default: `32`)*: The maximum number of passes EntityMapper runs when recursively expanding nested `MapperExpression` calls and `.InMemory(...)` markers into a single SQL expression tree. If expansion does not converge within this limit (for example, due to a deeply nested or cyclic mapper reference), an `InvalidOperationException` is thrown.
* **`SetTemplate(implementationTemplate, interfaceTemplate)`** *(optional, defaults: `"{repositoryName}Repository"` and `"I{repositoryName}Repository"`)*: Overrides the naming conventions used to discover repository classes and interfaces.
  * Both arguments must be compile-time constant strings containing `{repositoryName}` exactly once.
  * Each template must include a prefix or suffix around `{repositoryName}`.
  * Implementation and interface templates cannot be identical.

### 4. Map Repository Queries with `.Map(...)`

```csharp
// With a MapperExpression selector (nested mappers and .InMemory() calls expand to SQL)
UserLoginDTO? user = await userRepository
    .Map(u => u.ToUserLoginDTO())
    .GetByEmailAsync("ada@example.com", cancellationToken);

List<UserLoginDTO> users = await userRepository
    .Map(u => u.ToUserLoginDTO())
    .GetAllAsync(cancellationToken);

// With an inline projection lambda
var summary = await userRepository
    .Map(u => new { u.Id, u.Email })
    .FirstOrDefaultByUserNameAsync("ada", cancellationToken);
```

### 5. Expand Expressions Directly in LINQ

Use `ExpressionExpander` when projecting directly against a `DbSet<T>` or `IQueryable<T>`:

```csharp
using EntityMapper.Models.Expressions;
using Microsoft.EntityFrameworkCore;

var projection = ExpressionExpander.Expand<User, UserLoginDto>(
    u => UserMappers.UserLoginTemplate.InMemory(u));

UserLoginDto? result = await context.Users
    .Where(u => u.Email == "ada@example.com")
    .Select(projection)
    .SingleOrDefaultAsync(cancellationToken);
```

`ExpressionExpander` also exposes `ExpandWithoutType(...)` for untyped `LambdaExpression` trees and `UnwrapMapperExpression(...)` for selectors returning `MapperExpression<TSource, TResult>`.

### 6. Ambient Projection Scopes (`MapperScope.Enter`)

Use `MapperScope.Enter(...)` when you want to attach a projection to the current async execution flow so downstream code (such as a custom repository method, helper, or query pipeline) can read it without passing the projection through every method parameter:

```csharp
using EntityMapper.Models.Scopes;
using EntityMapper.Models;

// Caller enters a scope with the projection to apply
using (MapperScope.Enter(UserMappers.UserLoginTemplate))
{
    await userService.LoadUsersAsync(cancellationToken);
}

// Downstream code reads the active projection from the ambient scope
public async Task<List<UserLoginDto>> LoadUsersAsync(CancellationToken cancellationToken)
{
    if (MapperScope.Current?.Projection is MapperExpression<User, UserLoginDto> mapper)
    {
        return await context.Users
            .Select(mapper.Expression)
            .ToListAsync(cancellationToken);
    }

    throw new InvalidOperationException("No active projection found in MapperScope.Current.");
}
```

Disposing the `MapperScope` restores the previous ambient scope automatically (including nested `using` blocks).

## Diagnostics

| ID | Severity | Meaning |
| --- | --- | --- |
| `EM0001` | Warning | Unsupported `Mapper.Create` signature or non-lambda expression argument |
| `EM0002` | Warning | Ambiguous or unresolved repository entity type |
| `EM0003` | Info | Repository method is forwarded without projection rewriting |
| `EM0004` | Error | Concrete repository method must be `virtual`, `abstract`, or `override` for direct mapping |
| `EM0005` | Error | Sealed concrete repository cannot be subclass-proxied directly |
| `EM0006` | Warning | `SetTemplate` arguments are not constant strings or lack exact `{repositoryName}` |
| `EM0007` | Warning | Duplicate generated extension class name |
| `EM0008` | Error | Implementation and interface templates are identical |
| `EM0009` | Error | Repository template lacks a prefix or suffix around `{repositoryName}` |