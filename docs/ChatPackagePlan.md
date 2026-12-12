# MAUI chat package – plan & status

Goal: ship the chat page, view model and abstractions as **one** reusable .NET MAUI NuGet package (`ReceptyOks.Chat.Maui`)
and have ReceptyOks consume it like any other app.

**Status (2026‑12‑12): extraction complete and merged to `master` (PR #35). Remaining: first publish to nuget.org and
post‑publish follow‑ups (see [Remaining work](#remaining-work)).**

Legend: ✅ done · 🔄 in progress · ⬜ not started

---

## Decisions (final)

| Decision | Choice |
|---|---|
| Package count | 1 (`ReceptyOks.Chat.Maui`, `mauilib`) |
| Target frameworks | `net11.0-android;net11.0-windows10.0.19041.0` (iOS/MacCatalyst later) |
| Dependency on `ReceptyOks.Shared` | None – the package is self-contained |
| Agent abstraction | `IChatAgent` + `IChatAgentFactory` in the package; the app adapts `IAiAgent` via `AiAgentChatAdapter` |
| Logging | `ILogger<T>` (no Serilog in the package) |
| Strings | `ChatStrings` POCO on `ChatViewOptions`; **English default**, built-in `ChatStrings.Polish()` preset used by ReceptyOks |
| Theming | Palette in `ChatResources.xaml` (`Chat*` keys); derived brush/styles built in `ChatTheme.cs` from the *effective* palette so host overrides cascade |
| View-model lifetime | `ChatBotViewModel` is `IDisposable`, **not** registered in DI; `ChatPage` creates it via `ActivatorUtilities` and disposes it when popped |
| Versioning | SemVer, `1.0.0-preview.1` first |
| Publishing | nuget.org via **Trusted Publishing** (OIDC, `NuGet/login@v1`) from `chat-package.yml` on tags `chat-v*`; no API key |

---

## Phases

### ✅ Phase 0 – Decisions
See table above. Only deviation from the original plan: strings are English-by-default (not `.resx` Polish) with a Polish preset.

### ✅ Phase 1 – Project
`ReceptyOks.Chat.Maui` created with package metadata (`PackageId`, `Version`, MIT, README, icon, SourceLink, `snupkg`, deterministic CI build).

### ✅ Phase 2 – Contracts
`IChatAgent`, `IChatAgentFactory`, `IChatConversationStore`, `IChatAttachmentProvider`, `IChatDialogService`,
`ChatConversation`, `ChatAttachment`, `ChatHistoryEntry` live in `ReceptyOks.Chat.Maui.Abstractions`. Removed from `ReceptyOks.Shared`.

### ✅ Phase 3 – View models
`ChatBotViewModel`, `ChatMessageViewModel`, `ConversationHistoryItemViewModel` moved and split; `ILogger<T>`; `IChatDialogService`
abstracts action sheets / alerts / link opening. Hardening done after review:
- concurrent `InitializeAsync` calls share one in-flight task; failed init is retryable;
- `Dispose()` coordinates with pending initialization (late agent is disposed, not leaked);
- all UI state changes marshalled to the main thread; timeout reported separately from user cancel;
- Clear / Save / New commands disabled while streaming.

### ✅ Phase 4 – UI
`Views/ChatPage.xaml` (compiled bindings), `Controls/BorderlessEditor` + handlers, `Resources/ChatResources.xaml` + `ChatTheme.cs`.
Accessibility uses `SemanticProperties.Description`. Host can override any `Chat*` key in `Application.Resources`.

### ✅ Phase 5 – DI entry point
`builder.UseChatView(o => …)` registers `ChatPage`, default `AttachmentService`, `MauiChatDialogService`, options and the Shell route.
Host must register `IChatAgentFactory` + `IChatConversationStore`, call `UseMauiCommunityToolkit()`, `UseUraniumUI()`,
`UseUraniumUIMaterial()` and register a Material Symbols font under `ChatViewOptions.IconFontFamily`.

### ✅ Phase 6 – Rewire ReceptyOks
`ProjectReference` to the package; `AiAgentChatAdapter`, `ReceptyOksChatAgentFactory`, `LocalChatConversationStore` in the app;
`UseChatView` with `ChatStrings.Polish()`; old registrations/route removed; `ChatPage` hosted from `AppShell.xaml` via `DataTemplate`.

### ✅ Phase 7 – Tests
`ReceptyOks.Chat.Maui.Tests` (NUnit + Moq, 76 tests): `AttachmentService`, `ChatBotViewModel` (init/dispose/send/history/attachments),
`ChatViewExtensions` registrations, `ChatStrings`. Added to CI.

### ✅ Phase 8 – Pack & verify locally
`dotnet pack` produces `.nupkg` + `.snupkg` with README and icon; Android package build and Windows app build verified.

### 🔄 Phase 9 – Publish & docs
- ✅ `README.md`, `CHANGELOG.md`, package icon.
- ✅ `.github/workflows/chat-package.yml`: test → pack → upload artifact → (on `chat-v*` tag) OIDC login → `dotnet nuget push` → GitHub release.
- ⬜ nuget.org Trusted Publishing policy: owner `dktomczak`, repo `DariuszTom/ReceptyOksSolution`, workflow `chat-package.yml`, glob `ReceptyOks.Chat.Maui*`.
- ⬜ GitHub secret `NUGET_USER` = nuget.org profile name.
- ⬜ `git tag chat-v1.0.0-preview.1 && git push origin chat-v1.0.0-preview.1`.

---

## Remaining work

| # | Item | Notes |
|---|---|---|
| 1 | Publish `1.0.0-preview.1` | Policy + secret + tag (Phase 9 checklist above) |
| 2 | Switch ReceptyOks to `PackageReference` | Proves the package is self-contained; keep `ProjectReference` only in a local/dev configuration if needed |
| 3 | Consume-it-yourself test | Blank `dotnet new maui` app following README only; fix doc gaps |
| 4 | Analyzer clean-up | `MVVMTK0045` → partial properties; `CsWinRT1032` in `AttachmentService.cs` → concrete array types |
| 5 | More TFMs | `net11.0-ios`, `net11.0-maccatalyst` |
| 6 | Sample app | `samples/` in repo, linked from README |
| 7 | `1.0.0` stable | After abstractions survive one consumer upgrade without breaking changes |

---

## Risks (current view)

- **Third-party versions** – UraniumUI / Indiko / CommunityToolkit versions in the package are constraints for hosts; keep lower bounds minimal.
- **Permissions** – camera / media / storage must be declared by the host; documented in README.
- **Host handler setup** – `UseMauiCommunityToolkit()` / `UseUraniumUI()` are the host's responsibility (documented); forgetting them fails at runtime, not compile time.
- **Package ID** – `ReceptyOks.Chat.Maui` becomes permanent on first nuget.org push; rename now if a neutral ID is preferred.

## Acceptance criteria

- ✅ No reference to `ReceptyOks.Shared`, Serilog or app resources.
- ✅ `dotnet pack` produces `.nupkg` + `.snupkg`.
- ✅ ReceptyOks chat looks and behaves as before; CI green.
- ⬜ Blank MAUI sample app shows a working chat with only `UseChatView()` + two registrations (pending item 3).