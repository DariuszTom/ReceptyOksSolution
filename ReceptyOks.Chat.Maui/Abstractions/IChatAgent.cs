using Microsoft.Extensions.AI;

namespace ReceptyOks.Chat.Maui.Abstractions;

/// <summary>
/// A single message restored from a serialized conversation thread.
/// </summary>
/// <param name="Content">Plain-text / markdown content of the message.</param>
/// <param name="IsUser"><c>true</c> for user messages, <c>false</c> for assistant messages.</param>
/// <param name="AttachmentBytes">Raw bytes of an attachment embedded in the message, if any.</param>
/// <param name="AttachmentMediaType">MIME type of the attachment, if any.</param>
/// <param name="AttachmentFileName">Original file name of the attachment, if known.</param>
public sealed record ChatHistoryEntry(
    string Content,
    bool IsUser,
    byte[]? AttachmentBytes = null,
    string? AttachmentMediaType = null,
    string? AttachmentFileName = null);

/// <summary>
/// Minimal conversational agent contract consumed by the chat view. Implement it (or adapt an existing
/// agent) to plug any LLM backend into the UI.
/// </summary>
public interface IChatAgent : IDisposable
{
    /// <summary>Identifier of the currently loaded conversation, if any.</summary>
    string? ConversationId { get; }

    /// <summary>
    /// Sends a user message (text and optional <see cref="DataContent"/> attachments) and streams the
    /// textual response through <paramref name="onTextReceived"/>.
    /// </summary>
    /// <returns>The complete response text.</returns>
    Task<string> ChatStreamAsync(ChatMessage userMessage, Action<string> onTextReceived, CancellationToken cancellationToken = default);

    /// <summary>Serializes the current conversation thread so it can be persisted.</summary>
    Task<string> SaveConversationAsync(CancellationToken cancellationToken = default);

    /// <summary>Restores a previously serialized conversation thread.</summary>
    Task LoadConversationAsync(string serializedThread, string? conversationId = null, CancellationToken cancellationToken = default);

    /// <summary>Parses a serialized conversation thread into display entries.</summary>
    IReadOnlyList<ChatHistoryEntry> GetHistory(string serializedThread);

    /// <summary>Forgets the current conversation.</summary>
    void ClearHistory();
}

/// <summary>
/// Creates the <see cref="IChatAgent"/> used by the chat view. Register an implementation in the host app.
/// </summary>
public interface IChatAgentFactory
{
    Task<IChatAgent> CreateAgentAsync(CancellationToken cancellationToken = default);
}
