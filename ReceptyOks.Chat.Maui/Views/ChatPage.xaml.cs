using ReceptyOks.Chat.Maui.Resources;
using ReceptyOks.Chat.Maui.ViewModels;

namespace ReceptyOks.Chat.Maui.Views;

/// <summary>
/// Ready-to-use chat page. Resolve it from DI (registered by <c>UseChatView</c>) or navigate to its route.
/// </summary>
public partial class ChatPage : ContentPage
{
    public ChatPage(ChatBotViewModel viewModel)
    {
        ApplyDefaultResources(viewModel.Options);
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <summary>
    /// Copies package defaults into page resources, skipping keys the host app already
    /// defines in <see cref="Application.Resources"/> so they can be overridden.
    /// </summary>
    private void ApplyDefaultResources(ChatViewOptions options)
    {
        var appResources = Application.Current?.Resources;
        foreach (var (key, value) in new ChatResources())
        {
            if (appResources is not null && appResources.TryGetValue(key, out _))
            {
                continue;
            }

            Resources[key] = value;
        }

        Resources["ChatIconFont"] = options.IconFontFamily;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is ChatBotViewModel vm)
        {
            try
            {
                await vm.InitializeAsync();
            }
            catch
            {
                // Initialization errors are surfaced by the view model.
            }
        }
    }
}
