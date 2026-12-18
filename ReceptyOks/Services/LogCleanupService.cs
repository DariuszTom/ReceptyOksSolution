using Microsoft.Extensions.Hosting;
using ReceptyOks.Shared.Configuration;

namespace ReceptyOks.Services;

/// <summary>
/// Background service that periodically deletes log entries older than the configured max age.
/// Runs once after a startup delay and then on a recurring interval.
/// </summary>
public sealed class LogCleanupService(
    ILocalDatabase database,
    CleanupOptions options,
    ILogger<LogCleanupService> logger,
    TimeProvider? timeProvider = null) : BackgroundService
{
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Created before the startup delay so the interval schedule is fixed when the service starts.
        using PeriodicTimer timer = new(options.Interval, _time);

        // Let the app finish loading before running non-critical cleanup.
        await Task.Delay(options.StartupDelay, _time, stoppingToken).ConfigureAwait(false);

        await CleanupAsync().ConfigureAwait(false);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await CleanupAsync().ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Log cleanup service is stopping");
        }
    }

    private async Task CleanupAsync()
    {
        try
        {
            await database.ClearOldLogsAsync(options.MaxAge.Days).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Log cleanup failed");
        }
    }
}
