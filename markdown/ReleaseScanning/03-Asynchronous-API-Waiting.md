# Plan 3: Remove blocking from API coordination and delays

## Priority and evidence

High priority.

`IT.TFM\AzureDevOps\RestApi.cs` uses a static `Semaphore`, synchronous `WaitOne`, retry `Thread.Sleep` and throttle `Thread.Sleep` inside the asynchronous request path. The semaphore covers request processing, content consumption and delays.

The code confirms serialization and blocked threads, but thread-pool starvation has not been measured. Serialization may be intentional protection against throttling and shared mutable request state.

## Objective

Stop blocking worker threads while preserving current request serialization, retry limits and throttling behavior. Do not increase concurrency as part of this change.

## Implementation steps

1. Inspect every use of the gate and throttle helper, including retry failures and ZIP downloads. Document shared mutable API fields and the client dictionary before considering any concurrency changes.
2. Replace the synchronous semaphore with `SemaphoreSlim` and await acquisition. Enter the release `try/finally` only after acquisition succeeds.
3. Replace retry sleeps with awaited delays, preserving retry count and delay progression.
4. Make throttling asynchronous and await its delay. Preserve existing supported header behavior; add standards-compliant `Retry-After` parsing only as an explicitly tested behavior improvement, not an incidental rewrite.
5. Keep serialization across the same operation boundary. Do not move a rate-limit delay outside the gate or parallelize requests without a separate design for shared state and server limits.
6. If cancellation is added, thread it through interfaces and callers consistently, distinguish cancellation from retriable failures and release the gate on all acquired paths. Do not introduce partial cancellation support just for this refactor.
7. Preserve repository logging and exception propagation; do not add broad catches or silent success fallbacks.

## Validation

- Use synthetic HTTP responses; never exercise real server throttling intentionally.
- Cover immediate success, transient transport failures, retry exhaustion, throttle delay, response/content failure and exception followed by a successful request.
- Verify the exact retry count, delay schedule, single-request concurrency limit and absence of semaphore over-release/deadlock.
- Keep delay tests deterministic using existing test facilities where available; avoid fragile wall-clock thresholds.
- Build the API project and run focused HTTP tests.
- In a safe fixture, compare wall time, thread-pool queue length and thread counts. CPU sampling alone cannot explain network waits.

## Acceptance criteria

- No synchronous waits or sleeps remain in the affected asynchronous API coordination path.
- Request serialization and retry/throttle contracts remain intact.
- Every acquired gate is released on success and failure.
- Measurements show reduced blocked-thread pressure; do not promise lower network latency from this change alone.

## Safety and dependencies

Coordinate with Plan 4 around response ownership. Keep concurrency changes separate from all six plans until shared request state and throttling are explicitly redesigned.
