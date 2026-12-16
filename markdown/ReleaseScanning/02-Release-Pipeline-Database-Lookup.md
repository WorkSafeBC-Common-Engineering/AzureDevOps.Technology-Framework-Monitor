# Plan 2: Query only the requested release pipeline

## Priority and evidence

High priority.

`IT.TFM\ProjectScannerSaveToSqlServer\Read.cs`, in `IStorageReader.GetPipelineAsync`, loads a project and accesses its `Pipelines` navigation before filtering in memory. Lazy loading is enabled in `IT.TFM\ProjectScannerSaveToSqlServer\DataModels\ProjectScannerDB.cs`. `IT.TFM\RepoScan.Storage.SqlServer\DeploymentSettings.cs` invokes this lookup once per release.

This repeatedly materializes project pipelines. Runtime query counts, allocation volume and its contribution to the slowdown have not been measured.

## Objective

Perform a database-side lookup for one release pipeline without loading the project's pipeline collection or tracking unrelated entities.

## Implementation steps

1. Check all callers and the storage schema, including external pipeline ID versus database primary key, project identity, type casing and uniqueness expectations.
2. Replace navigation-collection filtering with a direct query over pipelines constrained by project ID, external pipeline ID and release type.
3. Use an EF-translatable type comparison compatible with the database's intended case-insensitive behavior. Do not place `StringComparison.OrdinalIgnoreCase` inside a SQL query without confirming provider support. Inspect collation and existing patterns before choosing the comparison.
4. Project directly into the existing return model, including project ID and optional blueprint value. Avoid lazy navigation access after materialization; use no tracking where applicable.
5. Preserve current missing/duplicate-match failure behavior and all returned field values. Do not silently return a default pipeline.
6. Review the execution plan before proposing an index. Add an index only if justified by the measured query and existing schema/migration conventions.

## Validation

- Cover correct project and external ID, same external ID in another project, non-release pipeline, supported type casing, missing match and duplicate match.
- Verify all projected fields, including an absent blueprint relationship.
- With an isolated SQL Server database, capture generated SQL and ensure filtering happens in SQL. Compare returned results with the current implementation.
- Use a fixture with many unrelated project pipelines. Confirm only the matching data is materialized and no project pipeline collection is loaded.
- Build the storage project and run focused lookup/integration tests.

## Acceptance criteria

- The lookup executes one filtered query without lazy-loading the full collection.
- Materialized/tracked entities do not grow with unrelated project pipeline count.
- Returned data and missing/duplicate behavior remain compatible.

## Safety and dependencies

Use synthetic data in an isolated database; do not modify production indexes during investigation. Prefer measuring after Plan 1, which may otherwise retain disposed lookup objects and obscure allocation improvements.
