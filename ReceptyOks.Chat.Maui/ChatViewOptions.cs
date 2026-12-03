namespace ReceptyOks.Chat.Maui;

/// <summary>
/// Configuration for the chat view, supplied through <c>builder.UseChatView(options => ...)</c>.
/// </summary>
public sealed class ChatViewOptions
{
    /// <summary>
    /// Global Shell route under which <see cref="Views.ChatPage"/> is registered. Default: <c>chat</c>.
    /// Set to <see langword="null"/> when the page is hosted directly in the Shell hierarchy (ShellContent).
    /// </summary>
    public string? Route { get; set; } = "chat";

    /// <summary>
    /// Timeout for a single send/stream round-trip. Default: 3 minutes.
    /// </summary>
    public TimeSpan SendTimeout { get; set; } = TimeSpan.FromMinutes(3);

    /// <summary>Show the attachment (paperclip) button. Default: <c>true</c>.</summary>
    public bool EnableAttachments { get; set; } = true;

    /// <summary>Offer the "take photo" option in the attachment menu. Default: <c>true</c>.</summary>
    public bool EnableCamera { get; set; } = true;

    /// <summary>Show the Save / History header actions. Default: <c>true</c>.</summary>
    public bool ShowConversationHistory { get; set; } = true;

    /// <summary>
    /// Optional image file name (a <c>MauiImage</c> in the host app) used as the assistant avatar.
    /// When <c>null</c> a Material "smart toy" glyph is displayed instead.
    /// </summary>
    public string? AvatarImage { get; set; }

    /// <summary>
    /// Font family alias registered in the host app for Material Symbols Outlined glyphs.
    /// Default: <c>MaterialSymbolsOutlined</c>.
    /// </summary>
    public string IconFontFamily { get; set; } = "MaterialSymbolsOutlined";

    /// <summary>Maximum length of an auto-generated conversation title. Default: 50.</summary>
    public int MaxTitleLength { get; set; } = 50;

    /// <summary>
    /// All user-facing texts. Defaults are English; assign <see cref="ChatStrings.Polish"/> (or
    /// <see cref="ChatStrings.English"/>) or override individual properties to localize.
    /// </summary>
    public ChatStrings Strings { get; set; } = ChatStrings.English();
}

/// <summary>
/// User-facing texts used by the chat view. Defaults are English. Use the <see cref="English"/> /
/// <see cref="Polish"/> factories as a starting point and override individual properties as needed.
/// </summary>
public sealed class ChatStrings
{
    public string HeaderTitle { get; set; } = "Assistant";
    public string HeaderSubtitle { get; set; } = "Ready to help";
    public string Save { get; set; } = "Save";
    public string History { get; set; } = "History";
    public string Clear { get; set; } = "Clear";
    public string EmptyTitle { get; set; } = "Start a conversation";
    public string EmptySubtitle { get; set; } = "Ask me anything or request suggestions";
    public string RemoveAttachment { get; set; } = "Remove attachment";
    public string AddAttachment { get; set; } = "Add attachment";
    public string InputPlaceholder { get; set; } = "Type a message...";
    public string Initializing { get; set; } = "Initializing assistant...";
    public string InitializationErrorTitle { get; set; } = "Initialization error";
    public string Retry { get; set; } = "Try again";
    public string HistoryTitle { get; set; } = "Conversation history";
    public string NewConversation { get; set; } = "New conversation";
    public string NoConversations { get; set; } = "No saved conversations";
    public string Delete { get; set; } = "Delete";
    public string Cancel { get; set; } = "Cancel";

    public string AttachmentMenuTitle { get; set; } = "Add attachment";
    public string AttachmentTakePhoto { get; set; } = "Take a photo";
    public string AttachmentPickImage { get; set; } = "Choose from gallery";
    public string AttachmentPickPdf { get; set; } = "Choose a PDF file";
    public string AttachmentPickDocument { get; set; } = "Choose a document (TXT, DOCX, ...)";

    public string InitializationFailed { get; set; } = "Failed to initialize the AI assistant. Please try again.";
    public string SendFailed { get; set; } = "Failed to send the message. Please try again.";
    public string SendFailedPlaceholder { get; set; } = "[Error - try again]";
    public string Cancelled { get; set; } = "[Cancelled]";
    public string TimedOut { get; set; } = "[Timed out]";
    public string SendTimedOut { get; set; } = "The assistant did not respond in time. Please try again.";
    public string LoadConversationFailed { get; set; } = "Failed to load the conversation.";
    public string SaveConversationFailed { get; set; } = "Failed to save the conversation.";
    public string UntitledConversation { get; set; } = "Untitled conversation";
    public string DefaultConversationTitle { get; set; } = "Conversation";
    /// <summary>Format string with <c>{0}</c> = conversation title.</summary>
    public string ConversationLoadedFormat { get; set; } = "[Conversation loaded: {0}]";

    public string AnalyzeDocumentPrompt { get; set; } = "Analyze the attached document.";
    public string AnalyzePdfPrompt { get; set; } = "Analyze the attached PDF document.";
    public string AnalyzeImagePrompt { get; set; } = "Analyze the attached image.";
    /// <summary>Format string with <c>{0}</c> = file name.</summary>
    public string DocumentContentHeaderFormat { get; set; } = "--- Content of file \"{0}\" ---";
    public string DocumentContentFooter { get; set; } = "--- End of file ---";

    public string PickPdfTitle { get; set; } = "Choose a PDF file";
    public string PickDocumentTitle { get; set; } = "Choose a document";
    public string TakePhotoTitle { get; set; } = "Take a photo";
    public string PickPhotoTitle { get; set; } = "Choose a photo";
    public string TextTruncatedMarker { get; set; } = "[... content truncated ...]";

    /// <summary>Creates the default English string set.</summary>
    public static ChatStrings English() => new();

    /// <summary>Creates the Polish string set.</summary>
    public static ChatStrings Polish() => new()
    {
        HeaderTitle = "Asystent",
        HeaderSubtitle = "Gotowy do pomocy",
        Save = "Zapisz",
        History = "Historia",
        Clear = "Wyczyść",
        EmptyTitle = "Rozpocznij rozmowę",
        EmptySubtitle = "Zapytaj mnie o cokolwiek lub poproś o sugestie",
        RemoveAttachment = "Usuń załącznik",
        AddAttachment = "Dodaj załącznik",
        InputPlaceholder = "Napisz wiadomość...",
        Initializing = "Inicjalizowanie asystenta...",
        InitializationErrorTitle = "Błąd inicjalizacji",
        Retry = "Spróbuj ponownie",
        HistoryTitle = "Historia rozmów",
        NewConversation = "Nowa rozmowa",
        NoConversations = "Brak zapisanych rozmów",
        Delete = "Usuń",
        Cancel = "Anuluj",

        AttachmentMenuTitle = "Dodaj załącznik",
        AttachmentTakePhoto = "Zrób zdjęcie",
        AttachmentPickImage = "Wybierz z galerii",
        AttachmentPickPdf = "Wybierz plik PDF",
        AttachmentPickDocument = "Wybierz dokument (TXT, DOCX, ...)",

        InitializationFailed = "Nie udało się zainicjalizować asystenta AI. Spróbuj ponownie.",
        SendFailed = "Nie udało się wysłać wiadomości. Spróbuj ponownie.",
        SendFailedPlaceholder = "[Błąd - spróbuj ponownie]",
        Cancelled = "[Anulowano]",
        TimedOut = "[Przekroczono limit czasu]",
        SendTimedOut = "Asystent nie odpowiedział na czas. Spróbuj ponownie.",
        LoadConversationFailed = "Nie udało się załadować rozmowy.",
        SaveConversationFailed = "Nie udało się zapisać rozmowy.",
        UntitledConversation = "Rozmowa bez tytułu",
        DefaultConversationTitle = "Rozmowa",
        ConversationLoadedFormat = "[Załadowano rozmowę: {0}]",

        AnalyzeDocumentPrompt = "Przeanalizuj załączony dokument.",
        AnalyzePdfPrompt = "Przeanalizuj załączony dokument PDF.",
        AnalyzeImagePrompt = "Przeanalizuj załączony obraz.",
        DocumentContentHeaderFormat = "--- Zawartość pliku \"{0}\" ---",
        DocumentContentFooter = "--- Koniec pliku ---",

        PickPdfTitle = "Wybierz plik PDF",
        PickDocumentTitle = "Wybierz dokument",
        TakePhotoTitle = "Zrób zdjęcie",
        PickPhotoTitle = "Wybierz zdjęcie",
        TextTruncatedMarker = "[... treść skrócona ...]",
    };
}
