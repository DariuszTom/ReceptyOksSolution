using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ReceptyOks.Chat.Maui.Abstractions;
using ReceptyOks.Chat.Maui.ViewModels;

namespace ReceptyOks.Chat.Maui.Tests;

[TestFixture]
public class ChatBotViewModelTests
{
    private static ChatBotViewModel Create(ChatViewOptions? options = null) => new(
        Mock.Of<IChatConversationStore>(),
        Mock.Of<IChatAgentFactory>(),
        Mock.Of<IChatAttachmentProvider>(),
        Mock.Of<IChatDialogService>(),
        options ?? new ChatViewOptions(),
        NullLogger<ChatBotViewModel>.Instance);

    [Test]
    public async Task InitializeAsync_ConcurrentCalls_CreateAgentOnce()
    {
        var tcs = new TaskCompletionSource<IChatAgent>();
        var factory = new Mock<IChatAgentFactory>();
        factory.Setup(f => f.CreateAgentAsync(It.IsAny<CancellationToken>())).Returns(tcs.Task);
        using var vm = new ChatBotViewModel(
            Mock.Of<IChatConversationStore>(), factory.Object, Mock.Of<IChatAttachmentProvider>(),
            Mock.Of<IChatDialogService>(), new ChatViewOptions(), NullLogger<ChatBotViewModel>.Instance);

        var first = vm.InitializeAsync();
        var second = vm.InitializeAsync();
        Assert.That(vm.IsInitializing, Is.True);

        tcs.SetResult(Mock.Of<IChatAgent>());
        await Task.WhenAll(first, second);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(vm.IsInitializing, Is.False);
            Assert.That(vm.SendMessageCommand.CanExecute(null), Is.False, "no input yet");
        };
        factory.Verify(f => f.CreateAgentAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Dispose_AfterInitialize_DisposesAgent()
    {
        var agent = new Mock<IChatAgent>();
        var factory = new Mock<IChatAgentFactory>();
        factory.Setup(f => f.CreateAgentAsync(It.IsAny<CancellationToken>())).ReturnsAsync(agent.Object);
        var vm = new ChatBotViewModel(
            Mock.Of<IChatConversationStore>(), factory.Object, Mock.Of<IChatAttachmentProvider>(),
            Mock.Of<IChatDialogService>(), new ChatViewOptions(), NullLogger<ChatBotViewModel>.Instance);
        await vm.InitializeAsync();

        vm.Dispose();
        vm.Dispose();

        agent.Verify(a => a.Dispose(), Times.Once);
    }

    [Test]
    public async Task Dispose_WhileInitializationPending_DisposesLateAgent()
    {
        var agent = new Mock<IChatAgent>();
        var tcs = new TaskCompletionSource<IChatAgent>();
        var factory = new Mock<IChatAgentFactory>();
        factory.Setup(f => f.CreateAgentAsync(It.IsAny<CancellationToken>())).Returns(tcs.Task);
        var vm = new ChatBotViewModel(
            Mock.Of<IChatConversationStore>(), factory.Object, Mock.Of<IChatAttachmentProvider>(),
            Mock.Of<IChatDialogService>(), new ChatViewOptions(), NullLogger<ChatBotViewModel>.Instance);
        var init = vm.InitializeAsync();

        vm.Dispose();
        tcs.SetResult(agent.Object);
        await init;

        agent.Verify(a => a.Dispose(), Times.Once);
    }

    [Test]
    public async Task InitializeAsync_AfterSynchronousFactoryFailure_RetriesFactory()
    {
        var factory = new Mock<IChatAgentFactory>();
        factory.Setup(f => f.CreateAgentAsync(It.IsAny<CancellationToken>())).Throws<InvalidOperationException>();
        using var vm = new ChatBotViewModel(
            Mock.Of<IChatConversationStore>(), factory.Object, Mock.Of<IChatAttachmentProvider>(),
            Mock.Of<IChatDialogService>(), new ChatViewOptions(), NullLogger<ChatBotViewModel>.Instance);

        await InitializeIgnoringErrorsAsync(vm);
        await InitializeIgnoringErrorsAsync(vm);

        factory.Verify(f => f.CreateAgentAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Test]
    public void InitializeAsync_AfterDispose_Throws()
    {
        var vm = Create();
        vm.Dispose();

        Assert.Throws<ObjectDisposedException>(() => vm.InitializeAsync());
    }

    // The failure path marshals to MainThread, which is unavailable in the test host; the
    // resulting fault still completes the task, which is all the retry logic depends on.
    private static async Task InitializeIgnoringErrorsAsync(ChatBotViewModel vm)
    {
        try
        {
            await vm.InitializeAsync();
        }
        catch
        {
        }
    }

    [Test]
    public void Commands_WhenBusy_AreDisabled()
    {
        using var vm = Create();
        vm.Messages.Add(new ChatMessageViewModel("hi", isUser: true));

        vm.IsBusy = true;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(vm.ClearConversationCommand.CanExecute(null), Is.False);
            Assert.That(vm.SaveConversationCommand.CanExecute(null), Is.False);
            Assert.That(vm.NewConversationCommand.CanExecute(null), Is.False);
            Assert.That(vm.CancelCommand.CanExecute(null), Is.True);
        }
    }

    [Test]
    public void SaveConversationCommand_CanExecute_TracksMessageCount()
    {
        using var vm = Create();
        Assert.That(vm.SaveConversationCommand.CanExecute(null), Is.False);

        vm.Messages.Add(new ChatMessageViewModel("hi", isUser: true));

        Assert.That(vm.SaveConversationCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void Constructor_NullStore_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ChatBotViewModel(
            null!, Mock.Of<IChatAgentFactory>(), Mock.Of<IChatAttachmentProvider>(), Mock.Of<IChatDialogService>(),
            new ChatViewOptions(), NullLogger<ChatBotViewModel>.Instance));
    }

    [Test]
    public void Constructor_Default_HasEmptyCollectionsAndStrings()
    {
        var options = new ChatViewOptions();
        var vm = Create(options);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(vm.Messages, Is.Empty);
            Assert.That(vm.Conversations, Is.Empty);
            Assert.That(vm.Strings, Is.SameAs(options.Strings));
            Assert.That(vm.Options, Is.SameAs(options));
        }
    }

    [Test]
    public void BuildChatMessage_NoAttachment_ReturnsPlainUserMessage()
    {
        var message = Create().BuildChatMessage("hello", null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(message.Role, Is.EqualTo(ChatRole.User));
            Assert.That(message.Text, Is.EqualTo("hello"));
            Assert.That(message.Contents, Has.Count.EqualTo(1));
        };
    }

    [Test]
    public void BuildChatMessage_ImageAttachmentWithoutText_UsesAnalyzeImagePrompt()
    {
        var vm = Create();
        var attachment = new ChatAttachment("p", "image/png", "a.png", [1, 2, 3]);

        var message = vm.BuildChatMessage("  ", attachment);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(message.Contents, Has.Count.EqualTo(2));
            Assert.That(message.Text, Is.EqualTo(vm.Strings.AnalyzeImagePrompt));
            Assert.That(message.Contents.OfType<DataContent>().Single().MediaType, Is.EqualTo("image/png"));
        }
    }

    [Test]
    public void BuildChatMessage_PdfAttachmentWithoutText_UsesAnalyzePdfPrompt()
    {
        var vm = Create();
        var attachment = new ChatAttachment("p", "application/pdf", "a.pdf", [1]);

        var message = vm.BuildChatMessage("", attachment);

        Assert.That(message.Text, Is.EqualTo(vm.Strings.AnalyzePdfPrompt));
    }

    [Test]
    public void BuildChatMessage_TextDocument_InlinesContentAndKeepsUserText()
    {
        var vm = Create();
        var attachment = new ChatAttachment("p", "text/plain", "notes.txt", [1], "file body");

        var message = vm.BuildChatMessage("summarize", attachment);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(message.Contents, Has.Count.EqualTo(1));
            Assert.That(message.Text, Does.StartWith("summarize"));
            Assert.That(message.Text, Does.Contain("notes.txt"));
            Assert.That(message.Text, Does.Contain("file body"));
            Assert.That(message.Text, Does.EndWith(vm.Strings.DocumentContentFooter));
        }
    }

    [Test]
    public void BuildTitle_Empty_ReturnsDefaultTitle()
    {
        var vm = Create();

        Assert.That(vm.BuildTitle("  "), Is.EqualTo(vm.Strings.DefaultConversationTitle));
    }

    [Test]
    public void BuildTitle_LongText_TruncatesToMaxLength()
    {
        var vm = Create(new ChatViewOptions { MaxTitleLength = 5 });

        Assert.That(vm.BuildTitle("abcdefghij"), Is.EqualTo("abcde..."));
    }

    [Test]
    public void BuildTitle_ShortText_ReturnsUnchanged()
    {
        Assert.That(Create().BuildTitle("short"), Is.EqualTo("short"));
    }
}
