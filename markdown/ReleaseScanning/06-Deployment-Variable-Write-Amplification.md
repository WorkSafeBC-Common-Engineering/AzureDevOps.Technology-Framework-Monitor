# Plan 6: Avoid rebuilding unchanged deployment settings

## Priority and evidence

Medium priority.

`IT.TFM\RepoScan.Storage.SqlServer\DeploymentSettings.cs` deletes deployment settings and then writes replacements. `IT.TFM\ProjectScannerSaveToSqlServer\Save.cs` loads old environments/variables for deletion and constructs new records for every environment/variable.

This applies to both classic releases and file-based deployment settings. It adds database writes and allocations; its measured contribution to the slowdown is unknown.

## Objective

Make an unchanged scan a database no-op for deployment data, and persist real changes atomically while preserving the complete intended settings snapshot.

## Implementation steps

1. Inspect table keys, cascades, consumers and both write overloads. Define environment identity and duplicate-environment behavior before matching existing records to incoming data.
2. Verify whether an existing synchronization helper can be reused. Compare every stored environment field and variable name/value using the repository's intended case and null/empty semantics.
3. Choose the simplest correct approach: detect an identical snapshot and skip writes; otherwise apply a validated delta or atomically replace the snapshot. Prefer the no-op guard plus atomic replacement if fine-grained matching would require speculative identity rules.
4. Move read/compare/update ownership into one bounded storage operation. Keep the SQL transaction short and never hold it during Azure DevOps calls.
5. Handle environment/variable additions, updates and removals, including an empty incoming snapshot. Do not leave stale records or merge a partial scan into apparently complete data.
6. Ensure failed replacement cannot leave settings deleted without replacements. Use existing transaction conventions and account for EF execution-strategy retries when introducing transactions.
7. Wire both classic-release and file-based callers to the same persistence contract. Preserve pipeline identity and failure visibility.
8. Define how simultaneous writes to the same pipeline are handled using existing concurrency conventions; do not silently overwrite conflicts if the repository already detects them.

## Validation

- With an isolated SQL Server database, cover first write, identical repeat, metadata change, variable value change, additions/removals, removed environment and empty snapshot.
- Include ordering-only differences, supported casing, null/empty semantics and duplicate identities according to the selected contract.
- Inject a failure during replacement and verify the prior complete snapshot survives rollback.
- Verify both caller overloads produce equivalent stored data and no unrelated pipeline records change.
- Count actual INSERT/UPDATE/DELETE commands: an identical scan must issue zero deployment-data mutations.
- Build affected storage/adapter projects and run focused persistence tests.
- Compare elapsed time, allocations and command counts for unchanged and changed fixtures; record transaction-log volume only if supported by the isolated test environment.

## Acceptance criteria

- Identical deployment snapshots produce no mutations.
- Changed snapshots persist completely and atomically, including removals.
- Both caller paths retain intended data semantics and errors remain visible.
- Write-count reduction is verified with SQL commands, not inferred from faster execution alone.

## Safety, dependencies and profiling baseline

Prefer completing Plans 1 and 2 first. Coordinate with Plan 5 so incomplete API data is not mistaken for an authoritative empty snapshot. Never benchmark deletion/replacement against production data.

For end-to-end profiling, use an isolated database and an approved small project. Run phase 1 only with `-s 1 -p <project-guid>`; this includes repository/build-pipeline work as well as release scanning, so attribute measurements to the release phase rather than treating total time as release-only. Use Visual Studio Performance Profiler (Alt+F2), memory snapshots and a separate CPU/.NET allocation capture. Track application and Visual Studio memory separately. No runtime trace has been collected so far, and none of these source findings proves the IDE crash cause.

Measure one work item at a time using the same fixture. Keep traces local and access-controlled because real scans can contain credentials or deployment-variable values.
