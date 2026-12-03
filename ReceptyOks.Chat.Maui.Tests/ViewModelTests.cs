using ReceptyOks.Chat.Maui.ViewModels;

namespace ReceptyOks.Chat.Maui.Tests;

[TestFixture]
public class ChatMessageViewModelTests
{
    [Test]
    public void Constructor_UserMessage_SetsFlags()
    {
        var vm = new ChatMessageViewModel("hi", isUser: true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(vm.Content, Is.EqualTo("hi"));
            Assert.That(vm.IsUser, Is.True);
            Assert.That(vm.IsAssistant, Is.False);
            Assert.That(vm.HasAttachment, Is.False);
        }
    }

    [Test]
    public void HasImageAttachment_ImageMediaType_ReturnsTrue()
    {
        var vm = new ChatMessageViewModel("", true) { AttachmentPath = "x.png", AttachmentMediaType = "image/png" };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(vm.HasImageAttachment, Is.True);
            Assert.That(vm.HasPdfAttachment, Is.False);
            Assert.That(vm.HasDocumentAttachment, Is.False);
        };
    }

    [Test]
    public void HasPdfAttachment_PdfMediaType_ReturnsTrue()
    {
        var vm = new ChatMessageViewModel("", true) { AttachmentPath = "x.pdf", AttachmentMediaType = "application/pdf" };

        Assert.That(vm.HasPdfAttachment, Is.True);
    }

    [Test]
    public void HasDocumentAttachment_TextMediaType_ReturnsTrue()
    {
        var vm = new ChatMessageViewModel("", true) { AttachmentPath = "x.txt", AttachmentMediaType = "text/plain" };

        Assert.That(vm.HasDocumentAttachment, Is.True);
    }

    [Test]
    public void Content_Changed_RaisesPropertyChanged()
    {
        var vm = new ChatMessageViewModel("a", false);
        string? raised = null;
        vm.PropertyChanged += (_, e) => raised = e.PropertyName;

        vm.Content = "b";

        Assert.That(raised, Is.EqualTo(nameof(ChatMessageViewModel.Content)));
    }
}

[TestFixture]
public class ConversationHistoryItemViewModelTests
{
    [Test]
    public void FormattedDate_UsesLocalTime_ContainsYear()
    {
        var item = new ConversationHistoryItemViewModel("1", "t", new DateTimeOffset(2024, 5, 6, 7, 8, 0, TimeSpan.Zero));

        Assert.That(item.FormattedDate, Does.Contain("2024"));
    }
}

[TestFixture]
public class ChatViewOptionsTests
{
    [Test]
    public void Defaults_AreSensible()
    {
        var options = new ChatViewOptions();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(options.Route, Is.EqualTo("chat"));
            Assert.That(options.SendTimeout, Is.EqualTo(TimeSpan.FromMinutes(3)));
            Assert.That(options.EnableAttachments, Is.True);
            Assert.That(options.EnableCamera, Is.True);
            Assert.That(options.ShowConversationHistory, Is.True);
            Assert.That(options.AvatarImage, Is.Null);
            Assert.That(options.IconFontFamily, Is.EqualTo("MaterialSymbolsOutlined"));
            Assert.That(options.MaxTitleLength, Is.EqualTo(50));
            Assert.That(options.Strings, Is.Not.Null);
        };
    }

    [Test]
    public void Strings_Default_IsEnglish()
    {
        var options = new ChatViewOptions();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(options.Strings.HeaderTitle, Is.EqualTo("Assistant"));
            Assert.That(options.Strings.Cancel, Is.EqualTo("Cancel"));
        }
    }

    [Test]
    public void Strings_Polish_ReturnsPolishTexts()
    {
        var strings = ChatStrings.Polish();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(strings.HeaderTitle, Is.EqualTo("Asystent"));
            Assert.That(strings.Cancel, Is.EqualTo("Anuluj"));
        }
    }

    [Test]
    public void Strings_PolishPreset_OverridesEveryProperty()
    {
        var english = ChatStrings.English();
        var polish = ChatStrings.Polish();
        var unchanged = typeof(ChatStrings).GetProperties()
            .Where(p => p.PropertyType == typeof(string))
            .Where(p => Equals(p.GetValue(english), p.GetValue(polish)))
            .Select(p => p.Name)
            .ToList();

        Assert.That(unchanged, Is.Empty);
    }

    [TestCaseSource(nameof(StringSets))]
    public void Strings_AllValues_AreNonEmpty(string name, ChatStrings strings)
    {
        var empty = typeof(ChatStrings).GetProperties()
            .Where(p => p.PropertyType == typeof(string))
            .Where(p => string.IsNullOrWhiteSpace((string?)p.GetValue(strings)))
            .Select(p => p.Name)
            .ToList();

        Assert.That(empty, Is.Empty, name);
    }

    private static IEnumerable<TestCaseData> StringSets()
    {
        yield return new TestCaseData("English", ChatStrings.English());
        yield return new TestCaseData("Polish", ChatStrings.Polish());
    }
}
