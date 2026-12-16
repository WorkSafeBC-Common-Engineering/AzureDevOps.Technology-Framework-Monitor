# Plan 4: Dispose every HTTP response deterministically

## Priority and evidence

Medium priority; a small resource-lifetime correction.

`IT.TFM\AzureDevOps\RestApi.cs`, in `CallApiAsync`, disposes each request but does not explicitly dispose the returned `HttpResponseMessage`. The method uses `ResponseHeadersRead` and has success, not-found, error and ZIP branches.

This establishes missing deterministic disposal, not a measured socket leak. Fully consumed successful bodies and unread error bodies can have different connection behavior.

## Objective

Dispose each received response and its content on every exit, after all content processing has completed. Preserve reusable HTTP clients and existing API results.

## Implementation steps

1. Read the complete retry, throttling and ZIP extraction paths before changing ownership.
2. Place the successfully obtained response inside a disposal scope covering throttling, status checks and body consumption.
3. Ensure not-found returns, non-success exceptions, content-read failures and ZIP extraction failures all leave that scope.
4. Establish explicit stream ownership for ZIP extraction and await completion before disposing the response. Do not return a response-owned stream outside the scope.
5. Keep `HttpClient` reuse unchanged; do not create/dispose a client per request.
6. Preserve existing retry boundaries: do not accidentally retry failed content consumption or application exceptions when moving code.

## Validation

- Use a local/synthetic HTTP handler and disposable tracking content to verify response content disposal on JSON success, not found, server error, body-read failure, ZIP success and ZIP failure.
- Verify content remains available until processing finishes and request disposal still occurs on each attempt.
- Confirm sequential requests still work after every branch and the gate is released.
- Verify the reusable client is not disposed per call.
- Build the API project and run focused request tests.
- If profiling is needed, compare connection/handle counts and retained HTTP objects over repeated synthetic responses, including unread error responses.

## Acceptance criteria

- Every received response is disposed exactly once on all paths.
- No body/stream is used after disposal.
- API return values, status handling, retries and client reuse are unchanged.

## Safety and dependencies

There are existing user edits in the environment-variable parsing portion of `RestApi.cs`; preserve them. Batch only the response-lifetime edits in this work item. Coordinate the disposal scope with Plan 3, but verify this correction separately.
