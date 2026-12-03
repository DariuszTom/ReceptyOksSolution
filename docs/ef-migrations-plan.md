# Plan: Replace `EnsureCreated()` with EF Core Migrations

Status: **proposed** (no code changed yet)

## Current state

- `DatabaseExtensions.EnsureDatabaseCreated` (`ReceptyOks.Api/Extensions/DatabaseExtensions.cs`) calls `EnsureCreated()` synchronously at startup for `RecipeDbContext`; invoked from `Program.cs`.
- `HomeSeekerDbContext` shares the **same database** and has its own ad-hoc schema handling in `HomeSeekerExtensions.EnsureHomeSeekerTablesCreated` (`EnsureCreated` / `CreateTables()` / manual `ALTER TABLE … ADD` via `EnsureColumn`). This is the main complication: `EnsureCreated()` and migrations are mutually exclusive on one database (`EnsureCreated` does not create `__EFMigrationsHistory`, so `Migrate()` on an existing DB would try to re-create all tables).
- Existing databases: Aspire SQL container with a persistent volume (`receptyoks-sql-data`) in development, Azure SQL in production – both already created by `EnsureCreated`.
- `Microsoft.EntityFrameworkCore.Design 11.0.0` is already referenced; the `dotnet-ef` global tool is installed at 10.0.5 (needs 11.x).
- Tests: `CustomWebApplicationFactory` uses InMemory for `RecipeDbContext` and SQLite for `HomeSeekerDbContext` and calls `EnsureCreated()` itself; unit tests (`ShopingListCleanerTests`, `HomeSeekerCleanerTests`) also use `EnsureCreated()`.

## Phase 1 – Tooling and design decisions

1. Update the EF tool: `dotnet tool update -g dotnet-ef` (match the 11.x package versions).
2. Migration layout (recommended):
   - `ReceptyOks.Api/Migrations/Recipe/` for `RecipeDbContext`
   - `ReceptyOks.Api/Migrations/HomeSeeker/` for `HomeSeekerDbContext`
   - Each context uses its **own history table** so two contexts can coexist in one database:
	 `opts.MigrationsHistoryTable("__EFMigrationsHistory_Recipe")` and `…_HomeSeeker`. This requires extending `UseRecipeSqlServer` so the history table name (and `MigrationsAssembly`) can be passed per context.
3. Add an `IDesignTimeDbContextFactory<T>` for each context (in `ReceptyOks.Api/DbUtility/`) so `dotnet ef` does not need to boot `Program.cs` (which requires Key Vault / Aspire connection strings). The factory can use a dummy / `localhost,14330` connection string – scaffolding only needs the model, not a live DB.

## Phase 2 – Create the baseline migrations

4. Generate the initial migration for each context:

   ```
   dotnet ef migrations add InitialCreate --context RecipeDbContext --output-dir Migrations/Recipe --project ReceptyOks.Api
   dotnet ef migrations add InitialCreate --context HomeSeekerDbContext --output-dir Migrations/HomeSeeker --project ReceptyOks.Api
   ```

5. Verify the generated HomeSeeker `InitialCreate` contains **all** columns currently added by `EnsureColumn` (ScanLeaseUntil, ScanLeaseToken, OwnerId, PropertyTypes, PropertyType, MinRooms, DistanceFromCenterKm, DistanceIsApproximate, DevelopmentKey, Latitude, Longitude, CoordinatesApproximate, HomeLatitude, HomeLongitude, HomeLabel). If any column exists only as manual SQL, add it to the model first.
6. Review generated SQL with `dotnet ef migrations script --context …` and compare it against the real schema of the dev DB (Aspire container) to spot drift between the `EnsureCreated`-generated schema and the current model.

## Phase 3 – Baseline existing databases (critical for prod / dev volumes)

Existing databases already have all tables, so `InitialCreate` must be recorded as **applied without being executed**.

7. **Preferred – manual baseline script**: generate `dotnet ef migrations script --idempotent` and, for existing environments, run only the
   `INSERT INTO __EFMigrationsHistory_Recipe (MigrationId, ProductVersion) VALUES (…)` rows (and the HomeSeeker equivalent) against Azure SQL and the local container. Keep it in `scripts/Baseline-Migrations.sql`.
8. **Alternative – code-based baseline**: in the startup migrator, if `__EFMigrationsHistory_*` does not exist **but** a known table (`Recipes` / `SearchProfiles`) does, insert the baseline row programmatically before calling `Migrate()`. Safer for the "forgot to run the script" case, but adds complexity; keep for one release and remove afterwards.
9. Fresh databases (new Aspire volume, CI) simply run `Migrate()` which executes `InitialCreate`.

## Phase 4 – Replace the startup code

10. In `DatabaseExtensions.cs`, replace `EnsureDatabaseCreated` with an async `MigrateDatabaseAsync(this WebApplication app)`:
	- `await using var scope = …; await db.Database.MigrateAsync();`
	- Log pending migrations before (`GetPendingMigrationsAsync()`) and the result after, via `ILogger`.
	- Because `EnableRetryOnFailure` is enabled, run through `db.Database.CreateExecutionStrategy().ExecuteAsync(...)`.
	- Call from `Program.cs` as `await app.MigrateDatabaseAsync();`.
11. In `HomeSeekerExtensions.cs`, delete `EnsureHomeSeekerTablesCreated`, `EnsureColumn`, `ColumnExists` and the `CreateTables()` path; replace with the same `MigrateAsync` for `HomeSeekerDbContext` (ideally a generic `MigrateAsync<TContext>` helper used by both). Update the XML doc that says "project doesn't use migrations".
12. Keep the `db.Database.IsSqlServer()` guard – skip `Migrate()` when the provider is not SQL Server (tests use InMemory / SQLite); those callers keep `EnsureCreated()` on their side.
13. **Concurrency**: with multiple API instances, parallel `Migrate()` calls can collide. EF Core 9+ takes a migration lock (`sp_getapplock`) on SQL Server – confirm it is present in EF 11; otherwise add an application lock around the migrator.

## Phase 5 – Tests and CI

14. `CustomWebApplicationFactory`: no behavioral change expected (InMemory / SQLite skip the migrator); keep `EnsureCreated()` in `CreateHost`.
15. Re-run `ReceptyOks_UnitTests` and `ReceptyOks.Api.IntegrationTests`.
16. Add a **model-snapshot drift test** (NUnit, `Method_Scenario_ExpectedResult`): build both contexts with SQL Server options (no connection needed), resolve `IMigrationsModelDiffer` and assert `GetDifferences(snapshot, currentModel)` is empty. This fails CI whenever the model changes without a migration.
17. Add a CI step in `.github/workflows/dotnet.yml`: `dotnet ef migrations has-pending-model-changes --context …` for both contexts (or rely on the test above).
18. Optional: produce an idempotent SQL script as a build artifact (`dotnet ef migrations script --idempotent -o artifacts/recipe.sql`) in `docker-to-ACR.yml` so migrations can be applied outside the app if runtime DDL permissions are revoked later.

## Phase 6 – Rollout

19. Production order of operations:
	1. Run the baseline `INSERT` into both history tables on Azure SQL (Phase 3) **before** deploying the new image.
	2. Deploy the API; on startup `Migrate()` finds `InitialCreate` already applied → no-op.
	3. Verify logs ("No pending migrations") and `/health` (`AddDbContextCheck`).
20. Local Aspire volumes: either run the baseline script against `localhost,14330`, or delete the `receptyoks-sql-data` volume and let migrations create a fresh DB (document in README). Update `scripts/Import-ProductionDatabase.ps1` to also import / insert the history tables.
21. `rollback.yml`: rolling back the image does **not** roll back the schema; future migrations should be additive and backward-compatible (expand / contract) so the previous image keeps working.

## Phase 7 – Documentation and cleanup

22. Update `.github/copilot-instructions.md` (API section): "Schema changes go through EF Core migrations: `dotnet ef migrations add <Name> --context <RecipeDbContext|HomeSeekerDbContext> --output-dir Migrations/<Recipe|HomeSeeker>`; never use `EnsureCreated()` in app code".
23. Remove the `Microsoft.EntityFrameworkCore.Infrastructure` / `Storage` usings and `IRelationalDatabaseCreator` usage left in `HomeSeekerExtensions.cs`.
24. Extend this document (or README) with: adding a migration, baselining, generating scripts, and what to do when the drift test fails.

## Risks / open questions

- **Schema drift** between what `EnsureCreated` built originally and today's model (index or max-length changes). Mitigation: Phase 2 step 6 – diff the real DB against `InitialCreate` SQL before baselining; any differences become a second migration (`AlignWithModel`).
- **Two contexts, one DB**: separate history tables are mandatory; neither migration may touch the other context's tables (the models don't share entities, so this should be clean).
- **Runtime DDL permissions** on Azure SQL: the app identity needs `db_ddladmin` (already true, since `EnsureCreated` / `ALTER TABLE` work today).
- **Assumptions**: migrations live in `ReceptyOks.Api` (not a separate project); both contexts are migrated at API startup (not via a separate migration job); HomeSeeker's `EnsureColumn` logic is fully replaced rather than kept alongside migrations.
