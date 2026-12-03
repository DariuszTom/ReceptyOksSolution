using Microsoft.Extensions.DependencyInjection.Extensions;
using ReceptyOks.Chat.Maui.Abstractions;
using ReceptyOks.Chat.Maui.Controls;
using ReceptyOks.Chat.Maui.Services;
using ReceptyOks.Chat.Maui.Views;

namespace ReceptyOks.Chat.Maui;

public static class ChatViewExtensions
{
    /// <summary>
    /// Registers the chat page, its view model, default services and Shell route.
    /// The host must additionally register <see cref="IChatAgentFactory"/> and <see cref="IChatConversationStore"/>,
    /// call <c>UseMauiCommunityToolkit()</c>, <c>UseUraniumUI()</c>, <c>UseUraniumUIMaterial()</c>
    /// and register a Material Symbols Outlined font under <see cref="ChatViewOptions.IconFontFamily"/>.
    /// </summary>
    public static MauiAppBuilder UseChatView(this MauiAppBuilder builder, Action<ChatViewOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new ChatViewOptions();
        configure?.Invoke(options);

        builder.Services.AddChatView(options);

        BorderlessEditor.ConfigureHandler();
        if (!string.IsNullOrWhiteSpace(options.Route))
        {
            Routing.RegisterRoute(options.Route, typeof(ChatPage));
        }

        return builder;
    }

    /// <summary>
    /// Registers chat services only (no handler/route setup). Useful for tests or custom hosting.
    /// </summary>
    public static IServiceCollection AddChatView(this IServiceCollection services, ChatViewOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        services.TryAddSingleton(options);
        services.TryAddSingleton<IChatAttachmentProvider, AttachmentService>();
        services.TryAddSingleton<IChatDialogService, MauiChatDialogService>();
        // ChatBotViewModel is IDisposable; it is intentionally not registered so the root container
        // does not retain instances. ChatPage creates and disposes it via ActivatorUtilities.
        services.AddTransient<ChatPage>();

        return services;
    }
}
