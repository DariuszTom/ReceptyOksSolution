using Microsoft.Extensions.DependencyInjection;
using ReceptyOks.Chat.Maui.Resources;
using ReceptyOks.Chat.Maui.ViewModels;

namespace ReceptyOks.Chat.Maui.Views;

/// <summary>
/// Ready-to-use chat page. Resolve it from DI (registered by <c>UseChatView</c>) or navigate to its route.
/// </summary>
public partial class ChatPage : ContentPage
{
    private readonly bool _ownsViewModel;
    private bool _hadParent;

    /// <summary>
    /// DI constructor. The view model is created with <see cref="ActivatorUtilities"/> so the root
    /// container does not retain the disposable instance; the page disposes it when it leaves the tree.
    /// </summary>
    [ActivatorUtilitiesConstructor]
    public ChatPage(IServiceProvider services)
        : this(ActivatorUtilities.CreateInstance<ChatBotViewModel>(services), ownsViewModel: true)
    {
    }

    /// <summary>
    /// Hosts a caller-owned view model. The caller is responsible for disposing it.
    /// </summary>
    public ChatPage(ChatBotViewModel viewModel)
        : this(viewModel, ownsViewModel: false)
    {
    }

    private ChatPage(ChatBotViewModel viewModel, bool ownsViewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _ownsViewModel = ownsViewModel;
        ApplyDefaultResources(viewModel.Options);
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <summary>
    /// Copies package defaults into page resources, skipping keys the host app already defines in
    /// <see cref="Application.Resources"/>. Derived brushes/styles are rebuilt against the effective
    /// palette so host overrides of individual colors cascade.
    /// </summary>
    private void ApplyDefaultResources(ChatViewOptions options)
    {
        ChatTheme.Apply(Resources, Application.Current?.Resources, new ChatResources());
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

    protected override void OnParentSet()
    {
        base.OnParentSet();

        if (Parent is not null)
        {
            _hadParent = true;
            return;
        }

        // Parent is cleared when the page is popped from Shell/NavigationPage; ShellContent-cached pages keep it.
        if (_hadParent && _ownsViewModel && BindingContext is ChatBotViewModel vm)
        {
            BindingContext = null;
            vm.Dispose();
        }
    }
}