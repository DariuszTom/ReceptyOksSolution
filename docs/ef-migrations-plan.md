# EF Core migrations

Status: **implemented** (replaced `EnsureCreated()` / manual `ALTER TABLE`).

## How it works

- Two contexts share one database, each with its own history table:
  - `RecipeDbContext` → `Migrations/Recipe`, history table `__EFMigrationsHistory_Recipe`
  - `HomeSeekerDbContext` → `Migrations/HomeSeeker`, history table `__EFMigrationsHistory_HomeSeeker`
  (configured in `DatabaseExtensions.UseRecipeSqlServer`).
- `MigrationExtensions.MigrateDatabasesAsync()` runs at API startup (`Program.cs`) for both contexts:
  1. Skips non-SQL Server providers (tests use InMemory/SQLite and call `EnsureCreated()` themselves).
  2. **Auto-baseline**: if the history table does not exist but a sentinel table does (`Recipes` / `SearchProfiles`),
	 the database predates migrations – the first migration (`InitialCreate`) is recorded as applied without executing it.
  3. Logs pending migrations and calls `MigrateAsync()` (inside the retry execution strategy).
- `MigrateAsync()` on SQL Server takes a migration lock, so parallel API instances do not collide.
- The app identity on Azure SQL needs `db_ddladmin` (see `ReceptyOks.Api/.azure/main.bicep`).
- `dotnet ef` uses the design-time factories in `ReceptyOks.Api/DbUtility/DesignTimeDbContextFactories.cs`;
  set `RECEPTYOKS_DESIGN_CONNECTION` only for `dotnet ef database update` (scaffolding needs no live DB).

## Adding a migration

```powershell
cd ReceptyOks.Api
dotnet ef migrations add <Name> --context RecipeDbContext     --output-dir Migrations/Recipe
dotnet ef migrations add <Name> --context HomeSeekerDbContext --output-dir Migrations/HomeSeeker
```

Requires `dotnet tool update -g dotnet-ef` matching the `Microsoft.EntityFrameworkCore.*` package major version (11.x).
Review the generated `Up()`, then start the AppHost – the API applies it to the local container.

`ReceptyOks_UnitTests/Api/MigrationTests.cs` fails when a model changes without a migration (snapshot drift), so CI catches
forgotten migrations.

Keep migrations additive/backward-compatible (expand → contract): `rollback.yml` rolls back the image, not the schema.

## Refreshing the local database from production

```powershell
az login
az sql server firewall-rule create -g rg-receptyoks-prod -s receptyoks-sql-rguak5 -n dev-<name> --start-ip-address <ip> --end-ip-address <ip>
.\scripts\Import-ProductionDatabase.ps1     # sqlpackage export → drop/recreate local ReceptyOks → import
az sql server firewall-rule delete -g rg-receptyoks-prod -s receptyoks-sql-rguak5 -n dev-<name>
```

The `.bacpac` is kept in `artifacts/` (git-ignored) as a rollback point. If production has not been baselined yet,
the imported copy has no history tables and the API baselines it on first start.

## Production rollout (first deployment with migrations)

1. Keep a fresh `.bacpac` export (as above).
2. Deploy the image. On startup the API logs `baselining by recording <id>_InitialCreate as applied` for both contexts,
   then `database is up to date`. Subsequent starts are no-ops.
3. Verify `/health` (ready) and the two history tables contain one row each.

Rollback: redeploying the previous image is safe – its `EnsureCreated()` is a no-op on an existing database and ignores
the extra history tables.

## Notes

- Baseline schema was verified against a production copy: the migration-generated schema matched the live schema
  (the only difference, a `DEFAULT 0` on `HouseListings.CoordinatesApproximate`, is now part of the model).
- Never call `EnsureCreated()` in app code; it does not write history rows and would make `Migrate()` fail later.
