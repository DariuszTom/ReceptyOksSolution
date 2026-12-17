using Polly;
using Polly.Retry;
using ReceptyOks.Configuration;
using ReceptyOks.Shared;
using System.Text.Json.Serialization;

namespace ReceptyOks.Services;

public class UpdateCheckerService
{
    private readonly AppSettings _settings;
    private readonly HttpClient _httpClient;
    private readonly ILogger<UpdateCheckerService> _logger;

    public UpdateCheckerService(HttpClient httpClient, AppSettings settings, ILogger<UpdateCheckerService> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(settings);
        _httpClient = httpClient;
        _settings = settings;
        _logger = logger;
    }

    /// <summary>Backoff between retries; overridable in tests to avoid real delays.</summary>
    internal Func<int, TimeSpan> RetryDelayProvider { get; init; } = retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));

    public async Task<GitHubRelease?> GetLatestReleaseAsync()
    {
        AsyncRetryPolicy<HttpResponseMessage> retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .WaitAndRetryAsync(GlobalConstants.MaxRetryAttempts, RetryDelayProvider,
                onRetry: (outcome, _, _, _) => outcome.Result?.Dispose());

        try
        {
            using var response = await retryPolicy.ExecuteAsync(() =>
                _httpClient.GetAsync(_settings.Http.Github.ReleaseEndpoint)).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;

            return await response.Content.ReadFromJsonAsync<GitHubRelease>().ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> IsUpdateAvailableAsync(string apptVersion) =>
        await GetAvailableUpdateAsync(apptVersion).ConfigureAwait(false) is not null;

    /// <summary>Returns the latest release when it is newer than <paramref name="appVersion"/>; otherwise <c>null</c>.</summary>
    public async Task<GitHubRelease?> GetAvailableUpdateAsync(string appVersion)
    {
        var latest = await GetLatestReleaseAsync().ConfigureAwait(false);
        if (latest == null) return null;

        string serverVersion = VersionInfo.ConvertVersionToNumeric(latest.TagName ?? string.Empty);
        string currentVersion = VersionInfo.ConvertVersionToNumeric(appVersion);
        _logger.LogInformation("Checking for updates. Current version: {CurrentVersion}, Latest version: {LatestVersion}", currentVersion, serverVersion);
        if (Version.TryParse(currentVersion, out var current) && Version.TryParse(serverVersion, out var latestVer))
        {
            return latestVer > current ? latest : null;
        }
        return null;
    }

    /// <summary>
    /// Returns the first APK asset whose download URL is an HTTPS link on github.com, so a tampered
    /// or unexpected release payload can't make the app open an arbitrary download.
    /// </summary>
    public static GitHubAsset? GetTrustedApkAsset(GitHubRelease? release) =>
        release?.Assets?.FirstOrDefault(a =>
            a.Name != null
            && a.Name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)
            && IsTrustedDownloadUrl(a.DownloadUrl));

    internal static bool IsTrustedDownloadUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase);

    public async Task UpdateApp()
    {
        string currentVersion = AppInfo.VersionString; // MAUI: aktualna wersja aplikacji

        var latest = await GetAvailableUpdateAsync(currentVersion);
        var apkAsset = GetTrustedApkAsset(latest);
        if (apkAsset?.DownloadUrl is null)
            return;

        // Wyświetl użytkownikowi informację i link do pobrania APK
        var accepted = await Shell.Current.DisplayAlertAsync(
            "Nowa wersja dostępna",
            $"Dostępna jest nowa wersja aplikacji ({latest?.TagName}).{Environment.NewLine} Czy chcesz pobrać aktualizację?",
            "Pobierz", "Anuluj");

        if (accepted)
        {
            await Launcher.Default.OpenAsync(apkAsset.DownloadUrl);
        }
    }
}

public class GitHubRelease
{
    [JsonPropertyName("tag_name")]
    public string? TagName { get; set; }

    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }

    [JsonPropertyName("assets")]
    public List<GitHubAsset>? Assets { get; set; }
}

public class GitHubAsset
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("browser_download_url")]
    public string? DownloadUrl { get; set; }
}
