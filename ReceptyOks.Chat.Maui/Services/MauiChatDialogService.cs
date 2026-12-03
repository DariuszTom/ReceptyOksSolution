using ReceptyOks.Chat.Maui.Abstractions;

namespace ReceptyOks.Chat.Maui.Services;

/// <summary>
/// Default <see cref="IChatDialogService"/> that uses the currently visible page and <see cref="Launcher"/>.
/// </summary>
public sealed class MauiChatDialogService : IChatDialogService
{
    public async Task<string?> DisplayActionSheetAsync(string title, string cancel, params string[] buttons)
    {
        var page = GetCurrentPage();
        if (page is null)
        {
            return null;
        }

        var choice = await MainThread.InvokeOnMainThreadAsync(
            () => page.DisplayActionSheetAsync(title, cancel, null, FlowDirection.MatchParent, buttons));
        return string.IsNullOrEmpty(choice) || choice == cancel ? null : choice;
    }

    // Shell.CurrentPage reflects modals and tabs; fall back to the window root for non-Shell hosts.
    private static Page? GetCurrentPage()
    {
        var shellPage = Shell.Current?.CurrentPage;
        if (shellPage is not null)
        {
            return shellPage;
        }

        var windows = Application.Current?.Windows;
        var root = windows is { Count: > 0 } ? windows[0].Page : null;
        return root switch
        {
            NavigationPage nav => nav.CurrentPage,
            TabbedPage tabs => tabs.CurrentPage,
            FlyoutPage flyout => flyout.Detail,
            _ => root,
        };
    }

    public Task OpenUriAsync(Uri uri) => Launcher.Default.OpenAsync(uri);
}
