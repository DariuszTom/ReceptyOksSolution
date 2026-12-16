using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ReceptyOks.Api.DbUtility;
using ReceptyOks.Api.Middleware;

namespace ReceptyOks.Api.Extensions;

/// <summary>
/// Applies EF Core migrations at startup. Databases created before migrations were introduced
/// (with <c>EnsureCreated()</c>) have no history table; they are baselined by recording the
/// initial migration as applied instead of executing it.
/// </summary>
public static class MigrationExtensions
{
    /// <summary>Table that exists in every pre-migrations database of <see cref="RecipeDbContext"/>.</summary>
    public const string RecipeSentinelTable = "Recipes";

    /// <summary>Table that exists in every pre-migrations database of <see cref="HomeSeekerDbContext"/>.</summary>
    public const string HomeSeekerSentinelTable = "SearchProfiles";

    public static async Task MigrateDatabasesAsync(this WebApplication app)
    {
        await app.MigrateDatabaseAsync<RecipeDbContext>(RecipeSentinelTable);
        await app.MigrateDatabaseAsync<HomeSeekerDbContext>(HomeSeekerSentinelTable);
    }

    /// <summary>
    /// Migrates <typeparamref name="TContext"/>. Skipped for non-SQL Server providers
    /// (tests use InMemory/SQLite and create the schema themselves).
    /// </summary>
    /// <param name="sentinelTable">
    /// Table whose presence (without a migrations history table) marks a database created by
    /// <c>EnsureCreated()</c>; such a database gets the first migration recorded as applied.
    /// </param>
    public static async Task MigrateDatabaseAsync<TContext>(this WebApplication app, string sentinelTable)
        where TContext : DbContext
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<TContext>>();

        if (!db.Database.IsSqlServer())
        {
            logger.LogDebug("{Context}: non-SQL Server provider, skipping migrations", typeof(TContext).Name);
            return;
        }

        // UseRecipeSqlServer enables retry-on-failure, so user-initiated work must go through the strategy.
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async ct =>
        {
            await BaselineIfNeededAsync(db, logger, sentinelTable, ct);

            var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
            if (pending.Count == 0)
            {
                logger.LogInformation("{Context}: database is up to date, no pending migrations", typeof(TContext).Name);
                return;
            }

            logger.LogInformation("{Context}: applying {Count} pending migration(s): {Migrations}",
                typeof(TContext).Name, pending.Count, string.Join(", ", pending));
            await db.Database.MigrateAsync(ct);
            logger.LogInformation("{Context}: migrations applied", typeof(TContext).Name);
        }, app.Lifetime.ApplicationStopping);
    }

    private static async Task BaselineIfNeededAsync(DbContext db, ILogger logger, string sentinelTable, CancellationToken ct)
    {
        var history = db.GetService<IHistoryRepository>();
        if (await history.ExistsAsync(ct))
        {
            return;
        }

        var sentinelExists = await TableExistsAsync(db, sentinelTable, ct);
        if (!ShouldBaseline(historyExists: false, sentinelExists))
        {
            return;
        }

        var baselineMigrationId = db.Database.GetMigrations().First();
        var productVersion = ProductInfo.GetVersion();

        logger.LogWarning(
            "{Context}: table {Table} exists but there is no migrations history; baselining by recording {Migration} as applied",
            db.GetType().Name, sentinelTable, baselineMigrationId);

        await db.Database.ExecuteSqlRawAsync(history.GetCreateScript(), ct);
        await db.Database.ExecuteSqlRawAsync(
            history.GetInsertScript(new HistoryRow(baselineMigrationId, productVersion)), ct);
    }

    /// <summary>
    /// Baseline only when the database predates migrations: no history table, but the schema is already there.
    /// A database with neither is fresh and gets the full initial migration.
    /// </summary>
    public static bool ShouldBaseline(bool historyExists, bool sentinelExists) => !historyExists && sentinelExists;

    private static async Task<bool> TableExistsAsync(DbContext db, string table, CancellationToken ct)
    {
        var count = await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = {table}")
            .SingleAsync(ct);
        return count > 0;
    }
}
