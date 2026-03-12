# .NET DI with Internal Types — Factory Lambda Pattern

**Pattern:** Registering internal/sealed types with the .NET dependency injection container  
**Scope:** C#/.NET DI, encapsulation, library design  
**Author:** Lambert (C# Expert)  
**Date:** 2026-03-09

## The Problem

.NET's DI container (`Microsoft.Extensions.DependencyInjection`) uses reflection to instantiate types registered without explicit factories. **It can only invoke public constructors.**

If you have an internal type with an internal constructor (common for implementation details in libraries):

```csharp
internal sealed class RedisJobRepository
{
    internal RedisJobRepository(IConnectionMultiplexer multiplexer, Options options)
    {
        // ...
    }
}
```

Then this registration will **fail at runtime**:

```csharp
services.AddSingleton<RedisJobRepository>(); // ❌ No public constructor found
```

## The Solution: Factory Lambdas

Use an explicit factory lambda to construct the instance:

```csharp
var redisOptions = new RedisJobRepository.Options(ttlHours);
services.AddSingleton(sp => new RedisJobRepository(
    sp.GetRequiredService<IConnectionMultiplexer>(),
    redisOptions));
```

**Why this works:**
- The factory lambda has access to internal constructors (it's in the same assembly)
- The DI container just invokes the factory — no reflection on the type itself
- You control the exact dependencies passed to the constructor

## When to Use This Pattern

| Scenario | Use Factory Lambda? | Why |
|----------|---------------------|-----|
| Public class, public constructor | ❌ No | Auto-activation works fine |
| Public class, internal constructor | ✅ Yes | DI can't activate, but you want the type in public APIs |
| Internal class, internal constructor | ✅ Yes | Encapsulation — type is an implementation detail |
| Private nested class | ✅ Yes | Only accessible within containing type |

## Real-World Example: Jobs Service

### Repository Design

```csharp
// RedisJobRepository.cs
namespace PortalJobSystem.JobsService.Redis;

/// <summary>
/// Internal Redis data access layer for job records.
/// </summary>
internal sealed class RedisJobRepository
{
    private readonly IConnectionMultiplexer _multiplexer;
    private readonly TimeSpan _ttl;

    /// <summary>Configuration options for the Redis job repository.</summary>
    internal sealed record Options(int TtlHours);

    internal RedisJobRepository(IConnectionMultiplexer multiplexer, Options options)
    {
        _multiplexer = multiplexer ?? throw new ArgumentNullException(nameof(multiplexer));
        _ttl = TimeSpan.FromHours(options?.TtlHours ?? RedisConstants.DefaultTtlHours);
    }

    // Methods...
}
```

### Registration in ServiceCollectionExtensions

```csharp
// ServiceCollectionExtensions.cs
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddJobsService(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConn = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Redis connection string required");

        var ttlHours = configuration.GetValue<int?>("JobsService:RedisTtlHours")
            ?? RedisConstants.DefaultTtlHours;

        // Register IConnectionMultiplexer as singleton (thread-safe)
        services.AddSingleton<IConnectionMultiplexer>(
            _ => ConnectionMultiplexer.Connect(redisConn));

        // Register RedisJobRepository with factory lambda
        var redisOptions = new RedisJobRepository.Options(ttlHours);
        services.AddSingleton(sp => new RedisJobRepository(
            sp.GetRequiredService<IConnectionMultiplexer>(),
            redisOptions));

        // Register public IJobsService that uses the internal repository
        services.AddScoped<IJobsService>(sp =>
            new JobsService(
                sp.GetRequiredService<RedisJobRepository>(),
                sp.GetRequiredService<SqlJobFallbackReader>(),
                sp.GetRequiredService<ILogger<JobsService>>()));

        return services;
    }
}
```

### Why This Design?

1. **Encapsulation**: Consumers call `AddJobsService()`, not `new RedisJobRepository()`
2. **Configuration clarity**: Options record makes dependencies explicit
3. **Lifetime control**: Extension method enforces singleton for repositories, scoped for service
4. **Testing**: Internal types can still be tested via `InternalsVisibleTo`

## Alternative: Public Class with Factory Method

If the type **must** appear in public APIs (e.g., return types, generic constraints), consider:

```csharp
public sealed class RedisJobRepository
{
    // Internal constructor — consumers can't call 'new'
    internal RedisJobRepository(IConnectionMultiplexer multiplexer, Options options)
    {
        // ...
    }

    // Public factory method for DI registration
    public static RedisJobRepository Create(
        IConnectionMultiplexer multiplexer, 
        Options options)
    {
        return new RedisJobRepository(multiplexer, options);
    }
}

// Registration uses the factory method
services.AddSingleton(sp => RedisJobRepository.Create(
    sp.GetRequiredService<IConnectionMultiplexer>(),
    redisOptions));
```

**Trade-offs:**
- ✅ Type is visible in public APIs
- ✅ Constructor is still internal (can't be called by consumers)
- ❌ More ceremony (extra factory method)
- ❌ Doesn't prevent consumers from trying to instantiate (IntelliSense will show the type)

## Common Pitfalls

### ❌ Pitfall 1: Forgetting the Factory in Tests

```csharp
// This will fail if the type is internal
var repo = new RedisJobRepository(multiplexer, options);
```

**Solution:** Use the same factory pattern in test helpers:

```csharp
internal static class RepositoryFactory
{
    internal static RedisJobRepository CreateRedisRepository(
        IConnectionMultiplexer multiplexer,
        int ttlHours = 24)
    {
        var options = new RedisJobRepository.Options(ttlHours);
        return new RedisJobRepository(multiplexer, options);
    }
}
```

### ❌ Pitfall 2: Mixing Auto-Activation and Factory

```csharp
// Don't do this — inconsistent and error-prone
services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisConn)); // Factory

services.AddSingleton<RedisJobRepository>(); // Auto-activation (will fail!)
```

**Solution:** Be consistent. If one dependency needs a factory, use factories for all related types.

### ❌ Pitfall 3: Capturing Configuration at the Wrong Scope

```csharp
// Bad: Captures configuration at registration time, not resolution time
services.AddScoped(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var ttl = config.GetValue<int>("RedisTtl"); // ⚠️ Evaluated once at startup
    return new RedisJobRepository(multiplexer, new Options(ttl));
});
```

**Solution:** For static configuration, read it before the factory. For dynamic configuration, use `IOptionsSnapshot<T>`.

## Lifetimes and Factories

Factory lambdas respect the lifetime you specify:

```csharp
// Singleton: Factory invoked once, same instance for all requests
services.AddSingleton(sp => new RedisJobRepository(...));

// Scoped: Factory invoked once per scope (HTTP request, DI scope)
services.AddScoped(sp => new MyService(...));

// Transient: Factory invoked every time the service is resolved
services.AddTransient(sp => new MyCommand(...));
```

**Rule of thumb for repositories:**
- Redis/SQL connections: **Singleton** (thread-safe, reuse across requests)
- Repositories that hold connections: **Singleton** or **Scoped** (avoid transient)
- Domain services: **Scoped** (per-request isolation)

## Testing Internal Types

Use `InternalsVisibleTo` to expose internal types to test projects:

```xml
<!-- JobsService.csproj -->
<ItemGroup>
  <InternalsVisibleTo Include="JobsService.Tests" />
  <InternalsVisibleTo Include="JobsService.IntegrationTests" />
</ItemGroup>
```

Or in `AssemblyInfo.cs`:

```csharp
[assembly: InternalsVisibleTo("JobsService.Tests")]
[assembly: InternalsVisibleTo("JobsService.IntegrationTests")]
```

Then tests can construct internal types directly:

```csharp
// Allowed because of InternalsVisibleTo
var repo = new RedisJobRepository(mockMultiplexer, new Options(24));
```

## References

- [Microsoft Docs: Dependency Injection in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
- [Factory-based Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/extensibility?view=aspnetcore-10.0)
- [Service Lifetimes](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection#service-lifetimes)

---

**Key Takeaway:** Internal types with internal constructors cannot be auto-activated by the DI container. Use factory lambdas in your extension methods to control instantiation while maintaining encapsulation.
