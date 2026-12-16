# Plan 5: Reduce duplicate release-definition, group and queue requests

## Priority and evidence

Medium priority.

In `IT.TFM\AzureDevOps\RestApi.cs`, `ListReleasesAsync` fetches release definitions and `GetClassicReleaseDeploymentSettingsAsync` fetches them again. The release/environment variable loops fetch every variable-group occurrence, and queue lookup fetches every applicable occurrence. `IT.TFM\AzureDevOpsScannerFramework\Scanner.cs` bridges those operations.

Calls are currently serialized. Repeated requests therefore add network latency and JSON allocation. No runtime request-count baseline has been collected yet.

## Objective

Reuse data within one bounded project-release scan without introducing long-lived caches, stale cross-scan data, cross-project collisions or exposure of variable values.

## Implementation steps

1. Trace release models and mapping to determine which definition fields survive the scanner boundary and whether the two responses have compatible schemas and endpoint semantics.
2. Select the simplest supported way to supply already-fetched definition data to variable extraction. Prefer a typed model and explicit ownership over raw JSON caches or casts. Do not silently skip a necessary request if the first response lacks required data.
3. Add bounded reuse of successful variable-group and queue results within the project-release scan. Include organization/project identity in keys where needed.
4. Reuse existing parsing helpers or extract one shared helper for repeated group parsing. Preserve environment isolation, variable precedence and secret/null handling.
5. Define lifetime and failure behavior explicitly. Do not cache failures as successful empty data or retain values across scans. End the reuse scope on success and failure; do not store unbounded data on the singleton API service.
6. Keep requests sequential for this plan. Do not combine caching with concurrent mutation of `Project`, `GroupId` or `QueueId`.
7. Existing broad parsing catches can hide incomplete variable scans. Record this as a behavior decision during implementation; any correction must explicitly log/propagate failures according to existing conventions, not introduce a new silent fallback.

## Validation

- Use synthetic definitions with repeated group/queue IDs across release and environment scopes. Assert exactly one successful fetch per unique key in the chosen scan scope.
- Assert definitions are not fetched twice where the first response is sufficient, and all required variable data still appears.
- Cover distinct projects/organizations with identical IDs, consecutive scans with changed data, failed fetch then retry, malformed JSON and scan failure cleanup.
- Verify merging/override semantics, environment independence and secret/null handling with synthetic values only.
- Build all affected API/scanner/model projects and run focused tests.
- Compare request counts, wall time and allocations against the same uncached fixture. Check retained cache objects after the scope ends.

## Acceptance criteria

- Required definition data is fetched once where compatible, and each successful shared lookup is fetched once per bounded scan key.
- Output matches existing valid-input behavior.
- No cross-scan stale data, unbounded retention or silent partial-success caching is introduced.
- Variable values, tokens and response bodies are never written to profiling logs or committed fixtures.

## Safety and dependencies

Complete Plan 4 first; prefer Plan 3 before measurement. Do not trade fewer requests for an application-wide memory cache. Use local synthetic HTTP responses for validation.

## Related memory reduction: unused approvals

The supplied managed-heap snapshot totals 119,390,424 bytes (approximately 114 MiB). It contains 11,327 approver objects accounting for 17,995,800 bytes in the supplied size columns. These figures do not establish a permanent leak or a guaranteed reduction of that size on subsequent runs.

The scanner does not consume release-environment pre/post-deployment approval metadata. The corresponding properties on `AzureDevOps.Models.Environment` now use Newtonsoft.Json's `JsonIgnore`, matching the serializer used by `RestApi`. This skips the unused approval/approver graphs rather than creating and then clearing them. Properties and model types remain available for explicit programmatic use, but approval fields are intentionally excluded from JSON serialization/deserialization with Newtonsoft.Json.

Regression tests use synthetic definitions to verify both ignored branches and preservation of release metadata, environment names, variable-group IDs, deployment queues and artifacts. Variable extraction uses its own narrow model and is unchanged. No request caching or streaming changes are included in this correction; bounded release processing remains a separate follow-up.
