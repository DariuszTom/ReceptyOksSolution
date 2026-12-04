# Plan: Extract the MAUI chat view into a NuGet package

Goal: ship `ChatBotPage` + `ChatBotViewModel` and the chat abstractions as **one** reusable .NET MAUI NuGet package,
and have ReceptyOks consume it like any other app.

> Assumption: working package ID `ReceptyOks.Chat.Maui` (rename to e.g. `DariuszTom.Chat.Maui` before first public publish —
> nuget.org IDs are permanent).

---

## Phase 0 – Decisions (½ day)

| Decision | Choice |
|---|---|
| Package count | 1 (`ReceptyOks.Chat.Maui`, `mauilib`) |
| Target frameworks | `net11.0-android;net11.0-windows10.0.19041.0` (add iOS/MacCatalyst later) |
| Dependency on `ReceptyOks.Shared` | **None** – the package must be self-contained |
| Agent abstraction | New minimal `IChatAgent` in the package; app adapts `IAiAgent` to it |
| Logging | `Microsoft.Extensions.Logging.ILogger<T>` (no Serilog in the package) |
| Strings | `.resx` (default Polish, `en` optional) |
| Theming | Package `ChatResources.xaml` with `Chat*` keys, overridable by the host app |
| Versioning | SemVer, start at `1.0.0-preview.1` |

`IChatAgent` (package):
```csharp
public interface IChatAgent
{
	string? ConversationId { get; }
	Task<string> ChatStreamAsync(ChatMessage message, Action<string> onChunk, CancellationToken ct = default);
	Task<string> SaveConversationAsync(CancellationToken ct = default);
	Task LoadConversationAsync(string serialized, string conversationId, CancellationToken ct = default);
	IReadOnlyList<ChatHistoryEntry> GetHistory(string serialized); // replaces direct ConversationHistoryParser use
	void ClearHistory();
}
```

---

## Phase 1 – Create the project (½ day)

1. `dotnet new mauilib -n ReceptyOks.Chat.Maui -o ReceptyOks.Chat.Maui` and add it to the solution.
2. csproj essentials:
   - `UseMaui`, `SingleProject`, `Nullable`, `ImplicitUsings`, TFMs from Phase 0.
   - `PackageId`, `Version`, `Authors`, `Description`, `PackageTags`, `PackageLicenseExpression`, `PackageReadmeFile`, `RepositoryUrl`.
   - `IsPackable=true`, `GenerateDocumentationFile=true`, `IncludeSymbols=true`, `SymbolPackageFormat=snupkg`, SourceLink (`Microsoft.SourceLink.GitHub`), `ContinuousIntegrationBuild` in CI.
3. PackageReferences: `CommunityToolkit.Mvvm`, `CommunityToolkit.Maui`, `UraniumUI.Material`, `UraniumUI.Icons.MaterialSymbols`,
   `Indiko.Maui.Controls.Markdown`, `Microsoft.Extensions.AI.Abstractions`, `Microsoft.Extensions.Logging.Abstractions`.
   Keep versions aligned with the app (check `Directory.Build.props`).
4. Acceptance: empty project builds for both TFMs.

## Phase 2 – Contracts (½ day)

Move from `ReceptyOks.Shared/AI/Chat` → `ReceptyOks.Chat.Maui/Abstractions` (namespace `ReceptyOks.Chat.Maui`):
- `IChatConversationStore`, `ChatConversation`
- `IChatAttachmentProvider`, `ChatAttachment`
- `IChatAgentFactory` → change return type to `Task<IChatAgent>`
- New: `IChatAgent`, `ChatHistoryEntry` (role, text, attachments).

Before deleting from Shared, confirm with Find All References that API / HomeSeeker don't use them (analysis says only the MAUI app does).
`IAiAgent`, `AiAgent`, `AnthropicAgent`, `ConversationHistoryParser` **stay** in Shared.

## Phase 3 – View models (1 day)

1. Move `ChatBotViewModel` and its nested `ChatMessageViewModel`, `ConversationHistoryItemViewModel` (split into own files).
2. Replace `Serilog.ILogger` with `ILogger<ChatBotViewModel>`.
3. Replace `_agent` type `IAiAgent` → `IChatAgent`; replace `ConversationHistoryParser.Parse(...)` (line ~538) with `_agent.GetHistory(...)`.
4. Abstract UI side effects that are hard to test:
   - action sheet (lines ~310–341) and link opening (~297) → small `IChatDialogService` with a default MAUI implementation (`Shell.Current`/`Launcher`).
5. Move hardcoded Polish texts to `Resources/Strings/ChatStrings.resx`.
6. Keep `MainThread` usage (it's MAUI-only package), but isolate via `IDispatcher` if tests need it.

## Phase 4 – UI (1–2 days, biggest risk)

1. Move `ChatBotPage.xaml(.cs)` → `Views/ChatPage.xaml`; keep `x:DataType` compiled bindings.
2. Move `Controls/BorderlessEditor` (+ platform handlers) into the package.
3. Create `Resources/ChatResources.xaml` with all ~68 resources the page uses, renamed with a `Chat` prefix
   (`ChatPrimaryColor`, `ChatBubbleUserBackground`, `ChatBubbleBotBackground`, `ChatInputStyle`…).
   Use `DynamicResource` for colors so the host can override them; no hardcoded colors in XAML/C#.
4. Merge `ChatResources.xaml` automatically from `UseChatView()` (add to `Application.Current.Resources.MergedDictionaries` if keys are missing) or document that the app merges it in `App.xaml`.
5. Acceptance: page renders in a blank sample app with no ReceptyOks resources.

## Phase 5 – DI entry point (½ day)

```csharp
public static MauiAppBuilder UseChatView(this MauiAppBuilder builder, Action<ChatViewOptions>? configure = null)
```
- Registers `ChatPage`, `ChatBotViewModel` (transient), `AttachmentService` as default `IChatAttachmentProvider` (`TryAddSingleton`), `IChatDialogService`.
- Registers Shell route `ChatViewOptions.Route` (default `"chat"`).
- `ChatViewOptions`: `Route`, `Title`, `EnableAttachments`, `EnableCamera`, `MaxAttachmentSizeBytes`, `ShowConversationHistory`.
- Fails fast (clear exception) when `IChatAgentFactory` / `IChatConversationStore` are not registered.
- Also move `AttachmentService` (FilePicker/MediaPicker/FileSystem) here, switch to `ILogger<AttachmentService>`.

## Phase 6 – Rewire ReceptyOks (1 day)

1. Add `ProjectReference` to `ReceptyOks.Chat.Maui` (switch to `PackageReference` in Phase 8).
2. New `Services/AiAgentChatAdapter : IChatAgent` wrapping `IAiAgent` (uses `ConversationHistoryParser` inside `GetHistory`).
3. `ReceptyOksChatAgentFactory` implements the package `IChatAgentFactory`, returns the adapter.
4. `LocalChatConversationStore` implements the package `IChatConversationStore` (stays in the app – sqlite).
5. `MauiProgram`: `builder.UseChatView(o => o.Route = "ChatBotPage")` + register factory & store.
6. Remove old registrations: `ApplicationServiceExtensions.cs` (line ~72), `ViewModelServiceExtensions.cs`, `ViewServiceExtensions.cs`, route in `AppShell.xaml`.
7. In `App.xaml` / `Colors.xaml` map `Chat*` keys to existing app colors so the look is unchanged.
8. Delete moved files from the app and Shared.

## Phase 7 – Tests (1 day)

- New `ReceptyOks.Chat.Maui.Tests` (NUnit + Moq, `Assert.That`, `Method_Scenario_ExpectedResult`):
  - move `AttachmentServiceTests`;
  - `ChatBotViewModel` tests with mocked `IChatAgentFactory`, `IChatAgent`, `IChatConversationStore`, `IChatDialogService`
	(send message, streaming chunks, load/save conversation, delete, attachments).
  - `UseChatView` registration tests (missing dependency → exception).
- In `ReceptyOks_UnitTests`: `AiAgentChatAdapterTests`; `ConversationHistoryParserTests` stay.
- Add new test project to `dotnet.yml`.

## Phase 8 – Pack & verify locally (½ day)

```powershell
dotnet pack ReceptyOks.Chat.Maui -c Release -o .\artifacts
```
- Add `nuget.config` with a local source `./artifacts` (or `%USERPROFILE%\.nuget\local`).
- Create a blank `dotnet new maui` sample, reference the package, register a fake `IChatAgentFactory` + in-memory store → verify it works on Windows and Android.
- Optionally switch ReceptyOks from `ProjectReference` to `PackageReference`.

## Phase 9 – Publish & docs (½ day)

- `README.md` in the package (install, `UseChatView`, required interfaces, theming keys, required permissions).
- `CHANGELOG.md`.
- `.github/workflows/chat-package.yml`: on tag `chat-v*` → restore, build, test, `dotnet pack`, `dotnet nuget push` to nuget.org
  (`NUGET_API_KEY` secret) or GitHub Packages (`GITHUB_TOKEN`).

---

## File inventory

| File | Action |
|---|---|
| `ReceptyOks/ViewModels/ChatBotViewModel.cs` | Move → package (split nested VMs) |
| `ReceptyOks/Views/ChatBotPage.xaml(.cs)` | Move → package as `ChatPage` |
| `ReceptyOks/Controls/BorderlessEditor*` | Move → package |
| `ReceptyOks/Services/AttachmentService.cs` | Move → package (ILogger<T>) |
| `ReceptyOks.Shared/AI/Chat/IChatAgentFactory.cs` | Move → package, returns `IChatAgent` |
| `ReceptyOks.Shared/AI/Chat/IChatConversationStore.cs` | Move → package |
| `ReceptyOks.Shared/AI/Chat/IChatAttachmentProvider.cs` | Move → package |
| `ReceptyOks.Shared/AI/IAiAgent.cs`, `AiAgent.cs`, `ConversationHistoryParser.cs` | Keep |
| `ReceptyOks/Services/ReceptyOksChatAgentFactory.cs` | Keep, adapt to new interface |
| `ReceptyOks/Services/LocalChatConversationStore.cs` | Keep |
| `ReceptyOks/Services/AiAgentChatAdapter.cs` | **New** (app) |
| `IChatAgent`, `ChatHistoryEntry`, `IChatDialogService`, `ChatViewOptions`, `ChatViewExtensions`, `ChatResources.xaml`, `ChatStrings.resx` | **New** (package) |
| `ReceptyOks_UnitTests/Services/AttachmentServiceTests.cs` | Move → `ReceptyOks.Chat.Maui.Tests` |

## Risks

- **Resource coupling** (~68 `StaticResource` keys) – mitigated by `ChatResources.xaml` + host overrides.
- **Shell routes** – package registers its route; app must not register the same route twice.
- **Permissions** – camera / media / storage must be declared by the host (`AndroidManifest.xml`, `Package.appxmanifest`); document in README.
- **Third-party versions** – UraniumUI / Indiko versions in the package become constraints for host apps; keep minimal versions.
- **Package handlers** – `UseMauiCommunityToolkit()`, `UseUraniumUI()` must be called by the host or inside `UseChatView()` (decide once, document).

## Acceptance criteria

- `ReceptyOks.Chat.Maui` has no reference to `ReceptyOks.Shared`, Serilog, or app resources.
- `dotnet pack` produces `.nupkg` + `.snupkg`.
- Blank MAUI sample app shows a working chat with only `UseChatView()` + two registrations.
- ReceptyOks chat looks and behaves as before; all tests green in CI.
