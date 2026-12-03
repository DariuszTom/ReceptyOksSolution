# ReceptyOks.Chat.Maui

A drop-in AI chat page for .NET MAUI (Android, Windows): streaming Markdown responses, image / PDF / document attachments, conversation history with save & restore, light/dark theme, MVVM (CommunityToolkit.Mvvm).

The package is UI-only. You plug in the AI backend by implementing two small interfaces.

## Install

```powershell
dotnet add package ReceptyOks.Chat.Maui
```

## Host requirements

The page uses CommunityToolkit.Maui, UraniumUI (Material) and Material Symbols icons. In `MauiProgram`:

```csharp
builder
	.UseMauiApp<App>()
	.UseMauiCommunityToolkit()
	.UseUraniumUI()
	.UseUraniumUIMaterial()
	.ConfigureFonts(fonts =>
	{
		// Any Material Symbols Outlined font; the alias must match ChatViewOptions.IconFontFamily
		fonts.AddFont("MaterialSymbolsOutlined.ttf", "MaterialSymbolsOutlined");
	})
	.UseChatView(options =>
	{
		options.Route = "chat";                 // global Shell route (null when hosted via ShellContent)
		options.AvatarImage = "bot.png";        // optional MauiImage from the host app
		options.Strings = ChatStrings.Polish();  // English is the default; Polish is built in
		options.Strings.EmptySubtitle = "Zapytaj mnie o cokolwiek";
	});
```

## Implement the backend

```csharp
public sealed class MyAgentFactory : IChatAgentFactory
{
	public Task<IChatAgent> CreateAgentAsync(CancellationToken ct = default) => ...;
}

public sealed class MyConversationStore : IChatConversationStore { ... }

builder.Services.AddSingleton<IChatAgentFactory, MyAgentFactory>();
builder.Services.AddSingleton<IChatConversationStore, MyConversationStore>();
```

`IChatAgent` receives `Microsoft.Extensions.AI.ChatMessage` instances (text, or text + `DataContent` for images/PDFs) and streams the reply through a callback. It also serializes / restores conversation threads and exposes the history for display.

## Show the page

Via Shell:

```xml
<ShellContent Route="chat" ContentTemplate="{DataTemplate chat:ChatPage}"
			  xmlns:chat="clr-namespace:ReceptyOks.Chat.Maui.Views;assembly=ReceptyOks.Chat.Maui" />
```

or `await Shell.Current.GoToAsync("chat");`, or resolve `ChatPage` from DI.

## Customization

| What | How |
|------|-----|
| Texts | `options.Strings.*` — English by default; `ChatStrings.Polish()` / `ChatStrings.English()` presets, override any property afterwards |
| Features | `EnableAttachments`, `EnableCamera`, `ShowConversationHistory` |
| Timeout | `SendTimeout` (default 3 min) |
| Colors / styles | Define any `Chat*` key (`ChatPrimary`, `ChatGray100`…`ChatGray900`, `ChatGray400Brush`, `ChatDarkBackgroundBrush`, `ChatActionButton`, `ChatActionButtonDanger`) in `Application.Resources`; package defaults are used only when the host does not define the key. Overriding a single palette color (e.g. `ChatGray100`) also cascades into the derived brush/styles unless you override those explicitly. |
| Attachments | Replace `IChatAttachmentProvider` before calling `UseChatView` (`TryAdd` semantics). |
| Dialogs / links | Replace `IChatDialogService`. |

## Permissions

Camera / gallery / file access require the usual platform permissions (`CAMERA`, `READ_MEDIA_IMAGES` on Android, etc.).

## License

MIT
