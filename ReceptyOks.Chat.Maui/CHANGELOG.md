# Changelog

## 1.0.0-preview.1

- Initial extraction of the chat view from the ReceptyOks app.
- `ChatPage` + `ChatBotViewModel` with streaming Markdown replies, attachments (image, PDF, text documents), conversation history.
- Abstractions: `IChatAgent`, `IChatAgentFactory`, `IChatConversationStore`, `IChatAttachmentProvider`, `IChatDialogService`.
- `UseChatView(options)` registration with `ChatViewOptions` / `ChatStrings`.
- English UI texts by default; built-in Polish preset via `ChatStrings.Polish()`.
- Themeable `Chat*` resource keys overridable from `Application.Resources`.
- `ChatBotViewModel` is `IDisposable`, de-duplicates concurrent `InitializeAsync` calls, marshals all UI state changes to the main thread and reports timeouts separately from user cancellation (`ChatStrings.TimedOut` / `SendTimedOut`).
- Clear / Save / New conversation commands are disabled while a reply is streaming; Save additionally requires at least one message.
- `MauiChatDialogService` resolves the current Shell page (falls back to the window root) so alerts are shown on the visible page.
- Package icon (`icon.png`, rendered from `icon.svg`).
