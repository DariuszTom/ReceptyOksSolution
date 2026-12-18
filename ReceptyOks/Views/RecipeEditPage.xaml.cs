using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebView;
using ReceptyOks.BlazorComponents.Services;
using ReceptyOks.ViewModels;

namespace ReceptyOks.Views;

public partial class RecipeEditPage : ContentPage
{
    private readonly RecipeEditViewModel _viewModel;
    private readonly InstructionsEditorState _editorState;
    private string _currentContent = string.Empty;
    private bool _isBlazorInitialized;
    private bool _isSubscribed;
    private bool _isDisposed;

    public RecipeEditPage(RecipeEditViewModel viewModel, InstructionsEditorState editorState)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _editorState = editorState;
        BindingContext = viewModel;

        // Set up Blazor component parameters
        SetupBlazorEditorParameters();
    }

    private void Subscribe()
    {
        if (_isSubscribed)
        {
            return;
        }

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _editorState.ContentChanged += OnEditorStateContentChanged;

        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeChanged += OnRequestedThemeChanged;
        }

        _isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_isSubscribed)
        {
            return;
        }

        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _editorState.ContentChanged -= OnEditorStateContentChanged;

        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeChanged -= OnRequestedThemeChanged;
        }

        _isSubscribed = false;
    }

    private bool IsDarkTheme => Application.Current?.RequestedTheme == AppTheme.Dark;

    private void SetupBlazorEditorParameters()
    {
        InstructionsEditorRoot.Parameters = new Dictionary<string, object?>
        {
            { "Content", _viewModel.Instructions ?? string.Empty },
            { "ContentChanged", EventCallback.Factory.Create<string>(this, OnBlazorContentChanged) },
            { "Placeholder", "Wprowadź instrukcje przygotowania..." },
            { "IsDarkTheme", IsDarkTheme }
        };
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        // Update Blazor component when theme changes
        MainThread.BeginInvokeOnMainThread(UpdateBlazorEditorContent);
    }

    private const double DefaultEditorHeight = 400;

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RecipeEditViewModel.Instructions))
        {
            // Push content to Blazor via shared state
            _currentContent = _viewModel.Instructions ?? string.Empty;
            _editorState.Content = _currentContent;
        }
        else if (e.PropertyName == nameof(RecipeEditViewModel.IsEditorFullScreen))
        {
            MainThread.BeginInvokeOnMainThread(UpdateEditorHeight);
        }
    }

    private void UpdateEditorHeight()
    {
        if (_viewModel.IsEditorFullScreen)
        {
            // Fill available page height, leaving room for the header row (~70px)
            var availableHeight = this.Height - 70;
            EditorBorder.HeightRequest = availableHeight > DefaultEditorHeight ? availableHeight : DefaultEditorHeight;
        }
        else
        {
            EditorBorder.HeightRequest = DefaultEditorHeight;
        }
    }

    private void OnEditorStateContentChanged(object? sender, string newContent)
    {
        _currentContent = newContent;
    }

    private void UpdateBlazorEditorContent()
    {
        if (InstructionsEditorRoot?.Parameters is not null)
        {
            InstructionsEditorRoot.Parameters = new Dictionary<string, object?>
            {
                { "Content", _currentContent },
                { "ContentChanged", EventCallback.Factory.Create<string>(this, OnBlazorContentChanged) },
                { "Placeholder", "Wprowadź instrukcje przygotowania..." },
                { "IsDarkTheme", IsDarkTheme }
            };
        }
    }

    private void OnBlazorContentChanged(string newContent)
    {
        _currentContent = newContent;
    }

    private void OnBlazorWebViewInitialized(object? sender, BlazorWebViewInitializedEventArgs e)
    {
        _isBlazorInitialized = true;
        _currentContent = _viewModel.Instructions ?? string.Empty;
        _editorState.Content = _currentContent;

#if ANDROID
        // Prevent the parent ScrollView from intercepting vertical touch events
        // so the Android WebView can scroll its own content.
        var androidWebView = e.WebView;
        androidWebView.Touch += (s, args) =>
        {
            androidWebView.Parent?.RequestDisallowInterceptTouchEvent(true);
            args.Handled = false;
        };
#endif

        MainThread.BeginInvokeOnMainThread(UpdateBlazorEditorContent);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Subscribe();

        if (BindingContext is RecipeEditViewModel vm)
        {
            await vm.InitializeCommand.ExecuteAsync(null);

            // Set content immediately — state queues it until Blazor signals ready.
            // OnBlazorWebViewInitialized handles the actual delivery timing.
            _currentContent = vm.Instructions ?? string.Empty;
            _editorState.Content = _currentContent;

            if (_isBlazorInitialized)
            {
                UpdateBlazorEditorContent();
            }
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Unsubscribe();
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);

        // OnDisappearing also fires when another page is pushed on top or a modal opens;
        // only dispose once this page has actually left the navigation stacks.
        if (_isDisposed || IsInNavigationStack())
        {
            return;
        }

        Unsubscribe();
        _viewModel.Dispose();
        _isDisposed = true;
    }

    private bool IsInNavigationStack() =>
        Navigation.NavigationStack.Contains(this) || Navigation.ModalStack.Contains(this);

    /// <summary>
    /// Metoda publiczna do pobierania HTML przed zapisem - wywo\u0142ywana z ViewModelu
    /// </summary>
    public Task<string> GetInstructionsHtmlAsync()
    {
        return Task.FromResult(_currentContent);
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        var html = _currentContent;
        _viewModel.Instructions = html;

        if (_viewModel.SaveCommand.CanExecute(null))
        {
            await _viewModel.SaveCommand.ExecuteAsync(null);
        }
    }
}
