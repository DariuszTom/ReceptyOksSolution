using HomeSeeker.Abstractions;
using HomeSeeker.Configuration;
using HomeSeeker.Evaluation;
using HomeSeeker.Scrapers;
using HomeSeeker.Services;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using System.Net;
using System.Threading.RateLimiting;
using ReceptyOks.Api.DbUtility;
using ReceptyOks.Api.Middleware;
using ReceptyOks.Api.Repositories;
using ReceptyOks.Api.Services;
using ReceptyOks.Shared;
using ReceptyOks.Shared.Misc;

namespace ReceptyOks.Api.Extensions;

/// <summary>
/// Extension methods for configuring HomeSeeker services.
/// </summary>
public static class HomeSeekerExtensions
{
    /// <summary>
    /// Configures HomeSeeker database using the same connection as RecipeDbContext.
    /// </summary>
    public static IServiceCollection AddHomeSeekerDatabase(
        this IServiceCollection services,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        var connectionString = DatabaseExtensions.GetRequiredConnectionString(environment, configuration);

        services.AddDbContextPool<HomeSeekerDbContext>(options =>
            options.UseRecipeSqlServer(connectionString, DatabaseExtensions.HomeSeekerMigrationsHistoryTable));

        return services;
    }

    /// <summary>
    /// Registers all HomeSeeker services.
    /// </summary>
    public static IServiceCollection AddHomeSeekerServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configuration with startup validation (CODE_REVIEW.md H9).
        // ValidateOnStart ensures the host refuses to start with invalid HomeSeeker
        // options rather than failing later from a background service (e.g.
        // PeriodicTimer throwing on a non-positive ScanInterval).
        services
            .AddOptions<HomeSeekerOptions>()
            .Bind(configuration.GetSection(HomeSeekerOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => o.ScanInterval > TimeSpan.Zero,
                "HomeSeeker:ScanInterval must be positive.")
            .ValidateOnStart();

        // Register named HttpClient for scrapers. User-Agent is set per request by ListingScraperBase
        // (rotated every scan via UserAgentBuilder).
        services.AddHttpClient(ListingScraperBase.HttpClientName, client =>
        {
            client.DefaultRequestHeaders.Add("Accept-Language", "pl-PL,pl;q=0.9,en;q=0.8");
            client.DefaultRequestHeaders.Add("Accept",
                "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8");
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        
        const string apiUserAgent = UserAgentBuilder.App;
        // RemoveAllResilienceHandlers drops the standard handler added by ServiceDefaults (it retries 429).
#pragma warning disable EXTEXP0001
        services.AddHttpClient(NominatimCityCenterProvider.HttpClientName, client =>
            {
                client.DefaultRequestHeaders.Add("User-Agent", apiUserAgent);
                client.DefaultRequestHeaders.Add("Accept", System.Net.Mime.MediaTypeNames.Application.Json);
                client.DefaultRequestHeaders.Add("Accept-Language", "pl");
                client.Timeout = ApiClientTimeout;
            })
            .RemoveAllResilienceHandlers()
            .AddResilienceHandler("nominatim", (builder, _) =>
                AddPoliteApiPipeline(builder, NominatimRequestInterval));
        services.AddHttpClient(DeweloperuchValuationProvider.HttpClientName, client =>
            {
                client.DefaultRequestHeaders.Add("User-Agent", apiUserAgent);
                client.DefaultRequestHeaders.Add("Accept", System.Net.Mime.MediaTypeNames.Application.Json);
                client.Timeout = ApiClientTimeout;
            })
            .RemoveAllResilienceHandlers()
            .AddResilienceHandler("deweloperuch", (builder, context) =>
                AddPoliteApiPipeline(builder, context.ServiceProvider
                    .GetRequiredService<IOptions<HomeSeekerOptions>>().Value.RcnValuationRequestInterval));
        services.AddHttpClient(AnthropicAiAgentFactory.HttpClientName, client =>
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
        services.AddSingleton<ICityCenterProvider, NominatimCityCenterProvider>();
        services.AddSingleton<IPropertyValuationProvider, DeweloperuchValuationProvider>();

        // Scrapers. A new portal: derive from ListingScraperBase, add its name to PortalNames and
        // register it here; scans, backfill, the /portals filter list and the app pick it up.
        // HomeSeeker:DisabledPortals turns a portal off without a deployment of new code.
        services.AddSingleton<IListingScraper, OtodomScraper>();
        services.AddSingleton<IListingScraper, OlxScraper>();
        services.AddSingleton<IListingScraper, NieruchomosciOnlineScraper>();
        services.AddSingleton<IListingScraper, RynekPierwotnyScraper>();

        // Repository
        services.AddScoped<IListingRepository, ListingRepository>();

        // AI Factory
        services.AddSingleton<IAiAgentFactory, AnthropicAiAgentFactory>();

        // Evaluator
        services.AddScoped<IListingEvaluator, AgentListingEvaluator>();

        // Report sender
        services.AddSingleton<IScanReportSender, EmailScanReportSender>();

        // Market scan service
        services.AddScoped<IMarketScanService, MarketScanService>();
        services.AddScoped<CoordinateBackfill>();

        // Background service
        services.AddHostedService<HomeSeekerScanService>();
        services.AddHostedService<HomeSeekerCleaner>();
        services.AddHostedService<HomeSeekerCoordinateBackfillService>();

        return services;
    }

    // Nominatim usage policy: at most 1 request per second; the margin covers the limiter's segment granularity.
    private static readonly TimeSpan NominatimRequestInterval = TimeSpan.FromSeconds(1.2);

    // HttpClient.Timeout also covers waiting in the rate limiter queue; per-attempt timeout lives in the pipeline.
    private static readonly TimeSpan ApiClientTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Pipeline for free third-party APIs, replacing the standard handler from ServiceDefaults:
    /// every attempt (retries included) goes through a rate limiter, and refusals
    /// (401/403/429) are never retried so a blocked service is not hammered.
    /// </summary>
    public static void AddPoliteApiPipeline(ResiliencePipelineBuilder<HttpResponseMessage> builder, TimeSpan minInterval)
    {
        builder.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 1,
            Delay = minInterval,
            ShouldHandle = args => ValueTask.FromResult(
                HttpClientResiliencePredicates.IsTransient(args.Outcome) &&
                args.Outcome.Result?.StatusCode is not (HttpStatusCode.TooManyRequests
                    or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden))
        });

        // One permit per window; with 10 segments consecutive requests are at least 0.9 × window apart.
        builder.AddRateLimiter(new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 1,
            Window = minInterval,
            SegmentsPerWindow = 10,
            QueueLimit = 100,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        }));

        builder.AddTimeout(TimeSpan.FromSeconds(10));
    }
}
