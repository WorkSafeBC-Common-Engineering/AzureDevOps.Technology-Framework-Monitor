# Plan 1: Bound database service lifetimes

## Priority and evidence

High priority; addressed first because it is a plausible memory-retention mechanism.

Baseline evidence before implementation:

- `IT.TFM\TfmScanWithToken\ServiceRegistration.cs` registered disposable storage readers/writers as keyed transients.
- `IT.TFM\ProjectDataFramework\ServiceProviderAccessor.cs` resolved them through the application-level provider.
- `IT.TFM\Storage\StorageFactory.cs` resolved and initialized a service for each call.
- `IT.TFM\ProjectScannerSaveToSqlServer\DbCore.cs` held the database context and disposed it explicitly.

Microsoft DI tracks disposable transients resolved from a root provider until that provider is disposed. Manual disposal does not remove its tracking references. Whether the disposed objects retain significant context/entity memory requires measurement; this is not yet a proven explanation of the Visual Studio crash.

## Objective

Keep database services and their contexts owned by a bounded operation scope, rather than retained for the entire application run. Preserve keyed storage selection, initialization, caller behavior and explicit error propagation.

## Implementation steps

1. Inventory every storage reader/writer factory call and its disposal boundaries, including SQL storage adapters, reports, parsers and scanners. Identify parallel operations and any returned deferred enumerations.
2. Choose one ownership model before editing. Prefer operation-scoped DI resolution through an explicitly owned scope; the scope must outlive every awaited operation and own the resolved disposable services. An ownership wrapper may be necessary to preserve the factory API. Do not switch a global provider per operation or use an ambient mutable scope.
3. Ensure each independent operation gets its own context. Do not share a context across parallel tasks or introduce singleton readers/writers.
4. Wire the factory, adapters and relevant registrations consistently. Materialize results that must survive scope disposal. Resolve asynchronous disposal requirements explicitly.
5. Ensure failed initialization and exceptional exits also dispose the operation scope. Keep provider shutdown disposal safe, and do not mask initialization/database failures.
6. Update storage ownership documentation and comments only where the ownership contract is non-obvious.

## Validation

- Test repeated reader/writer creation, keyed selection and initialization, successful completion, initialization failure and operation failure.
- Verify services are disposed exactly once by the chosen owner, scopes are not leaked and parallel operations have distinct contexts.
- Test any deferred-result consumers after the operation has ended.
- Build the affected projects and run existing focused storage/DI tests; add regression tests in the existing test project where feasible.
- In a synthetic fixture or isolated test database, execute increasing operation counts. Compare heap snapshots after equivalent completed work and collection points. Examine paths to root for readers, writers and contexts; do not rely on working set alone.

## Acceptance criteria

- Completed operations are not retained by the application's root DI disposal tracking.
- Context/service lifetime is bounded by its operation on both success and failure.
- Storage results and exception behavior remain unchanged.
- Profiling shows retained object counts do not grow proportionally with completed operations. Record actual measurements before declaring the memory issue fixed.

## Safety and dependencies

No live scan is needed for DI lifetime tests. Use an isolated database for integration tests. Implement this independently of caching or HTTP concurrency changes so its effect can be measured separately.

## Implemented ownership contract

- The storage factories now return `StorageOperation<IStorageReader>` or `StorageOperation<IStorageWriter>`. Each operation creates its own DI scope, resolves the configured keyed service inside it and initializes it. Resolution/initialization failures dispose the scope and propagate the error.
- SQL readers/writers are registered as keyed scoped services. Root resolution is rejected by the application's existing scope validation.
- Dispose the operation, not `operation.Service`. The scope owns the service and its dependencies. Keep the operation alive through all awaits and any deferred enumeration. Synchronous and asynchronous operation disposal are supported; repeated disposal does not dispose the scope again. Service access after disposal throws.
- SQL adapters for repositories, pipelines, files, file details, deployment settings and NuGet, plus Python version loading and both metrics-writing paths, use the new owner. The two metrics paths previously missing disposal are now bounded too.
- Adapter sequence results are materialized before leaving the operation. SQL storage readers were inspected: they return detached project models/materialized data rather than live EF queries. No database-query optimization or HTTP behavior change was included.
- No ambient scope, global provider switching or shared parallel database context was introduced.

```csharp
using var operation = Storage.StorageFactory.GetStorageWriter();
await operation.Service.SaveReleaseAsync(release);
```

This intentionally changes the factory return type; every repository caller and adapter helper was updated together. New callers must follow the same ownership contract.

## Verification results

- Build of `IT.TFM\Tests\UnitTests\PythonVersionUnitTests\PythonVersionUnitTests.csproj`, including its application project dependencies: successful.
- Focused `StorageLifetimeTests` and `LoggingTests`: 19 passed, 0 failed.
- Tests cover configured key/configuration, initialization and resolution failure cleanup, operation failure, awaited lifetime, 32 parallel operations with distinct context dependencies, idempotent sync/async disposal, post-disposal access and materialized results.
- At 10, 100 and 1,000 synthetic reader/writer operation pairs, all services and synthetic context dependencies were disposed exactly once and their weak references were collectible after forced GC while the root provider remained alive. These tests do not access confidential configuration, Azure DevOps or SQL Server.

The DI retention mechanism is corrected and verified with synthetic services. Actual EF heap snapshots, end-to-end memory/throughput measurements and the cause of the Visual Studio crash remain unverified; use the isolated profiling workflow before attributing the crash or declaring all memory issues resolved.
