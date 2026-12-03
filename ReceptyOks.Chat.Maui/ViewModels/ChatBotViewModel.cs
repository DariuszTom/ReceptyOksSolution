using Microsoft.Extensions.AI;
using ReceptyOks.Chat.Maui.Abstractions;
using UraniumUI.Icons.MaterialSymbols;

namespace ReceptyOks.Chat.Maui.ViewModels;

/// <summary>
/// ViewModel for the chat page, managing a conversation with an <see cref="IChatAgent"/>.
/// </summary>
public partial class ChatBotViewModel : ObservableObject, IDisposable
{
    private readonly IChatConversationStore _conversationStore;
    private readonly IChatAgentFactory _agentFactory;
    private readonly IChatAttachmentProvider _attachmentService;
    private readonly IChatDialogService _dialogs;
    private readonly ChatViewOptions _options;
    private readonly ILogger<ChatBotViewModel> _logger;
    private IChatAgent? _agent;
    private Task? _initializationTask;
    private CancellationTokenSource? _sendCts;
    private bool _userCancelled;
    private string? _currentConversationId;
    private readonly Lock _lifetimeLock = new();
    private bool _disposed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    private string _userInput = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPendingAttachment))]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveAttachmentCommand))]
    [NotifyCanExecuteChangedFor(nameof(ShowAttachmentOptionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickImageCommand))]
    [NotifyCanExecuteChangedFor(nameof(TakePhotoCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickPdfCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickDocumentCommand))]
    private ChatAttachment? _pendingAttachment;

    /// <summary>
    /// True when the user has picked an attachment but hasn't sent it yet.
    /// </summary>
    public bool HasPendingAttachment => PendingAttachment is not null;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    [NotifyCanExecuteChangedFor(nameof(ShowAttachmentOptionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickImageCommand))]
    [NotifyCanExecuteChangedFor(nameof(TakePhotoCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickPdfCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearConversationCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveConversationCommand))]
    [NotifyCanExecuteChangedFor(nameof(NewConversationCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    [NotifyCanExecuteChangedFor(nameof(ShowAttachmentOptionsCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickImageCommand))]
    [NotifyCanExecuteChangedFor(nameof(TakePhotoCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickPdfCommand))]
    [NotifyCanExecuteChangedFor(nameof(PickDocumentCommand))]
    private bool _isInitializing;

    [ObservableProperty]
    private string _initializationError = string.Empty;

    [ObservableProperty]
    private bool _hasInitializationError;

    [ObservableProperty]
    private bool _isHistorySheetOpen;

    [ObservableProperty]
    private bool _isLoadingHistory;

    /// <summary>User-facing texts bound by the page.</summary>
    public ChatStrings Strings => _options.Strings;

    /// <summary>Options the page uses to toggle features.</summary>
    public ChatViewOptions Options => _options;

    /// <summary>Avatar shown next to the assistant header.</summary>
    private ImageSource? _avatarSource;

    /// <summary>Avatar shown next to assistant messages (created lazily to stay UI-host independent).</summary>
    public ImageSource AvatarSource => _avatarSource ??= string.IsNullOrWhiteSpace(_options.AvatarImage)
        ? new FontImageSource
        {
            Glyph = MaterialOutlined.Smart_toy,
            FontFamily = _options.IconFontFamily,
            Color = Colors.White,
            Size = 28,
        }
        : ImageSource.FromFile(_options.AvatarImage);

    /// <summary>
    /// Gets the collection of chat messages displayed in the UI.
    /// </summary>
    public ObservableCollection<ChatMessageViewModel> Messages { get; } = [];

    /// <summary>
    /// Gets the collection of saved conversations for the history list.
    /// </summary>
    public ObservableCollection<ConversationHistoryItemViewModel> Conversations { get; } = [];

    public ChatBotViewModel(
        IChatConversationStore conversationStore,
        IChatAgentFactory agentFactory,
        IChatAttachmentProvider attachmentService,
        IChatDialogService dialogs,
        ChatViewOptions options,
        ILogger<ChatBotViewModel> logger)
    {
        _conversationStore = conversationStore ?? throw new ArgumentNullException(nameof(conversationStore));
        _agentFactory = agentFactory ?? throw new ArgumentNullException(nameof(agentFactory));
        _attachmentService = attachmentService ?? throw new ArgumentNullException(nameof(attachmentService));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        Messages.CollectionChanged += (_, _) => SaveConversationCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Initializes the AI agent using the configured <see cref="IChatAgentFactory"/>.
    /// Concurrent calls (e.g. repeated <c>OnAppearing</c>) share the same initialization.
    /// </summary>
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_agent is not null)
        {
            return Task.CompletedTask;
        }

        // Only share a still-running initialization; a completed (failed) one must be retryable.
        if (_initializationTask is { IsCompleted: false } pending)
        {
            return pending;
        }

        return _initializationTask = InitializeCoreAsync(cancellationToken);
    }

    private async Task InitializeCoreAsync(CancellationToken cancellationToken)
    {
        IsInitializing = true;
        HasInitializationError = false;
        InitializationError = string.Empty;

        try
        {
            var agent = await _agentFactory.CreateAgentAsync(cancellationToken);

            lock (_lifetimeLock)
            {
                if (_disposed)
                {
                    agent.Dispose();
                    return;
                }

                _agent = agent;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize AI agent");
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                HasInitializationError = true;
                InitializationError = Strings.InitializationFailed;
            });
        }
        finally
        {
            IsInitializing = false;
        }
    }

    private bool CanSendMessage =>
        (!string.IsNullOrWhiteSpace(UserInput) || PendingAttachment is not null)
        && !IsBusy
        && !IsInitializing
        && _agent is not null;

    /// <summary>
    /// Sends the user's message to the AI agent and streams the response.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSendMessage))]
    private async Task SendMessageAsync()
    {
        if (_agent is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(UserInput) && PendingAttachment is null)
        {
            return;
        }

        HasError = false;
        ErrorMessage = string.Empty;

        var userText = UserInput.Trim();
        UserInput = string.Empty;

        // Snapshot and clear the pending attachment so the UI resets immediately.
        var attachment = PendingAttachment;
        PendingAttachment = null;

        Messages.Add(new ChatMessageViewModel(userText, isUser: true)
        {
            AttachmentPath = attachment?.FilePath,
            AttachmentMediaType = attachment?.MediaType,
            AttachmentFileName = attachment?.OriginalFileName,
        });

        var assistantMessage = new ChatMessageViewModel(string.Empty, isUser: false);
        Messages.Add(assistantMessage);

        IsBusy = true;
        _userCancelled = false;
        _sendCts = new CancellationTokenSource(_options.SendTimeout);

        void OnChunk(string chunk) => MainThread.BeginInvokeOnMainThread(() => assistantMessage.Content += chunk);

        try
        {
            var chatMessage = BuildChatMessage(userText, attachment);
            await _agent.ChatStreamAsync(chatMessage, OnChunk, _sendCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            var timedOut = !_userCancelled;
            if (timedOut)
            {
                _logger.LogWarning("Chat response timed out after {Timeout}", _options.SendTimeout);
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (string.IsNullOrEmpty(assistantMessage.Content))
                {
                    assistantMessage.Content = timedOut ? Strings.TimedOut : Strings.Cancelled;
                }

                if (timedOut)
                {
                    HasError = true;
                    ErrorMessage = Strings.SendTimedOut;
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send chat message");
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                HasError = true;
                ErrorMessage = Strings.SendFailed;
                assistantMessage.Content = Strings.SendFailedPlaceholder;
            });
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                IsBusy = false;
                _sendCts?.Dispose();
                _sendCts = null;
            });
        }
    }

    internal ChatMessage BuildChatMessage(string userText, ChatAttachment? attachment)
    {
        if (attachment is null)
        {
            return new ChatMessage(ChatRole.User, userText);
        }

        if (attachment.IsTextDocument)
        {
            // Text document: inline extracted content into the prompt as fenced context.
            var instruction = string.IsNullOrWhiteSpace(userText) ? Strings.AnalyzeDocumentPrompt : userText;
            var promptText =
                $"{instruction}\n\n" +
                $"{string.Format(Strings.DocumentContentHeaderFormat, attachment.OriginalFileName)}\n" +
                $"{attachment.TextContent}\n" +
                Strings.DocumentContentFooter;

            return new ChatMessage(ChatRole.User, promptText);
        }

        // Multimodal: text + binary attachment (image or PDF).
        var text = string.IsNullOrWhiteSpace(userText)
            ? (attachment.IsPdf ? Strings.AnalyzePdfPrompt : Strings.AnalyzeImagePrompt)
            : userText;

        return new ChatMessage(ChatRole.User,
        [
            new TextContent(text),
            new DataContent(attachment.Data, attachment.MediaType),
        ]);
    }

    private bool CanCancel => IsBusy;

    /// <summary>
    /// Cancels the current message sending operation.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel()
    {
        _userCancelled = true;
        _sendCts?.Cancel();
    }

    /// <summary>
    /// Opens a hyperlink tapped in a rendered markdown message in the system browser.
    /// </summary>
    [RelayCommand]
    private async Task OpenLinkAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        if (!url.Contains("://", StringComparison.Ordinal))
        {
            url = "https://" + url;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)) return;

        try
        {
            await _dialogs.OpenUriAsync(uri);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to open link {Url}", url);
        }
    }

    private bool CanPickAttachment => !IsBusy && !IsInitializing && PendingAttachment is null;

    /// <summary>
    /// Shows an action sheet letting the user choose how to attach a file
    /// (gallery, camera, PDF, or document). Replaces any previously pending attachment.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanPickAttachment))]
    private async Task ShowAttachmentOptionsAsync()
    {
        var buttons = new List<string>(4);
        if (_options.EnableCamera)
        {
            buttons.Add(Strings.AttachmentTakePhoto);
        }
        buttons.Add(Strings.AttachmentPickImage);
        buttons.Add(Strings.AttachmentPickPdf);
        buttons.Add(Strings.AttachmentPickDocument);

        string? choice;
        try
        {
            choice = await _dialogs.DisplayActionSheetAsync(Strings.AttachmentMenuTitle, Strings.Cancel, [.. buttons]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to display attachment action sheet");
            return;
        }

        if (string.IsNullOrEmpty(choice) || choice == Strings.Cancel)
        {
            return;
        }

        if (choice == Strings.AttachmentTakePhoto)
        {
            await TakePhotoAsync().ConfigureAwait(false);
        }
        else if (choice == Strings.AttachmentPickImage)
        {
            await PickImageAsync().ConfigureAwait(false);
        }
        else if (choice == Strings.AttachmentPickPdf)
        {
            await PickPdfAsync().ConfigureAwait(false);
        }
        else if (choice == Strings.AttachmentPickDocument)
        {
            await PickDocumentAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Picks a photo from the device gallery.</summary>
    [RelayCommand(CanExecute = nameof(CanPickAttachment))]
    private async Task PickImageAsync()
    {
        var attachment = await _attachmentService.PickImageAsync().ConfigureAwait(false);
        await ApplyPickedAttachmentAsync(attachment).ConfigureAwait(false);
    }

    /// <summary>Captures a photo with the device camera.</summary>
    [RelayCommand(CanExecute = nameof(CanPickAttachment))]
    private async Task TakePhotoAsync()
    {
        var attachment = await _attachmentService.CapturePhotoAsync().ConfigureAwait(false);
        await ApplyPickedAttachmentAsync(attachment).ConfigureAwait(false);
    }

    /// <summary>Picks a PDF document from the file system.</summary>
    [RelayCommand(CanExecute = nameof(CanPickAttachment))]
    private async Task PickPdfAsync()
    {
        var attachment = await _attachmentService.PickPdfAsync().ConfigureAwait(false);
        await ApplyPickedAttachmentAsync(attachment).ConfigureAwait(false);
    }

    /// <summary>Picks a text-based document (TXT, MD, CSV, JSON, DOCX, ...) from the file system.</summary>
    [RelayCommand(CanExecute = nameof(CanPickAttachment))]
    private async Task PickDocumentAsync()
    {
        var attachment = await _attachmentService.PickDocumentAsync().ConfigureAwait(false);
        await ApplyPickedAttachmentAsync(attachment).ConfigureAwait(false);
    }

    private bool CanRemoveAttachment => PendingAttachment is not null;

    /// <summary>Removes the currently pending attachment before the message is sent.</summary>
    [RelayCommand(CanExecute = nameof(CanRemoveAttachment))]
    private void RemoveAttachment()
    {
        var attachment = PendingAttachment;
        PendingAttachment = null;

        if (attachment is not null)
        {
            _attachmentService.DeleteAttachment(attachment.FilePath);
        }
    }

    private Task ApplyPickedAttachmentAsync(ChatAttachment? attachment)
    {
        if (attachment is null)
        {
            return Task.CompletedTask;
        }

        return MainThread.InvokeOnMainThreadAsync(() => PendingAttachment = attachment);
    }

    private bool CanModifyConversation => !IsBusy;

    /// <summary>
    /// Clears all messages and resets the conversation.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanModifyConversation))]
    private void ClearConversation()
    {
        Messages.Clear();
        _agent?.ClearHistory();
        _currentConversationId = null;
        HasError = false;
        ErrorMessage = string.Empty;

        // Preserve a pending (not-yet-sent) attachment so the user does not lose it when
        // they clear the conversation mid-compose.
        var keep = PendingAttachment?.FilePath is { Length: > 0 } path
            ? new[] { path }
            : Array.Empty<string>();
        _attachmentService.CleanupOrphanAttachments(keep);
    }

    /// <summary>
    /// Retries initialization after an error.
    /// </summary>
    [RelayCommand]
    private async Task RetryInitializationAsync()
    {
        await InitializeAsync();
    }

    /// <summary>
    /// Opens the conversation history sheet.
    /// </summary>
    [RelayCommand]
    private async Task OpenHistoryAsync()
    {
        IsHistorySheetOpen = true;
        await LoadConversationsAsync();
    }

    /// <summary>
    /// Closes the conversation history sheet.
    /// </summary>
    [RelayCommand]
    private void CloseHistory()
    {
        IsHistorySheetOpen = false;
    }

    private async Task LoadConversationsAsync()
    {
        if (IsLoadingHistory)
        {
            return;
        }

        IsLoadingHistory = true;

        try
        {
            var conversations = await _conversationStore.GetConversationsAsync().ConfigureAwait(false);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Conversations.Clear();
                foreach (var conv in conversations)
                {
                    Conversations.Add(new ConversationHistoryItemViewModel(
                        conv.Id,
                        conv.Title ?? Strings.UntitledConversation,
                        conv.UpdatedAt));
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load conversations");
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => IsLoadingHistory = false);
        }
    }

    /// <summary>
    /// Loads a specific conversation from history.
    /// </summary>
    [RelayCommand]
    private async Task LoadConversationAsync(ConversationHistoryItemViewModel item)
    {
        if (item is null || _agent is null) return;

        IsHistorySheetOpen = false;
        IsBusy = true;

        try
        {
            var conversation = await _conversationStore.GetConversationAsync(item.Id).ConfigureAwait(false);
            if (conversation is null)
            {
                _logger.LogWarning("Conversation {Id} not found", item.Id);
                return;
            }

            await _agent.LoadConversationAsync(conversation.SerializedThread, conversation.Id).ConfigureAwait(false);
            _currentConversationId = conversation.Id;

            // Attachments embedded in the saved thread are rematerialised onto disk so thumbnails render.
            var history = _agent.GetHistory(conversation.SerializedThread);

            var viewModels = new List<ChatMessageViewModel>(history.Count);
            foreach (var message in history)
            {
                ChatAttachment? restored = null;
                if (message.AttachmentBytes is { Length: > 0 } bytes &&
                    !string.IsNullOrEmpty(message.AttachmentMediaType))
                {
                    try
                    {
                        restored = await _attachmentService
                            .MaterializeAsync(bytes, message.AttachmentMediaType, message.AttachmentFileName)
                            .ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to materialize attachment from history");
                    }
                }

                viewModels.Add(new ChatMessageViewModel(message.Content, message.IsUser)
                {
                    AttachmentPath = restored?.FilePath,
                    AttachmentMediaType = restored?.MediaType ?? message.AttachmentMediaType,
                    AttachmentFileName = restored?.OriginalFileName ?? message.AttachmentFileName,
                });
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Messages.Clear();

                foreach (var vm in viewModels)
                {
                    Messages.Add(vm);
                }

                if (viewModels.Count == 0)
                {
                    Messages.Add(new ChatMessageViewModel(
                        string.Format(Strings.ConversationLoadedFormat, item.Title), isUser: false));
                }
            });

            var keepPaths = viewModels
                .Select(vm => vm.AttachmentPath)
                .Where(p => !string.IsNullOrEmpty(p))
                .Cast<string>()
                .ToArray();
            _attachmentService.CleanupOrphanAttachments(keepPaths);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load conversation {Id}", item.Id);
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                HasError = true;
                ErrorMessage = Strings.LoadConversationFailed;
            });
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => IsBusy = false);
        }
    }

    private bool CanSaveConversation => !IsBusy && Messages.Count > 0;

    /// <summary>
    /// Saves the current conversation to the store.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSaveConversation))]
    private async Task SaveConversationAsync()
    {
        if (_agent is null || Messages.Count == 0) return;

        IsBusy = true;

        try
        {
            var serializedThread = await _agent.SaveConversationAsync().ConfigureAwait(false);
            _currentConversationId ??= Guid.NewGuid().ToString();

            var firstUserMessage = Messages.FirstOrDefault(m => m.IsUser);
            var title = BuildTitle(firstUserMessage?.Content);

            await _conversationStore.SaveConversationAsync(_currentConversationId, title, serializedThread).ConfigureAwait(false);

            _logger.LogInformation("Conversation saved with ID {Id}", _currentConversationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save conversation");
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                HasError = true;
                ErrorMessage = Strings.SaveConversationFailed;
            });
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => IsBusy = false);
        }
    }

    internal string BuildTitle(string? firstUserMessage)
    {
        if (string.IsNullOrWhiteSpace(firstUserMessage))
        {
            return Strings.DefaultConversationTitle;
        }

        var max = Math.Max(1, _options.MaxTitleLength);
        return firstUserMessage.Length > max
            ? firstUserMessage[..max] + "..."
            : firstUserMessage;
    }

    /// <summary>
    /// Deletes a conversation from history.
    /// </summary>
    [RelayCommand]
    private async Task DeleteConversationAsync(ConversationHistoryItemViewModel item)
    {
        if (item is null) return;

        try
        {
            await _conversationStore.DeleteConversationAsync(item.Id).ConfigureAwait(false);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Conversations.Remove(item);

                if (_currentConversationId == item.Id)
                {
                    ClearConversation();
                }
            });

            _logger.LogInformation("Conversation {Id} deleted", item.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete conversation {Id}", item.Id);
        }
    }

    /// <summary>
    /// Starts a new conversation, saving the current one if it has messages.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanModifyConversation))]
    private async Task NewConversationAsync()
    {
        if (Messages.Count > 0 && _agent is not null)
        {
            await SaveConversationAsync();
        }

        ClearConversation();
        IsHistorySheetOpen = false;
    }

    /// <summary>Cancels any in-flight request and releases the underlying agent.</summary>
    public void Dispose()
    {
        IChatAgent? agent;
        lock (_lifetimeLock)
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

            agent = _agent;
            _agent = null;
        }

        _sendCts?.Cancel();
        _sendCts?.Dispose();
        _sendCts = null;

        agent?.Dispose();
        GC.SuppressFinalize(this);
    }
}
