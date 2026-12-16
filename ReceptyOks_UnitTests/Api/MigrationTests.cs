using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using ReceptyOks.Api.DbUtility;
using ReceptyOks.Api.Extensions;
using ReceptyOks.Api.Middleware;

namespace ReceptyOks_UnitTests.Api;

[TestFixture]
public class MigrationTests
{
    private const string DummyConnection = "Server=(local);Initial Catalog=Dummy;Integrated Security=True";

    /// <summary>
    /// Fails whenever an entity/model change is made without `dotnet ef migrations add`,
    /// i.e. the model snapshot no longer matches the current model.
    /// </summary>
    [Test]
    public void RecipeDbContext_ModelMatchesLastMigrationSnapshot_HasNoPendingChanges()
    {
        var options = new DbContextOptionsBuilder<RecipeDbContext>()
            .UseSqlServer(DummyConnection, o => o.MigrationsHistoryTable(DatabaseExtensions.RecipeMigrationsHistoryTable))
            .Options;
        using var db = new RecipeDbContext(options);

        Assert.That(HasPendingModelChanges(db), Is.False,
            "RecipeDbContext model differs from its snapshot - add a migration (Migrations/Recipe).");
    }

    [Test]
    public void HomeSeekerDbContext_ModelMatchesLastMigrationSnapshot_HasNoPendingChanges()
    {
        var options = new DbContextOptionsBuilder<HomeSeekerDbContext>()
            .UseSqlServer(DummyConnection, o => o.MigrationsHistoryTable(DatabaseExtensions.HomeSeekerMigrationsHistoryTable))
            .Options;
        using var db = new HomeSeekerDbContext(options);

        Assert.That(HasPendingModelChanges(db), Is.False,
            "HomeSeekerDbContext model differs from its snapshot - add a migration (Migrations/HomeSeeker).");
    }

    [Test]
    public void ShouldBaseline_NoHistoryButSchemaExists_ReturnsTrue()
    {
        Assert.That(MigrationExtensions.ShouldBaseline(historyExists: false, sentinelExists: true), Is.True);
    }

    [Test]
    public void ShouldBaseline_HistoryExists_ReturnsFalse()
    {
        Assert.That(MigrationExtensions.ShouldBaseline(historyExists: true, sentinelExists: true), Is.False);
    }

    [Test]
    public void ShouldBaseline_FreshDatabase_ReturnsFalse()
    {
        Assert.That(MigrationExtensions.ShouldBaseline(historyExists: false, sentinelExists: false), Is.False);
    }

    [Test]
    public async Task MigrateDatabaseAsync_NonSqlServerProvider_SkipsWithoutTouchingDatabase()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddDbContext<RecipeDbContext>(o => o.UseSqlite("DataSource=:memory:"));
        await using var app = builder.Build();

        await app.MigrateDatabaseAsync<RecipeDbContext>(MigrationExtensions.RecipeSentinelTable);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RecipeDbContext>();
        // Migrations were not applied: the SQL Server-specific migration would have failed or created the history table.
        Assert.That(await db.Database.GetAppliedMigrationsAsync(), Is.Empty);
    }

    private static bool HasPendingModelChanges(DbContext db)
    {
        var migrationsAssembly = db.GetService<IMigrationsAssembly>();
        var snapshotModel = migrationsAssembly.ModelSnapshot?.Model
            ?? throw new InvalidOperationException("No model snapshot found.");

        if (snapshotModel is IMutableModel mutable)
        {
            snapshotModel = mutable.FinalizeModel();
        }

        snapshotModel = db.GetService<IModelRuntimeInitializer>().Initialize(snapshotModel);

        var differ = db.GetService<IMigrationsModelDiffer>();
        return differ.HasDifferences(
            snapshotModel.GetRelationalModel(),
            db.GetService<IDesignTimeModel>().Model.GetRelationalModel());
    }
}
