# ReceptyOks Solution

[![.NET](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/dotnet.yml/badge.svg)](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/dotnet.yml)
[![CodeQL](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/codeql.yml/badge.svg)](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/codeql.yml)
[![Docker Build](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/docker-build.yml/badge.svg)](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/docker-build.yml)
[![Android Release](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/android-release.yml/badge.svg)](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/android-release.yml)
[![Secrets Scan](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/secrets-scan.yml/badge.svg)](https://github.com/DariuszTom/ReceptyOksSolution/actions/workflows/secrets-scan.yml)

A cross-platform recipe management application built with **.NET 11**, **.NET MAUI** and **.NET Aspire**.

## 📋 Overview

ReceptyOks is a recipe management solution that allows users to create, organize and sync recipes across devices. The application features:

- Cross-platform mobile/desktop client (Android, Windows) with Blazor Hybrid pages
- Minimal API backend with SQL Server (Azure SQL in production) and EF Core migrations
- Offline-first architecture with periodic bidirectional sync
- OCR support for extracting text from recipe images
- Rich text editing for recipe instructions
- AI chatbot with function calling (recipes, shopping list, HomeSeeker, web browsing) built on Microsoft Agent Framework
- AI requests routed through a backend reverse proxy - the Anthropic API key never reaches the device
- Random recipe generator with advanced filtering
- Weekly meal planning and ingredient scaling for different baking forms
- Shopping list management with AI-powered generation and reminders
- **HomeSeeker** - real-estate scanner that scrapes Polish property portals, scores listings with AI and shows them on a map
- Biometric authentication, speech-to-text input and in-app update checks

![App Demo](https://github.com/DariuszTom/ReceptyOksSolution/blob/master/UsagePresentation4.gif)

## 🏗️ Solution Architecture

```
ReceptyOksSolution/
├── ReceptyOks/                          # .NET MAUI client application
├── ReceptyOks.Api/                      # ASP.NET Core Minimal API (+ Azure Bicep in .azure/)
├── ReceptyOks.Shared/                   # Shared models, DTOs, API routes, AI abstractions
├── ReceptyOks.BlazorComponents/         # Razor components library (MudBlazor, ApexCharts)
├── HomeSeeker/                          # Property-scraping and evaluation library
├── ReceptyOks_UnitTests/                # Unit tests (NUnit + Moq)
├── ReceptyOks.Api.IntegrationTests/     # API integration tests (NUnit + WebApplicationFactory)
├── ReceptyOksSolution.AppHost/          # .NET Aspire orchestration host
├── ReceptyOksSolution.ServiceDefaults/  # Aspire service defaults (OpenTelemetry, resilience, health)
├── docs/                                # Additional documentation
└── scripts/                             # Helper scripts (e.g. production database import)
```

### Projects

| Project | Description | Target Framework |
|---------|-------------|------------------|
| **ReceptyOks** | .NET MAUI cross-platform client | net11.0-android, net11.0-windows10.0.19041.0 |
| **ReceptyOks.Api** | ASP.NET Core Minimal API backend | net11.0 |
| **ReceptyOks.Shared** | Shared models, DTOs, `ApiRoutes` and AI components | net11.0 |
| **ReceptyOks.BlazorComponents** | Razor components with MudBlazor and ApexCharts | net11.0 |
| **HomeSeeker** | Property portal scrapers, AI listing evaluation, scan reports | net11.0 |
| **ReceptyOks_UnitTests** | Unit tests with NUnit and Moq | net11.0-windows10.0.19041 |
| **ReceptyOks.Api.IntegrationTests** | API integration tests | net11.0 |
| **ReceptyOksSolution.AppHost** | Aspire application host (SQL Server container, API, MAUI client) | net11.0 |
| **ReceptyOksSolution.ServiceDefaults** | Common service configuration with OpenTelemetry | net11.0 |

The chat UI lives in a separate repository - [ReceptyOks.Chat.Maui](https://github.com/DariuszTom/ReceptyOks.Chat.Maui) - and is consumed as the [ReceptyOks.Chat.Maui](https://www.nuget.org/packages/ReceptyOks.Chat.Maui) NuGet package (see `docs/ChatPackage.md`).

## 🚀 Getting Started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) (pinned in `global.json`, `rollForward: latestFeature`)
- [.NET MAUI workload](https://learn.microsoft.com/dotnet/maui/get-started/installation) (`dotnet workload install maui`)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) or Podman (SQL Server container used by Aspire)
- Visual Studio 2026 or VS Code with C# Dev Kit / .NET MAUI extension

### Installation

1. Clone the repository:
   ```bash
   git clone https://github.com/DariuszTom/ReceptyOksSolution.git
   cd ReceptyOksSolution
   ```

2. Restore dependencies:
   ```bash
   dotnet restore
   ```

3. Configure API secrets (user-secrets or environment variables, never `appsettings.json`). `PasswordHash` and `SecretKey` must be Base64 or hex:
   ```bash
   cd ReceptyOks.Api
   dotnet user-secrets init
   dotnet user-secrets set "Jwt:Key" "<at least 32 characters>"
   dotnet user-secrets set "PasswordHash" "<password hash>"
   dotnet user-secrets set "SecretKey" "<api key>"
   dotnet user-secrets set "Token" "<anthropic api key>"   # optional, required for AI features
   ```

4. Run the application using the Aspire AppHost:
   ```bash
   dotnet run --project ReceptyOksSolution.AppHost
   ```

   This starts the SQL Server container, the API (after the database is ready) and the MAUI Windows client.

### Running Individual Projects

**API only** (requires a reachable SQL Server and `ConnectionStrings:receptyoksdb`):
```bash
dotnet run --project ReceptyOks.Api
```

**MAUI client (Android):**
```bash
dotnet build ReceptyOks -f net11.0-android
```

**MAUI client (Windows):**
```bash
dotnet build ReceptyOks -f net11.0-windows10.0.19041.0
```

## 📱 MAUI Client Features

- **Recipes**: Create, edit, view, search and delete recipes; organize them into categories
- **Ingredients Calculation**: Scale recipe ingredients for different baking forms
- **Meal Plan**: Weekly meal planning
- **Shopping List**: Manual and AI-generated items, bulk operations and periodic reminders
- **Random Recipe**: Find recipes by category and ingredients with advanced filtering
- **AI ChatBot**: Conversational assistant (Anthropic Claude via the backend proxy) with agent tools for recipes, shopping list, HomeSeeker and web browsing; conversations are stored locally
- **HomeSeeker**: Search profile editing, scored listings, map view (Mapsui) and HTML scan reports
- **OCR**: Extract text from recipe photos using the device camera
- **Offline Support**: Local SQLite database (sqlite-net-pcl) with periodic background sync
- **Authentication**: Biometric login, API key + short-lived JWT access tokens refreshed automatically
- **Logs & Status**: Serilog logs viewer with automatic cleanup, API health status, update checks against GitHub Releases
- **Rich Text / HTML**: Blazor Hybrid components for editing and rendering recipe instructions

### Key Dependencies

- [CommunityToolkit.Maui](https://github.com/CommunityToolkit/Maui) - MAUI extensions
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) - MVVM toolkit
- [UraniumUI](https://github.com/enisn/UraniumUI) - Material design components
- [Mapsui.Maui](https://github.com/Mapsui/Mapsui) - Maps for HomeSeeker
- [Plugin.Maui.OCR](https://github.com/kfrancis/Plugin.Maui.OCR) - OCR functionality
- [Plugin.Maui.Biometric](https://www.nuget.org/packages/Plugin.Maui.Biometric) - Biometric authentication
- [ReceptyOks.Chat.Maui](https://www.nuget.org/packages/ReceptyOks.Chat.Maui) - Chat view
- [Anthropic](https://www.nuget.org/packages/Anthropic) - Anthropic Claude SDK
- [sqlite-net-pcl](https://github.com/praeclarum/sqlite-net) - Local database
- [Serilog](https://serilog.net/) - Structured logging
- [Polly](https://github.com/App-vNext/Polly) - Resilience and transient-fault handling
- [AsyncAwaitBestPractices](https://github.com/brminnick/AsyncAwaitBestPractices) - Async/await extensions
- [Spillgebees.Blazor.RichTextEditor](https://www.nuget.org/packages/Spillgebees.Blazor.RichTextEditor) - Rich text editing

## 🔌 API Features

The backend exposes Minimal API endpoints (routes shared with the client through `ReceptyOks.Shared.ApiRoutes`):

| Endpoint Group | Description | Rate Limit |
|----------------|-------------|------------|
| `/api/recipes` | Recipe CRUD, paging, search, image retrieval | fixed (60/min) |
| `/api/categories` | Category management, recipes by category | fixed (60/min) |
| `/api/ingredients` | Ingredient management and search | fixed (60/min) |
| `/api/shopping-list` | Shopping list CRUD, bulk operations, bought/unbought, clear, stats | fixed (60/min) |
| `/api/sync` | Bidirectional sync, full download (`/full`), full upload (`/upload-all`) | fixed (60/min) |
| `/api/homeseeker` | Search profile, listings, map, portals, scans and reports (JWT required) | fixed (60/min) |
| `/api/auth/validate` | Password hash validation; issues a JWT when a `ClientId` is sent | strict (10/min) |
| `/api/ai/v1/messages` | YARP reverse proxy to the Anthropic Messages API (server-side key) | ai (60/min, max 4 concurrent per client) |
| `/health`, `/alive` | Readiness (incl. database check) and liveness probes | - |
| `/robots.txt` | Disallows crawlers | fixed (60/min) |

### Security Features

- **API Key Authentication**: Middleware validates the application API key on all requests (per-IP limited)
- **JWT Bearer Authentication**: Issuer/audience/lifetime-validated tokens for protected endpoints
- **Rate Limiting**: Per-client-IP fixed window policies (`fixed`, `strict`, `ai`) plus a concurrency limit for the AI proxy
- **Forwarded Headers**: Trusts only the right-most `X-Forwarded-For` entry from Azure Container Apps ingress
- **HMAC-SHA256 Validation**: Password hash validation using constant-time comparison
- **AI Proxy Hardening**: Client key stripped and replaced server-side, request body size limit, no client IP forwarding
- **Response Compression**: Brotli and Gzip

### Background Services

- **ShoppingListCleaner**: Removes old shopping list items
- **HomeSeekerScanService**: Periodic portal scans, AI evaluation and e-mail reports (disabled by default, `HomeSeeker:Enabled`)
- **HomeSeekerCleaner**: Listing and scan history retention
- **HomeSeekerCoordinateBackfillService**: Resolves missing listing coordinates

### API Documentation

In development, the OpenAPI document and Scalar UI are available at:
```
https://localhost:{port}/scalar/v1
```

### Key Dependencies

- [Entity Framework Core](https://learn.microsoft.com/ef/core/) with the SQL Server provider
- [FluentValidation](https://docs.fluentvalidation.net/) - Request validation
- [YARP](https://github.com/dotnet/yarp) - Reverse proxy for AI requests
- [Scalar.AspNetCore](https://github.com/scalar/scalar) - API documentation UI
- [Anthropic](https://www.nuget.org/packages/Anthropic) - Anthropic Claude SDK
- [Azure.Identity](https://github.com/Azure/azure-sdk-for-net) and [Azure Key Vault configuration](https://github.com/Azure/azure-sdk-for-net) - Secrets in production
- [Polly](https://github.com/App-vNext/Polly) - Resilience and transient-fault handling
- [ASP.NET Core JWT Bearer Authentication](https://learn.microsoft.com/aspnet/core/security/authentication/) - Token-based authentication

## 🏠 HomeSeeker

The `HomeSeeker` library scans property listings for a configurable search profile:

- **Scrapers**: Otodom, OLX, Nieruchomości-Online, RynekPierwotny (individual portals can be disabled via `HomeSeeker:DisabledPortals`)
- **Evaluation**: AI agent scores candidate listings, enriched with market price statistics and optional RCN transaction valuations
- **Geo**: City centre lookup via Nominatim and distance calculation
- **Reports**: HTML scan reports stored in the database and optionally e-mailed (SMTP, MailKit)

Configuration lives in the `HomeSeeker` section (`HomeSeekerOptions`) and is validated at startup.

## 🌐 .NET Aspire Integration

The AppHost (`Aspire.AppHost.Sdk`) orchestrates:

- **SQL Server container** (`sql`, host port `14330`, persistent lifetime, `receptyoks-sql-data` volume) with the `ReceptyOks` database
- **API** (`receptyoks-api`) - waits for the database
- **MAUI client** (`receptyoks`, Windows target) - waits for the API and discovers it via service discovery

ServiceDefaults provide:

- **Service Discovery**: Automatic service registration and discovery
- **Health Checks**: `/health` and `/alive` endpoints, EF Core database check
- **OpenTelemetry**: Distributed tracing, metrics and logging via OTLP exporter
- **Resilience**: HTTP client resilience via Microsoft.Extensions.Http.Resilience

## ☁️ Azure Deployment

Infrastructure as Code is defined in **Azure Bicep** (`ReceptyOks.Api/.azure/main.bicep`).

### Azure Resources

| Resource | Description |
|----------|-------------|
| **Azure SQL Database** | Basic tier, Entra ID-only authentication |
| **Key Vault** | Stores `Jwt--Key`, `PasswordHash`, `SecretKey`, `Token` and the connection string (RBAC) |
| **Container App Environment** | Managed environment for the containerized API |
| **Container App** | `receptyoks-api`, 1 replica, system-assigned managed identity |
| **Log Analytics** | Optional workspace for centralized logging (`enableLogAnalytics`) |

### Container App Configuration

- **Image**: Public GHCR image (`ghcr.io/<owner>/receptyoks-api`), pinned by digest (`containerImageDigest`) or the `release` tag
- **Resources**: 0.25 vCPU, 0.5 GiB memory
- **Ingress**: External HTTPS, target port 8080
- **Health Probes**: Liveness `/alive` (30 s), Readiness `/health` (10 s)
- **Identity**: Managed identity used for Key Vault (Key Vault Secrets User) and Azure SQL (`Authentication=Active Directory Managed Identity`)

### Deployment

```bash
az deployment group create \
  --resource-group <RG> \
  --template-file ReceptyOks.Api/.azure/main.bicep \
  --parameters main.bicepparam
```

### Required Parameters

| Parameter | Description |
|-----------|-------------|
| `containerImage` | Container image name (without tag/digest) |
| `jwtKey` | JWT signing key (secure) |
| `passwordHash` | Password hash for `/api/auth/validate` (secure) |
| `secretKey` | Application API key (secure) |
| `sqlAdminPassword` | SQL admin password (secure) |
| `sqlEntraAdminLogin` | Entra ID SQL administrator (UPN / group name) |
| `sqlEntraAdminObjectId` | Entra ID SQL administrator object ID |

Optional: `anthropicToken`, `containerImageTag`, `containerImageDigest`, `containerRegistry`, `sqlAllowedIpAddresses`, `enableLogAnalytics`.

### CI/CD (GitHub Actions)

| Workflow | Purpose |
|----------|---------|
| `dotnet.yml` | Build API/MAUI (Android) and run unit tests |
| `docker-build.yml` | Build and push the API image to GHCR, promote to `release` |
| `rollback.yml` | Manually restore a previous GHCR image as `release` |
| `android-release.yml` | Build and publish the Android app release |
| `codeql.yml`, `codacy.yml` | Static analysis / security scanning |
| `secrets-scan.yml` | Gitleaks secret scanning |
| `docker-lint.yml` | Dockerfile linting |
| `docker-to-ACR.yml` | Disabled (legacy Azure Container Registry push) |

## 📦 Shared Library

The `ReceptyOks.Shared` project contains:

- **Models**: `Recipe`, `Category`, `Ingredient`, `RecipeIngredient`, `MealPlan`, `ShoppingListItem`, `BakingForm`, `User`
- **DTOs**: Sync and shopping list DTOs (`SyncRequest`, `SyncResponse`, ...)
- **ApiRoutes**: Route constants shared by API and client
- **AI Components**: `IAiAgent`, `AnthropicAgent`, `WebBrowsingTool` built on Microsoft.Extensions.AI and Microsoft.Agents.AI
- **OCR Interfaces**: `IOCRService` and related types
- **Mail**: `IMailSender` / `MailSender` (MailKit)
- **Misc**: Form calculator, ingredient scaling, atomic file writer, user agent builder, extension methods
- **Configuration**: `GlobalConstants`, cleanup and periodic sync options

## 📊 Blazor Components Library

The `ReceptyOks.BlazorComponents` project provides:

- **MudBlazor**: Material Design component framework
- **Blazor-ApexCharts**: Interactive charts
- **Spillgebees Rich Text Editor**: Rich text editing
- **HtmlSanitizer**: Safe HTML rendering

## 🗄️ Data Storage

### Development Environment
- **API**: SQL Server container managed by Aspire (`ReceptyOksSolution.AppHost`). Start the AppHost, not the API project directly. The container (`sql`, database `ReceptyOks`) is persistent and its data lives in the `receptyoks-sql-data` volume. The API reads the `ConnectionStrings:receptyoksdb` connection string injected by Aspire.
  - Two EF Core contexts share the database: `RecipeDbContext` and `HomeSeekerDbContext` (separate migrations history tables).
  - Schema is managed by EF Core migrations (`ReceptyOks.Api/Migrations/Recipe`, `ReceptyOks.Api/Migrations/HomeSeeker`), applied automatically at API startup. A database created before migrations existed is baselined automatically on first start.
  - To fill it with a copy of production data, run `scripts\Import-ProductionDatabase.ps1` (see the script header). Deleting the `receptyoks-sql-data` volume gives you a fresh, empty, migrated database instead.
  - Adding a migration: `cd ReceptyOks.Api; dotnet ef migrations add <Name> --context <RecipeDbContext|HomeSeekerDbContext> --output-dir Migrations/<Recipe|HomeSeeker>` (see `docs/ef-migrations-plan.md`).
- **Client**: Local SQLite database (`recipes_local.db`, `recipes_local_debug.db` in Debug) stored in the app data directory
- **Logs**: Application logs stored locally using the Serilog file sink

### Production Environment (Azure)
- **API**: Azure SQL with managed identity authentication; connection string from Key Vault
- **Features**:
  - Connection pooling with `DbContextPool`
  - Automatic retry on transient failures
  - Split query behavior
  - Command timeout: 240 seconds
- **Client**: Local SQLite with sync to the cloud backend

## 🔧 Configuration

### API Configuration

- Database connection (`ConnectionStrings:DefaultConnection` in production, `ConnectionStrings:receptyoksdb` from Aspire in development)
- `Jwt:Key` (min. 32 characters), JWT issuer and audience
- `PasswordHash`, `SecretKey` (application API key), `Token` (Anthropic API key)
- `KeyVault:VaultUri` - secrets resolved from Azure Key Vault or environment variables (`SecretsResolver`)
- `AnthropicProxy:*` - destination, max request body size, max concurrent requests per client
- `HomeSeeker:*` - scanner options and SMTP settings

### Client Configuration

The MAUI client uses embedded `appsettings.json` (+ `appsettings.Debug.json`) with:
- Local database name
- HTTP settings (Aspire service name, production API URL, timeouts, retries)
- GitHub Releases endpoint for update checks
- Notification timings (shopping list reminders)
- Secure storage for sensitive credentials (API key, access tokens)

## 🧪 Testing

- **ReceptyOks_UnitTests**: Unit tests for client, API, shared and HomeSeeker code
- **ReceptyOks.Api.IntegrationTests**: API tests with `Microsoft.AspNetCore.Mvc.Testing` and EF Core SQLite/InMemory
- **Framework**: NUnit 5 with NUnit3TestAdapter and NUnit.Analyzers
- **Mocking**: Moq
- **Coverage**: Coverlet

### Running Tests

```bash
dotnet test ReceptyOks_UnitTests
dotnet test ReceptyOks.Api.IntegrationTests
```

### Code Coverage

```powershell
./run-coverage.ps1
```

## 📝 License

This project is licensed under the terms specified in [LICENSE.txt](LICENSE.txt).

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request.
