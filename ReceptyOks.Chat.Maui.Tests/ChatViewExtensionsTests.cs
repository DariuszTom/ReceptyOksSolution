using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReceptyOks.Chat.Maui.Abstractions;
using ReceptyOks.Chat.Maui.Services;
using ReceptyOks.Chat.Maui.ViewModels;
using ReceptyOks.Chat.Maui.Views;

namespace ReceptyOks.Chat.Maui.Tests;

[TestFixture]
public class ChatViewExtensionsTests
{
    [Test]
    public void AddChatView_RegistersDefaults()
    {
        var services = new ServiceCollection();
        var options = new ChatViewOptions();

        services.AddChatView(options);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(services, Has.Some.Matches<ServiceDescriptor>(d => d.ServiceType == typeof(ChatViewOptions) && ReferenceEquals(d.ImplementationInstance, options)));
            Assert.That(services, Has.Some.Matches<ServiceDescriptor>(d => d.ServiceType == typeof(IChatAttachmentProvider) && d.ImplementationType == typeof(AttachmentService)));
            Assert.That(services, Has.Some.Matches<ServiceDescriptor>(d => d.ServiceType == typeof(IChatDialogService) && d.ImplementationType == typeof(MauiChatDialogService)));
            Assert.That(services, Has.None.Matches<ServiceDescriptor>(d => d.ServiceType == typeof(ChatBotViewModel)), "disposable view model must not be retained by the root container");
            Assert.That(services, Has.Some.Matches<ServiceDescriptor>(d => d.ServiceType == typeof(ChatPage) && d.Lifetime == ServiceLifetime.Transient));
        }
    }

    [Test]
    public void AddChatView_HostOverridesAttachmentProvider_IsNotReplaced()
    {
        var services = new ServiceCollection();
        var custom = Moq.Mock.Of<IChatAttachmentProvider>();
        services.AddSingleton(custom);

        services.AddChatView(new ChatViewOptions());

        Assert.That(services.Count(d => d.ServiceType == typeof(IChatAttachmentProvider)), Is.EqualTo(1));
    }

    [Test]
    public void AddChatView_WithLogging_ResolvesAttachmentProvider()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddChatView(new ChatViewOptions());

        using var provider = services.BuildServiceProvider();

        Assert.That(provider.GetRequiredService<IChatAttachmentProvider>(), Is.TypeOf<AttachmentService>());
    }

    [Test]
    public void AddChatView_NullServices_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ChatViewExtensions.AddChatView(null!, new ChatViewOptions()));
    }
}
