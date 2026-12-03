using Microsoft.Extensions.AI;
using ReceptyOks.Chat.Maui.Abstractions;
using ReceptyOks.Shared.AI;

namespace ReceptyOks.Services;

/// <summary>
/// Adapts the app's <see cref="IAiAgent"/> to the chat package's <see cref="IChatAgent"/> contract.
/// </summary>
public sealed class AiAgentChatAdapter(IAiAgent agent) : IChatAgent
{
    private readonly IAiAgent _agent = agent ?? throw new ArgumentNullException(nameof(agent));

    public string? ConversationId => _agent.ConversationId;

    public Task<string> ChatStreamAsync(ChatMessage userMessage, Action<string> onTextReceived, CancellationToken cancellationToken = default)
        => _agent.ChatStreamAsync(userMessage, onTextReceived, cancellationToken);

    public Task<string> SaveConversationAsync(CancellationToken cancellationToken = default)
        => _agent.SaveConversationAsync(cancellationToken);

    public Task LoadConversationAsync(string serializedThread, string? conversationId = null, CancellationToken cancellationToken = default)
        => _agent.LoadConversationAsync(serializedThread, conversationId, cancellationToken);

    public IReadOnlyList<ChatHistoryEntry> GetHistory(string serializedThread)
        => ConversationHistoryParser.Parse(serializedThread)
            .Select(m => new ChatHistoryEntry(m.Content, m.IsUser, m.AttachmentBytes, m.AttachmentMediaType, m.AttachmentFileName))
            .ToList();

    public void ClearHistory() => _agent.ClearHistory();

    public void Dispose() => _agent.Dispose();
}
