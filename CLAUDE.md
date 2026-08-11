# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository layout

This is the `src/` subtree of nopCommerce 4.90.6. The solution file is `src/NopCommerce.sln`.
The repo root (one level up from here) holds Docker files, `.editorconfig`, `global.json`, and
`upgradescripts/` (SQL migration scripts between versions — unrelated to the EF/FluentMigrator
migrations in `Nop.Data`).

## Build, run, test

- **Target framework:** .NET 9 (`net9.0`), pinned via `global.json` to SDK `9.0.100` with
  `rollForward: latestFeature`. Implicit usings are enabled everywhere (see `Directory.Build.props`).
- **Build the whole solution:** `dotnet build NopCommerce.sln` (run from `src/`).
- **Run the web app:** the startup project is `Presentation/Nop.Web`. `dotnet run --project Presentation/Nop.Web`.
  Launch URLs: `https://localhost:63044` / `http://localhost:63045` (`Properties/launchSettings.json`).
- **Tests:** there is a single test project, `Tests/Nop.Tests`, containing four logical suites as
  sub-folders (`Nop.Core.Tests`, `Nop.Data.Tests`, `Nop.Services.Tests`, `Nop.Web.Tests`).
  - Run all: `dotnet test Tests/Nop.Tests`
  - Run one fixture: `dotnet test Tests/Nop.Tests --filter "FullyQualifiedName~ProductServiceTests"`
  - Tests use SQLite (`SqLiteNopDataProvider.cs`) and a test data provider manager; they do **not**
    require SQL Server. See `BaseNopTest.cs` and `NopTestConfiguration.cs`.
- **Publish:** `dotnet publish Presentation/Nop.Web -c Release` (or publish `Nop.Web` from VS).
- **Frontend client libs:** JS/CSS vendors are managed via npm + gulp in
  `Presentation/Nop.Web`. Run `npm install` then `gulp` (or `gulp default`) from that folder to
  clean, copy dependencies, and prepare CLDR data into `wwwroot`. Bundling/minification at runtime
  is handled by WebOptimizer (`WebOptimizer` section in appsettings).
- **Publishing/deploy notes:** `Deploying.Readme.txt`.

## Configuration & database

- Live config lives in `Presentation/Nop.Web/App_Data/appsettings.json` (connection string, cache,
  distributed cache, plugin, hosting, installation settings). Note this is **not** the root
  `appsettings.json` — nopCommerce reads from `App_Data/`.
- `DataProvider` supports `sqlserver`, `mysql`, `postgresql` (see `Nop.Data/DataProviders/`).
  Per-environment overrides: `appsettings.{EnvironmentName}.json`.
- First run shows the installer; sample data and disabled plugins are controlled by the
  `InstallationConfig` section.
- Code style is enforced by `.editorconfig` at the repo root (4-space indent for C#, 2 for
  csproj/json/js/css, BOM utf-8 for cs, `dotnet_sort_system_directives_first`).

## Architecture (big picture)

Classic layered ASP.NET Core MVC eCommerce app. Everything is **async by convention**.

### Layered projects (all under `src/`)

- **`Libraries/Nop.Core`** — domain entities (`Domain/`), caching (`Caching/`), configuration
  (`Configuration/`), infrastructure (`Infrastructure/`: `NopEngine`, `IEngine`, `INopStartup`,
  type finder, AutoMapper config, singletons), and core helpers (`CommonHelper`, `WebHelper`).
  No business logic; pure models, abstractions, and the engine.
- **`Libraries/Nop.Data`** — data access. Multi-DB via providers (`MsSqlDataProvider`,
  `MySqlDataProvider`, `PostgreSqlDataProvider`), repository pattern (`IRepository`/
  `EntityRepository`), EF Core mapping (`Mapping/`, `Configuration/`), and **FluentMigrator**
  migrations (`Migrations/`). Schema is migrated per-provider. `NopDbStartup` wires data services.
- **`Libraries/Nop.Services`** — business logic, organized by domain area (e.g. `Catalog`,
  `Orders`, `Customers`, `Payments`, `Shipping`, `Tax`, `Localization`, `Messages`, `Media`,
  `Security`, `ScheduleTasks`, `Plugins`, `Installation`, `ArtificialIntelligence`, …). Services
  are interfaces (`IProductService`) + implementations (`ProductService`).
- **`Presentation/Nop.Web.Framework`** — cross-cutting MVC infrastructure shared by the web app
  and plugins: base controllers/components, model factories, tag helpers, security, theming,
  localization, validators, WebOptimizer setup, and DI/middleware extension methods
  (`Infrastructure/Extensions/`). `WebWorkContext`/`WebStoreContext` provide request context.
- **`Presentation/Nop.Web`** — the actual web app. Frontend (public store) lives at the root
  (`Controllers/`, `Views/`, `Models/`, `Factories/`, `Components/`); the **admin area** lives under
  `Areas/Admin/`. Entry point is `Program.cs` (minimal hosting model). Routing is custom
  (`Infrastructure/RouteProvider.cs`, `GenericUrlRouteProvider.cs`).

### Dependency injection & startup

- `Program.cs` loads `App_Data/appsettings.json`, configures settings, then (because
  `CommonConfig.UseAutofac` defaults to `true`) switches the DI container to **Autofac** via
  `AutofacServiceProviderFactory`. Services are largely registered by convention plus explicit
  `AddScoped` calls.
- **`INopStartup`** is the nopCommerce extension of `IStartup`-style configuration. Implementations
  are discovered automatically by the type finder, ordered by `Order`, and each contributes
  `ConfigureServices` + `Configure` (middleware) calls. This is how `Nop.Web`, `Nop.Web.Framework`,
  `Nop.Data` (`NopDbStartup`), and plugins register their services — look for classes implementing
  `INopStartup` rather than a single `Startup.cs`.
- `NopEngine` (`Nop.Core/Infrastructure/`) is the composition root: it runs the `INopStartup`
  classes, AutoMapper profiles (`IOrderedMapperProfile`), and `IStartupTask` implementations on boot.

### Conventions to follow when editing/adding code

- **`partial` classes everywhere** — services, controllers, models, and entities are declared
  `partial`. Add new members to existing types by extending the partial class, not by rewriting it.
- **Async methods** — public service/repository methods are async (`async Task<T>`). Match this;
  do not introduce synchronous wrappers that block.
- **Naming/lifetime** — register new services as scoped (`AddScoped`) unless they are truly stateless
  singletons. Admin/public model factories are registered in `Nop.Web.Infrastructure.NopStartup`.
- **Entity → model mapping** uses AutoMapper profiles (`IOrderedMapperProfile`); admin/public model
  factories build view models from entities.

### Plugins

- Plugins are separate projects under `Plugins/` (e.g. `Nop.Plugin.Payments.Manual`).
- Each plugin has a **`plugin.json`** manifest (`Group`, `SystemName`, `FriendlyName`, `Version`,
  `SupportedVersions: ["4.90"]`, `FileName`) and a `logo.png`.
- The plugin `.csproj` references `Presentation/Nop.Web/Nop.Web.csproj`, sets its `OutputPath` to
  `$(SolutionDir)\Presentation\Nop.Web\Plugins\<SystemName>`, and runs
  `Build/ClearPluginAssemblies.proj` after build to strip shared nop DLLs from the plugin output.
- Plugins are discovered/loaded at runtime; `App_Data/plugins.json` tracks installed state. Plugins
  register services by implementing their own `INopStartup`.

## Working in this repo

- When asked to find code, prefer locating the relevant service in `Libraries/Nop.Services/<area>/`
  and the corresponding controllers/factories in `Presentation/Nop.Web` (frontend) or
  `Presentation/Nop.Web/Areas/Admin` (admin).
- The repository is on the `develop` branch; the upstream main branch is `master`.
