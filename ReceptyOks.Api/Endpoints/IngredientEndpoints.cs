using ReceptyOks.Shared;

namespace ReceptyOks.Api.Endpoints;

public static class IngredientEndpoints
{
    public static void MapIngredientEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(ApiRoutes.Ingredients.Base)
            .WithTags("Ingredients")
            .RequireRateLimiting("fixed");

        // GET - all ingredients
        group.MapGet("/", async (RecipeDbContext db, CancellationToken ct) =>
        {
            var ingredients = await db.Ingredients
                .Where(i => !i.IsDeleted)
                .OrderBy(i => i.Name)
                .ToListAsync(ct).ConfigureAwait(false);
            return Results.Ok(ingredients);
        })
        .WithName("GetAllIngredients");

        // GET - single ingredient
        group.MapGet("/{id:guid}", async (Guid id, RecipeDbContext db, CancellationToken ct) =>
        {
            var ingredient = await db.Ingredients.FindAsync([id], ct).ConfigureAwait(false);
            return ingredient is null ? Results.NotFound() : Results.Ok(ingredient);
        })
        .WithName("GetIngredientById");

        // POST - create new ingredient
        group.MapPost("/", async (Ingredient ingredient, RecipeDbContext db, CancellationToken ct) =>
        {
            ingredient.Id = ingredient.Id == Guid.Empty ? Guid.NewGuid() : ingredient.Id;
            ingredient.CreatedAt = DateTime.UtcNow;
            ingredient.UpdatedAt = DateTime.UtcNow;

            db.Ingredients.Add(ingredient);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            return Results.Created(ApiRoutes.Ingredients.ById(ingredient.Id), ingredient);
        })
        .WithName("CreateIngredient");

        // PUT - update ingredient
        group.MapPut("/{id:guid}", async (Guid id, Ingredient updatedIngredient, RecipeDbContext db, CancellationToken ct) =>
        {
            var ingredient = await db.Ingredients.FindAsync([id], ct).ConfigureAwait(false);
            if (ingredient is null)
                return Results.NotFound();

            ingredient.Name = updatedIngredient.Name;
            ingredient.Unit = updatedIngredient.Unit;
            ingredient.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return Results.Ok(ingredient);
        })
        .WithName("UpdateIngredient");

        // DELETE - soft delete
        group.MapDelete("/{id:guid}", async (Guid id, RecipeDbContext db, CancellationToken ct) =>
        {
            var ingredient = await db.Ingredients.FindAsync([id], ct).ConfigureAwait(false);
            if (ingredient is null)
                return Results.NotFound();

            ingredient.IsDeleted = true;
            ingredient.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            return Results.NoContent();
        })
        .WithName("DeleteIngredient");

        // Search
        group.MapGet("/search", async (string query, RecipeDbContext db, CancellationToken ct) =>
        {
            var ingredients = await db.Ingredients
                .AsNoTracking()
                .Where(i => !i.IsDeleted && i.Name.Contains(query))
                .OrderBy(i => i.Name)
                .Take(20)
                .ToListAsync(ct).ConfigureAwait(false);
            return Results.Ok(ingredients);
        })
        .WithName("SearchIngredients");
    }
}

