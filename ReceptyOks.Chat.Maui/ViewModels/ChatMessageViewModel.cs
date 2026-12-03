namespace ReceptyOks.Chat.Maui.ViewModels;

/// <summary>
/// Represents a single chat message for display in the UI.
/// </summary>
public partial class ChatMessageViewModel(string content, bool isUser) : ObservableObject
{
    [ObservableProperty]
    private string _content = content;

    /// <summary>
    /// Gets a value indicating whether this message is from the user.
    /// </summary>
    public bool IsUser { get; } = isUser;

    /// <summary>
    /// Gets a value indicating whether this message is from the assistant.
    /// </summary>
    public bool IsAssistant => !IsUser;

    /// <summary>Absolute path to the persisted attachment file, if any.</summary>
    public string? AttachmentPath { get; init; }

    /// <summary>MIME type of the attachment (e.g. image/jpeg, application/pdf).</summary>
    public string? AttachmentMediaType { get; init; }

    /// <summary>Original file name shown to the user.</summary>
    public string? AttachmentFileName { get; init; }

    public bool HasAttachment => !string.IsNullOrEmpty(AttachmentPath);

    public bool HasImageAttachment =>
        HasAttachment && (AttachmentMediaType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false);

    public bool HasPdfAttachment =>
        HasAttachment && string.Equals(AttachmentMediaType, System.Net.Mime.MediaTypeNames.Application.Pdf, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the attachment is a text-based document (TXT/MD/CSV/DOCX/...)—not an image nor a PDF.</summary>
    public bool HasDocumentAttachment => HasAttachment && !HasImageAttachment && !HasPdfAttachment;
}
