using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReceptyOks.Api.Migrations.Recipe;

/// <inheritdoc />
public partial class _20261216205128_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IconName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Categories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Ingredients",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Unit = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Ingredients", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Recipes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Instructions = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PreparationTimeMinutes = table.Column<int>(type: "int", nullable: false),
                CookingTimeMinutes = table.Column<int>(type: "int", nullable: false),
                Servings = table.Column<int>(type: "int", nullable: false),
                Image = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                ImageContentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                LastSyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Recipes", x => x.Id);
                table.ForeignKey(
                    name: "FK_Recipes_Categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "MealPlans",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                StartHour = table.Column<int>(type: "int", nullable: false),
                DurationMinutes = table.Column<int>(type: "int", nullable: false),
                RecipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MealPlans", x => x.Id);
                table.ForeignKey(
                    name: "FK_MealPlans_Recipes_RecipeId",
                    column: x => x.RecipeId,
                    principalTable: "Recipes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RecipeIngredients",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RecipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IngredientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Quantity = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Unit = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Order = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RecipeIngredients", x => x.Id);
                table.ForeignKey(
                    name: "FK_RecipeIngredients_Ingredients_IngredientId",
                    column: x => x.IngredientId,
                    principalTable: "Ingredients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_RecipeIngredients_Recipes_RecipeId",
                    column: x => x.RecipeId,
                    principalTable: "Recipes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ShoppingListItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Quantity = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                IsBought = table.Column<bool>(type: "bit", nullable: false),
                BoughtBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                BoughtAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                IngredientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RecipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ShoppingListItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_ShoppingListItems_Ingredients_IngredientId",
                    column: x => x.IngredientId,
                    principalTable: "Ingredients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_ShoppingListItems_Recipes_RecipeId",
                    column: x => x.RecipeId,
                    principalTable: "Recipes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Categories_UpdatedAt",
            table: "Categories",
            column: "UpdatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Ingredients_UpdatedAt",
            table: "Ingredients",
            column: "UpdatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_MealPlans_Date",
            table: "MealPlans",
            column: "Date");

        migrationBuilder.CreateIndex(
            name: "IX_MealPlans_IsDeleted",
            table: "MealPlans",
            column: "IsDeleted");

        migrationBuilder.CreateIndex(
            name: "IX_MealPlans_RecipeId",
            table: "MealPlans",
            column: "RecipeId");

        migrationBuilder.CreateIndex(
            name: "IX_MealPlans_UpdatedAt",
            table: "MealPlans",
            column: "UpdatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_RecipeIngredients_IngredientId",
            table: "RecipeIngredients",
            column: "IngredientId");

        migrationBuilder.CreateIndex(
            name: "IX_RecipeIngredients_RecipeId_IngredientId",
            table: "RecipeIngredients",
            columns: new[] { "RecipeId", "IngredientId" });

        migrationBuilder.CreateIndex(
            name: "IX_Recipes_CategoryId",
            table: "Recipes",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Recipes_IsDeleted",
            table: "Recipes",
            column: "IsDeleted");

        migrationBuilder.CreateIndex(
            name: "IX_Recipes_UpdatedAt",
            table: "Recipes",
            column: "UpdatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_ShoppingListItems_IngredientId",
            table: "ShoppingListItems",
            column: "IngredientId");

        migrationBuilder.CreateIndex(
            name: "IX_ShoppingListItems_IsBought",
            table: "ShoppingListItems",
            column: "IsBought");

        migrationBuilder.CreateIndex(
            name: "IX_ShoppingListItems_IsDeleted",
            table: "ShoppingListItems",
            column: "IsDeleted");

        migrationBuilder.CreateIndex(
            name: "IX_ShoppingListItems_RecipeId",
            table: "ShoppingListItems",
            column: "RecipeId");

        migrationBuilder.CreateIndex(
            name: "IX_ShoppingListItems_UpdatedAt",
            table: "ShoppingListItems",
            column: "UpdatedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MealPlans");

        migrationBuilder.DropTable(
            name: "RecipeIngredients");

        migrationBuilder.DropTable(
            name: "ShoppingListItems");

        migrationBuilder.DropTable(
            name: "Ingredients");

        migrationBuilder.DropTable(
            name: "Recipes");

        migrationBuilder.DropTable(
            name: "Categories");
    }
}
