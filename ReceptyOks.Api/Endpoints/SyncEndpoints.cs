using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using ReceptyOks.Shared;

namespace ReceptyOks.Api.Endpoints;

public static class SyncEndpoints
{
    private const int MaxLoggedErrorsLength = 4096;

    public static void MapSyncEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(ApiRoutes.Sync.Base)
            .WithTags("Synchronization")
            .RequireRateLimiting("fixed");

        // POST - two-way synchronization
        group.MapPost("/", async (
            SyncRequest request,
            IValidator<SyncRequest> validator,
            ISyncService syncService,
            ILogger<ISyncService> logger,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct).ConfigureAwait(false);
            if (!validationResult.IsValid)
            {
                logger.LogWarning("Sync request validation failed: {Errors}",
                    string.Join("; ", validationResult.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}")).SanitizeForLog(MaxLoggedErrorsLength));
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var response = await syncService.SyncAsync(request, request.LastSyncedAt).ConfigureAwait(false);
            return Results.Ok(response);
        })
            .WithName("Sync")
            .WithMetadata(new RequestSizeLimitAttribute(200_000_000));

        // GET - retrieve all data (initial synchronization)
        group.MapGet("/full", async (ISyncService syncService) =>
        {
            var response = await syncService.GetFullSyncAsync().ConfigureAwait(false);
            return Results.Ok(response);
        })
            .WithName("FullSync");

        // POST - upload all client data (overwrites server)
        group.MapPost("/upload-all", async (
            SyncRequest request,
            IValidator<SyncRequest> validator,
            ISyncService syncService,
            ILogger<ISyncService> logger,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct).ConfigureAwait(false);
            if (!validationResult.IsValid)
            {
                logger.LogWarning("Upload-all request validation failed: {Errors}",
                    string.Join("; ", validationResult.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}")).SanitizeForLog(MaxLoggedErrorsLength));
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var response = await syncService.UploadAllAsync(request).ConfigureAwait(false);
            return Results.Ok(response);
        })
            .WithName("UploadAll")
            .WithMetadata(new RequestSizeLimitAttribute(200_000_000));
    }
}
