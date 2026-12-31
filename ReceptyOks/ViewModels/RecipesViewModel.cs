using ReceptyOks.Helpers;
using ReceptyOks.Interfaces;

namespace ReceptyOks.ViewModels;

public partial class RecipesViewModel : ObservableObject
{
    private readonly ILocalDatabase _database;
    private readonly ISyncService _syncService;
    private readonly ILogger<RecipesViewModel> _logger;
    // Incremented per load; a finished load only publishes if it is still the newest one.
    private int _loadVersion;

    [ObservableProperty]
    private ObservableRangeCollection<RecipeLocal> recipes = [];

    [ObservableProperty]
    private bool isRefreshing;

    [ObservableProperty]
    private bool isSyncing;

    [ObservableProperty]
    private string searchQuery = string.Empty;

    [ObservableProperty]
    private Guid? selectedCategoryId;

    [ObservableProperty]
    private bool isCategoryFilterExpanded;

    public ObservableRangeCollection<RecipeFilterOption> CategoryFilters { get; } = [];

    public RecipesViewModel(ILocalDatabase database, ISyncService syncService, ILogger<RecipesViewModel> logger)
    {
        _database = database;
        _syncService = syncService;
        _logger = logger;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadRecipesAsync()
    {
        var version = Interlocked.Increment(ref _loadVersion);
        var query = SearchQuery;
        var categoryId = SelectedCategoryId;

        try
        {
            IsRefreshing = true;

            var categories = await _database.GetCategoriesAsync();

            var recipeList = string.IsNullOrWhiteSpace(query)
                ? await _database.GetRecipesAsync()
                : await _database.SearchRecipesAsync(query);

            // A newer load has started meanwhile; drop this stale result.
            if (version != Volatile.Read(ref _loadVersion)) return;

            UpdateCategoryFilters(categories);

            // Update in place: replacing ItemsSource while the WinUI CollectionView
            // is realizing items can crash with ExecutionEngineException.
            // ReplaceRange raises a single Reset instead of one notification per item.
            Recipes.ReplaceRange(FilterByCategory(recipeList, categoryId));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading recipes");
            await Shell.Current.DisplayAlertAsync("Error", "Failed to load recipes", "OK");
        }
        finally
        {
            if (version == Volatile.Read(ref _loadVersion))
            {
                IsRefreshing = false;
            }
        }
    }

    [RelayCommand]
    private async Task SyncAsync()
    {
        try
        {
            IsSyncing = true;

            var result = await _syncService.SyncAsync();

            if (result.Success)
            {
                _logger.LogInformation("Synchronization successful: {Message}", result.Message);
                await LoadRecipesAsync();
                await Shell.Current.DisplayAlertAsync("Synchronizacja", result.Message, "OK");
            }
            else
            {
                _logger.LogWarning("Synchronization failed: {Message}", result.Message);
                await Shell.Current.DisplayAlertAsync("Błąd", result.Message, "OK");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during synchronization");
            await Shell.Current.DisplayAlertAsync("Error", "Synchronization failed", "OK");
        }
        finally
        {
            IsSyncing = false;
        }
    }

    [RelayCommand]
    private async Task GoToAddRecipeAsync()
    {
        await Shell.Current.GoToAsync(nameof(Views.RecipeEditPage));
    }

    [RelayCommand]
    private async Task GoToRecipeDetailAsync(RecipeLocal recipe)
    {
        await Shell.Current.GoToAsync($"{nameof(Views.RecipeDetailPage)}?id={recipe.Id}");
    }

    [RelayCommand]
    private void ClearSearch() => SearchQuery = string.Empty;

    [RelayCommand]
    private void ToggleCategoryFilter() => IsCategoryFilterExpanded = !IsCategoryFilterExpanded;

    [RelayCommand]
    private void SelectCategoryFilter(RecipeFilterOption option)
    {
        foreach (var filter in CategoryFilters)
            filter.IsSelected = ReferenceEquals(filter, option);

        SelectedCategoryId = option.CategoryId;
    }

    internal static IEnumerable<RecipeLocal> FilterByCategory(IEnumerable<RecipeLocal> recipes, Guid? categoryId)
        => categoryId is { } id ? recipes.Where(r => r.CategoryId == id) : recipes;

    private void UpdateCategoryFilters(IReadOnlyCollection<CategoryLocal> categories)
    {
        if (SelectedCategoryId is { } selected && categories.All(c => c.Id != selected))
            SelectedCategoryId = null;

        var options = new List<RecipeFilterOption>(categories.Count + 1)
        {
            new() { Label = "Wszystkie", IsSelected = SelectedCategoryId is null }
        };
        options.AddRange(categories.Select(c => new RecipeFilterOption
        {
            Label = c.Name,
            CategoryId = c.Id,
            IsSelected = c.Id == SelectedCategoryId
        }));

        CategoryFilters.ReplaceRange(options);
    }

    partial void OnSearchQueryChanged(string value) => LoadRecipesCommand.Execute(null);

    partial void OnSelectedCategoryIdChanged(Guid? value) => LoadRecipesCommand.Execute(null);
}
