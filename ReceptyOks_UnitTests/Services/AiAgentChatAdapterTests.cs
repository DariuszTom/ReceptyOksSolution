using Microsoft.Extensions.AI;
using Moq;
using ReceptyOks.Services;
using ReceptyOks.Shared.AI;

namespace ReceptyOks_UnitTests.Services;

[TestFixture]
public class AiAgentChatAdapterTests
{
    private Mock<IAiAgent> _agent = null!;
    private AiAgentChatAdapter _adapter = null!;

    [SetUp]
    public void SetUp()
    {
        _agent = new Mock<IAiAgent>();
        _adapter = new AiAgentChatAdapter(_agent.Object);
    }

    [TearDown]
    public void TearDown() => _adapter.Dispose();

    [Test]
    public void Constructor_NullAgent_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AiAgentChatAdapter(null!));
    }

    [Test]
    public void ConversationId_DelegatesToAgent()
    {
        _agent.SetupGet(a => a.ConversationId).Returns("abc");

        Assert.That(_adapter.ConversationId, Is.EqualTo("abc"));
    }

    [Test]
    public async Task ChatStreamAsync_DelegatesChatMessageOverload()
    {
        var message = new ChatMessage(ChatRole.User, "hi");
        Action<string> callback = _ => { };
        _agent.Setup(a => a.ChatStreamAsync(message, callback, It.IsAny<CancellationToken>())).ReturnsAsync("reply");

        var result = await _adapter.ChatStreamAsync(message, callback);

        Assert.That(result, Is.EqualTo("reply"));
        _agent.Verify(a => a.ChatStreamAsync(It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task SaveAndLoadConversation_DelegateToAgent()
    {
        _agent.Setup(a => a.SaveConversationAsync(It.IsAny<CancellationToken>())).ReturnsAsync("{}");

        var saved = await _adapter.SaveConversationAsync();
        await _adapter.LoadConversationAsync("{}", "id");

        Assert.That(saved, Is.EqualTo("{}"));
        _agent.Verify(a => a.LoadConversationAsync("{}", "id", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void GetHistory_SerializedMessages_MapsToChatHistoryEntries()
    {
        const string json = """
            {"Messages":[{"Role":"user","Content":"Hello"},{"Role":"assistant","Content":"Hi there"}]}
            """;

        var history = _adapter.GetHistory(json);

        Assert.That(history, Has.Count.EqualTo(2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(history[0].Content, Is.EqualTo("Hello"));
            Assert.That(history[0].IsUser, Is.True);
            Assert.That(history[1].Content, Is.EqualTo("Hi there"));
            Assert.That(history[1].IsUser, Is.False);
        }
    }

    [Test]
    public void GetHistory_EmptyThread_ReturnsEmpty()
    {
        Assert.That(_adapter.GetHistory(string.Empty), Is.Empty);
    }

    [Test]
    public void ClearHistory_DelegatesToAgent()
    {
        _adapter.ClearHistory();

        _agent.Verify(a => a.ClearHistory(), Times.Once);
    }

    [Test]
    public void Dispose_DelegatesToAgent()
    {
        using (var adapter = new AiAgentChatAdapter(_agent.Object))
        {
        }

        _agent.Verify(a => a.Dispose(), Times.Once);
    }
}
