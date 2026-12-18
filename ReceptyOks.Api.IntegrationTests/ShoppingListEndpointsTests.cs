using ReceptyOks.Api.Endpoints;
using ReceptyOks.Shared;
using ReceptyOks.Shared.DTOs;
using ReceptyOks.Shared.Models;
using System.Net;

namespace ReceptyOks.Api.IntegrationTests;

[TestFixture]
public class ShoppingListEndpointsTests
{
    private CustomWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void Setup()
    {
        _factory = new CustomWebApplicationFactory();
        _client = _factory.CreateAuthenticatedClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static List<ShoppingListItem> CreateItems(int count) =>
        Enumerable.Range(1, count).Select(i => new ShoppingListItem { Name = $"Item {i}" }).ToList();

    [Test]
    public async Task AddBulk_AtMaxItems_ReturnsCreated()
    {
        var response = await _client.PostAsJsonAsync(ApiRoutes.ShoppingList.Bulk, CreateItems(ShoppingListEndpoints.MaxBulkItems));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await response.Content.ReadFromJsonAsync<List<ShoppingListItem>>();
        Assert.That(created, Has.Count.EqualTo(ShoppingListEndpoints.MaxBulkItems));
    }

    [Test]
    public async Task AddBulk_OverMaxItems_ReturnsBadRequestAndStoresNothing()
    {
        var response = await _client.PostAsJsonAsync(ApiRoutes.ShoppingList.Bulk, CreateItems(ShoppingListEndpoints.MaxBulkItems + 1));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var items = await _client.GetFromJsonAsync<List<ShoppingListItem>>(ApiRoutes.ShoppingList.Base);
        Assert.That(items, Is.Empty);
    }

    [Test]
    public async Task AddBulk_WithNestedRecipe_DoesNotCreateRecipe()
    {
        var item = new ShoppingListItem
        {
            Name = "Mleko",
            Recipe = new Recipe { Title = "Injected", Description = "Injected" }
        };

        var response = await _client.PostAsJsonAsync(ApiRoutes.ShoppingList.Bulk, new List<ShoppingListItem> { item });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var recipes = await _client.GetFromJsonAsync<PaginatedResponse<Recipe>>(ApiRoutes.Recipes.Base);
        Assert.That(recipes!.TotalCount, Is.Zero);
    }

    [Test]
    public async Task MarkMultipleAsBought_OverMaxIds_ReturnsBadRequest()
    {
        var ids = Enumerable.Range(0, ShoppingListEndpoints.MaxBulkItems + 1).Select(_ => Guid.NewGuid()).ToList();

        var response = await _client.PatchAsJsonAsync(ApiRoutes.ShoppingList.BulkBought, new BulkBoughtRequest(ids, "Tester"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
