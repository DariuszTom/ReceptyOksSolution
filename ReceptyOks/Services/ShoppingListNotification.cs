using Microsoft.Extensions.Hosting;
using ReceptyOks.Configuration;

namespace ReceptyOks.Services;

/// <summary>
/// Background service that periodically checks for new shopping list items
/// and sends OS-level notifications when new ones are found.
/// </summary>
public sealed class ShoppingListNotification(
    IShoppingListService service,
    AppNotification notification,
    ILogger<ShoppingListNotification> logger,
    AppSettings appSettings,
    IPreferences preferences,
    TimeProvider? timeProvider = null) : BackgroundService
{
    private readonly NotificationSettings _settings = appSettings.Notifications;
    private readonly IPreferences _preferences = preferences;
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(_settings.StartupDelay, _time, stoppingToken).ConfigureAwait(false);

        await CheckForNewItemsAsync(stoppingToken).ConfigureAwait(false);

        using PeriodicTimer timer = new(TimeSpan.FromMinutes(_settings.ShoppingListCheckIntervalMinutes), _time);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await CheckForNewItemsAsync(stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Shopping list notification service is stopping");
        }
    }

    private DateTime? GetLastTimeCheck() =>
        _preferences.ContainsKey(_settings.PreferenceKey)
            ? new DateTime(_preferences.Get(_settings.PreferenceKey, 0L), DateTimeKind.Utc)
            : null;

    private void SetLastTimeCheck(DateTime value)
    {
        _preferences.Set(_settings.PreferenceKey, value.Ticks);
    }

    private async Task CheckForNewItemsAsync(CancellationToken cancellationToken)
    {
        var checkTime = _time.GetUtcNow().UtcDateTime;

        try
        {
            var result = await service.GetAllAsync(includeBought: false, cancellationToken).ConfigureAwait(false);

            if (!result.IsSuccess || result.Data is null)
            {
                logger.LogWarning(
                    "Shopping list fetch failed: {Error}", result.ErrorMessage);
                return;
            }

            var previousCheck = GetLastTimeCheck();
            if (previousCheck is null)
            {
                // First run: establish a baseline instead of notifying about the whole existing list.
                SetLastTimeCheck(checkTime);
                return;
            }

            var newItems = result.Data
                .Where(item => item.CreatedAt > previousCheck)
                .ToList();

            if (newItems.Count > 0)
            {
                var message = newItems.Count == 1
                    ? $"Nowy element na liście zakupów: {newItems[0].Name}"
                    : $"Nowe elementy na liście zakupów: {newItems.Count}";

                notification.SendNotification("Lista zakupów", message);
            }

            SetLastTimeCheck(checkTime);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error checking for new shopping list items");
        }
    }
}
