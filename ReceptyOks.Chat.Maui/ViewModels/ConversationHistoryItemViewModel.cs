namespace ReceptyOks.Chat.Maui.ViewModels;

/// <summary>
/// Represents a conversation history item for display in the history list.
/// </summary>
public sealed class ConversationHistoryItemViewModel(string id, string title, DateTimeOffset updatedAt)
{
    public string Id { get; } = id;
    public string Title { get; } = title;
    public DateTimeOffset UpdatedAt { get; } = updatedAt;
    public string FormattedDate => UpdatedAt.LocalDateTime.ToString("dd MMM yyyy, HH:mm");
}
