namespace ReceptyOks.Chat.Maui.Abstractions;

/// <summary>
/// UI prompts needed by the chat view model, abstracted so the view model stays testable.
/// </summary>
public interface IChatDialogService
{
    /// <summary>
    /// Shows an action sheet and returns the chosen button text, or <c>null</c> when dismissed/cancelled.
    /// </summary>
    Task<string?> DisplayActionSheetAsync(string title, string cancel, params string[] buttons);

    /// <summary>Opens a URI in the system browser.</summary>
    Task OpenUriAsync(Uri uri);
}
