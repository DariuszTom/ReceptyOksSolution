namespace ReceptyOks.ViewModels;

public partial class RecipeFilterOption : ObservableObject
{
    public required string Label { get; init; }

    public Guid? CategoryId { get; init; }

    [ObservableProperty]
    private bool isSelected;
}
