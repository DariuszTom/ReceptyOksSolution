using ReceptyOks.Shared;

namespace ReceptyOks.Api.Endpoints;

public static class RecipeEndpoints
{
    public static void MapRecipeEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(ApiRoutes.Recipes.Base)
            .WithTags("Recipes")
            .RequireRateLimiting("fixed");

        // GET - all recipes without deleted ones (with pagination)
        group.MapGet("/", async (int pageNumber = 1, int pageSize = 20, RecipeDbContext db = default!, CancellationToken ct = default) =>
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var totalCount = await db.Recipes
                .Where(r => !r.IsDeleted)
                .CountAsync(ct).ConfigureAwait(false);

            var recipes = await db.Recipes
                .AsNoTracking()
                .Include(r => r.Category)
                .Include(r => r.Ingredients)
                    .ThenInclude(ri => ri.Ingredient)
                .Where(r => !r.IsDeleted)
                .OrderByDescending(r => r.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct).ConfigureAwait(false);

            return Results.Ok(new
            {
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                Data = recipes
            });
        })
        .WithName("GetAllRecipes");

        // GET - single recipe
        group.MapGet("/{id:guid}", async (Guid id, RecipeDbContext db, CancellationToken ct) =>
        {
            var recipe = await db.Recipes
                .AsNoTracking()
                .Include(r => r.Category)
                .Include(r => r.Ingredients)
                    .ThenInclude(ri => ri.Ingredient)
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, ct).ConfigureAwait(false);

            return recipe is null ? Results.NotFound() : Results.Ok(recipe);
        })
        .WithName("GetRecipeById");

        // GET - recipe image
        group.MapGet("/{id:guid}/image", async (Guid id, RecipeDbContext db, CancellationToken ct) =>
        {
            var recipe = await db.Recipes
                .Where(r => r.Id == id && !r.IsDeleted)
                .Select(r => new { r.Image, r.ImageContentType })
                .FirstOrDefaultAsync(ct).ConfigureAwait(false);

            if (recipe?.Image is null)
                return Results.NotFound();

            return Results.File(recipe.Image, recipe.ImageContentType ?? System.Net.Mime.MediaTypeNames.Image.Jpeg);
        })
        .WithName("GetRecipeImage");

        // POST - create new recipe
        group.MapPost("/", async (Recipe recipe, RecipeDbContext db, CancellationToken ct) =>
        {
            recipe.Id = recipe.Id == Guid.Empty ? Guid.NewGuid() : recipe.Id;
            recipe.CreatedAt = DateTime.UtcNow;
            recipe.UpdatedAt = DateTime.UtcNow;

            db.Recipes.Add(recipe);
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            return Results.Created(ApiRoutes.Recipes.ById(recipe.Id), recipe);
        })
        .WithName("CreateRecipe");

        // PUT - update recipe
        group.MapPut("/{id:guid}", async (Guid id, Recipe updatedRecipe, RecipeDbContext db, CancellationToken ct) =>
        {
            var recipe = await db.Recipes
                .Include(r => r.Ingredients)
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted, ct).ConfigureAwait(false);

            if (recipe is null)
                return Results.NotFound();

            recipe.Title = updatedRecipe.Title;
            recipe.Description = updatedRecipe.Description;
            recipe.Instructions = updatedRecipe.Instructions;
            recipe.PreparationTimeMinutes = updatedRecipe.PreparationTimeMinutes;
            recipe.CookingTimeMinutes = updatedRecipe.CookingTimeMinutes;
            recipe.Servings = updatedRecipe.Servings;
            recipe.Image = updatedRecipe.Image;
            recipe.ImageContentType = updatedRecipe.ImageContentType;
            recipe.CategoryId = updatedRecipe.CategoryId;
            recipe.UpdatedAt = DateTime.UtcNow;

            db.RecipeIngredients.RemoveRange(recipe.Ingredients);
            foreach (var ingredient in updatedRecipe.Ingredients)
            {
                ingredient.RecipeId = recipe.Id;
                db.RecipeIngredients.Add(ingredient);
            }

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            return Results.Ok(recipe);
        })
        .WithName("UpdateRecipe");

        // DELETE - soft delete
        group.MapDelete("/{id:guid}", async (Guid id, RecipeDbContext db, CancellationToken ct) =>
        {
            var recipe = await db.Recipes.FindAsync([id], ct).ConfigureAwait(false);
            if (recipe is null || recipe.IsDeleted)
                return Results.NotFound();

            recipe.IsDeleted = true;
            recipe.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct).ConfigureAwait(false);

            return Results.NoContent();
        })
        .WithName("DeleteRecipe");

        // Search
        group.MapGet("/search", async (string query, RecipeDbContext db, CancellationToken ct) =>
        {
            var recipes = await db.Recipes
                .AsNoTracking()
                .Include(r => r.Category)
                .Where(r => !r.IsDeleted &&
                    (r.Title.Contains(query) || r.Description.Contains(query)))
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct).ConfigureAwait(false);
            return Results.Ok(recipes);
        })
        .WithName("SearchRecipes");
    }
}

