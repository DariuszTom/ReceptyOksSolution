using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using ReceptyOks.Api.Extensions;
using ReceptyOks.Api.Middleware;

namespace ReceptyOks.Api.DbUtility;

/// <summary>
/// Design-time factories so <c>dotnet ef</c> does not have to boot <c>Program.cs</c>
/// (which needs Key Vault / Aspire-injected connection strings).
/// Scaffolding only needs the model; the connection string is used only by <c>dotnet ef database update</c>.
/// Override it with the <c>RECEPTYOKS_DESIGN_CONNECTION</c> environment variable.
/// </summary>
internal static class DesignTimeConnection
{
    private const string EnvironmentVariable = "RECEPTYOKS_DESIGN_CONNECTION";

    private const string Default =
        "Server=127.0.0.1,14330;Initial Catalog=ReceptyOks;User ID=sa;Password=<set RECEPTYOKS_DESIGN_CONNECTION>;TrustServerCertificate=True";

    public static string Get() =>
        Environment.GetEnvironmentVariable(EnvironmentVariable) is { Length: > 0 } value ? value : Default;
}

public sealed class RecipeDbContextDesignTimeFactory : IDesignTimeDbContextFactory<RecipeDbContext>
{
    public RecipeDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<RecipeDbContext>();
        builder.UseRecipeSqlServer(DesignTimeConnection.Get(), DatabaseExtensions.RecipeMigrationsHistoryTable);
        return new RecipeDbContext(builder.Options);
    }
}

public sealed class HomeSeekerDbContextDesignTimeFactory : IDesignTimeDbContextFactory<HomeSeekerDbContext>
{
    public HomeSeekerDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<HomeSeekerDbContext>();
        builder.UseRecipeSqlServer(DesignTimeConnection.Get(), DatabaseExtensions.HomeSeekerMigrationsHistoryTable);
        return new HomeSeekerDbContext(builder.Options);
    }
}
