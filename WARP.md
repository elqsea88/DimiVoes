# WARP.md

This file provides guidance to WARP (warp.dev) when working with code in this repository.

## Tooling and commands

This repository is a .NET 8 MAUI Blazor Hybrid application defined by `DimiVoestalpine.sln` and `DimiVoestalpine.csproj`.

### Prerequisites
- .NET SDK 8.x with MAUI workloads installed.
- Access to the SQL Server instance used by the application (connection strings are currently hard-coded in `MauiProgram.cs`). Do not expose or log actual connection string values.

### Restore dependencies
```bash
path=null start=null
dotnet restore DimiVoestalpine.sln
```

### Build
- Build the full solution (all target frameworks):
```bash
path=null start=null
dotnet build DimiVoestalpine.sln -c Debug
```

- Build only the Windows desktop target (typical for local development on Windows):
```bash
path=null start=null
dotnet build DimiVoestalpine.csproj -c Debug -f net8.0-windows10.0.19041.0
```

### Run
- Run the Windows desktop app from the project:
```bash
path=null start=null
dotnet run --project DimiVoestalpine.csproj -c Debug -f net8.0-windows10.0.19041.0
```

- Run for another platform (Android/iOS/macOS) by selecting the corresponding target framework, for example:
```bash
path=null start=null
dotnet build DimiVoestalpine.csproj -c Debug -f net8.0-android
```
(Deployment to devices/emulators is usually managed through Visual Studio, but build commands remain standard `dotnet` invocations.)

### Tests
There is currently no test project in this solution. If a test project is added later (e.g., `DimiVoestalpine.Tests.csproj`):
- Run all tests:
```bash
path=null start=null
dotnet test
```
- Run a single test (example):
```bash
path=null start=null
dotnet test --filter FullyQualifiedName~Namespace.Tests.ClassName.MethodName
```

### Formatting and analyzers
There is no custom lint configuration in this repo. Static analysis and style checks come from the C# compiler and built-in analyzers when running `dotnet build`. If consistent formatting is needed, use the standard .NET formatter:
```bash
path=null start=null
dotnet format
```

## High-level architecture

### Overview
The application is a multi-platform MAUI app hosting a Blazor UI. It targets Android, iOS, macOS Catalyst, and Windows, with platform-specific entry points under `Platforms/`. The core composition and dependency injection setup live in `MauiProgram.cs`, and the main MAUI `App` sets up the initial window and page.

Data access is implemented with Dapper and SQL Server (`Microsoft.Data.SqlClient`), with repositories constructed around a dynamically selected connection string. Blazor components use domain services and repositories via dependency injection.

### Application startup and platform specifics
- `DimiVoestalpine.csproj`:
  - Uses `Microsoft.NET.Sdk.Razor` with `<UseMaui>true</UseMaui>` and `<SingleProject>true</SingleProject>`.
  - Defines multi-targeting for `net8.0-android`, `net8.0-ios`, `net8.0-maccatalyst`, and (on Windows) `net8.0-windows10.0.19041.0`.
  - Configures MAUI resources (icons, splash screen, images, fonts) and NuGet dependencies (Dapper, SqlClient, Blazor.Bootstrap, ZXing, ImageSharp, etc.).
- `MauiProgram.cs`:
  - Builds the MAUI app (`UseMauiApp<App>()`), configures fonts, and registers `AddMauiBlazorWebView` and `AddBlazorBootstrap`.
  - Chooses an "active" SQL Server connection string by attempting to connect to a primary server and then a secondary; fails fast if neither is reachable. This logic is centralized in `GetActiveConnectionString` and `TryConnect`.
  - Registers repositories as singletons and the barcode-related repository/service as scoped via `RegisterExistingRepositories`.
  - Registers `BitacoraService` as a singleton and `CodigoBarrasService` as scoped.
- `App.xaml.cs`:
  - Sets `MainPage = new LoginPage();`, so the initial experience is a login screen.
  - On Windows, customizes the window via WinUI APIs: maximizes the window on startup and configures border/title bar through the underlying `MauiWinUIWindow`.

Platform entry points live under `Platforms/` (e.g., `Platforms/Windows/App.xaml.cs`, `Platforms/Android/MainActivity.cs`, `Platforms/iOS/Program.cs`, etc.), following standard MAUI patterns and typically requiring no special handling by Warp beyond normal MAUI conventions.

### Blazor UI structure
The Blazor UI is hosted inside MAUI using `MauiBlazorWebView` and is organized under the `Components/` folder.

- Routing:
  - `Components/Routes.razor`:
    - Configures a `Router` with `AppAssembly = typeof(MauiProgram).Assembly`.
    - Uses `RouteView` with `Layout.MainLayout` as the default layout.
  - `Components/LoginRoutes.razor`:
    - Alternate router using the `Pages.Login` component as the layout, likely used for login-specific hosting.

- Layout and navigation:
  - `Components/Layout/MainLayout.razor`:
    - Inherits `LayoutComponentBase` and injects `AuthenticationService`.
    - Shows `NavMenu` only when `AuthenticationService.IsAuthenticated` is true.
    - Renders a top bar with a logo and the `@Body` for routed content.
  - `Components/Layout/NavMenu.razor`:
    - Injects `AuthenticationService` and `NavigationManager`.
    - Navigation is permission-driven: menu items such as `CargaOrdenes`, `VerTickets`, `catalogo`, `bitacora`, `Lineaempaques`, `Registrolineaempaques`, `HistorialEmpaques`, and `Consumos` appear based on boolean flags on `AuthenticationService` (e.g., `AuthenticationService.CargaOrdenes`, `AuthenticationService.Bitacora`, etc.).
    - Implements a dropdown for "Línea de empaques" with sub-items guarded by their own flags.
    - `Logout` calls `AuthenticationService.Logout` and forces navigation to `/login`.
    - Includes embedded styles to align icons and configure the dropdown appearance.

- Pages and components:
  - `Components/Pages/` contains the concrete Blazor pages for modules such as:
    - `Login`, `Home`, `Bitacora`, `CargarOrdenes`, `VerTickets`, `Catalogo`, `CatalogoIng`, `Consumos`, `Lineaempaques`, `Registrolineaempaques`, `HistorialEmpaques`, etc. (plus backing `.razor.cs` files where present).
  - `Components/ChartComponent.razor` and `Components/Pages/Consumo.razor`/`Lineaempaques.razor` provide UI for data visualization and domain-specific workflows.
  - `_Imports.razor` centralizes common `using` and component imports for the Blazor portion.

When modifying navigation or access control, use `AuthenticationService` flags consistently so the UI and server-side logic remain aligned.

### Domain layer
Domain types live primarily under `Domain/Entities` and `Domain/Services`.

- `Domain/Entities`:
  - Contains entities such as `ViewRegistros`, `ViewTickets`, `Bitacora`, `OrdenProduccion`, `CatalogoIngEntity`, `MatTubularesEntity`, `ConsumoModel`, and related models like `BarcodeRegistration`, `CodigoBarras`, `DocumentoRegistro`, `DocumentoViewModel`, `FileUploadModel`, etc.
  - Includes `AuthenticationService`, which encapsulates login state and authorization flags used by the Blazor UI (e.g., `IsAuthenticated`, `CargaOrdenes`, `Catalogo`, `Bitacora`, `Lineaempaques`, `Registrolineaempaques`, `HistorialEmpaques`, `Consumos`, `VerTickets`). This service is registered in `MauiProgram.RegisterExistingRepositories` and should be the single source of truth for client-side authorization.

- `Domain/Services`:
  - `BitacoraService`:
    - Injects `BitacoraRepository` and `IJSRuntime`.
    - Manages a timer (`System.Timers.Timer`) that triggers at the end of defined shifts (turnos) to automatically generate a TXT file with filtered bitacora records.
    - `GenerarArchivoTxtAutomatico` loads data from the repository, filters by current date and shift, builds a text representation, and uses JS interop (`BlazorDownloadFile`) to prompt a download in the Blazor WebView.
    - If you change shift logic or move to another export format, maintain this service as the orchestrator between data and JS interop.
  - `CodigoBarrasService`:
    - Injects `CodigoBarrasRepository`.
    - Provides high-level operations around barcode processing: registering barcodes, retrieving associated documents, and uploading new documents.
    - For uploads, it uses `IBrowserFile` from Blazor, writes to a temporary file (via `Path.GetTempPath()`), wraps metadata in `FileUploadModel`, and passes it to the repository.
    - Be cautious when changing this flow: keep file I/O and temporary paths consistent across platforms.
  - `CargaOrdenesService` and other services coordinate between UI and repositories for specific modules (orders, tickets, catalogs, consumptions, etc.).

### Data access and repositories
Repositories encapsulate SQL Server access using Dapper and are registered via dependency injection in `MauiProgram.RegisterExistingRepositories`.

- Connection management:
  - `MauiProgram` determines a single active connection string at startup by trying a primary and then a secondary SQL Server.
  - Most repositories accept the connection string via constructor injection and store it as a field or property.
  - When updating connection handling, do it centrally in `MauiProgram` and avoid scattering raw connection strings across new code.

- Example repositories:
  - `BitacoraRepository`:
    - Exposes `GetbitacoraAsync` to load bitacora records (`ViewRegistros`) ordered by `FechaHora` descending.
    - Provides `CheckDatabaseConnectionAsync` used to verify database connectivity.
  - `HomeRepository`:
    - Provides `GetBitacorasAsync`, which returns active ticket material trace entries ordered by order number, ticket number (numeric-safe ordering), and timestamp.
    - Includes its own `CheckDatabaseConnectionAsync` with logging on failure.
  - `ConsumoRepository` (defined in `ConsumosRepository.cs`):
    - Manages `Consumos` records: `RegistrarConsumo`, queries by date, module, and date range, and supports update/delete.
    - Provides an aggregate query `ObtenerResumenConsumosPorModulo` to summarize consumption by module and material.
  - Additional repositories (`FantasmaRepository`, `OrdenesRepository`, `TicketsRepository`, `CatalogoIngRepository`, `MatTubularesRepository`, `CodigoBarrasRepository`, etc.) follow a similar pattern: they accept a connection string, open a `SqlConnection`, and use Dapper queries/commands.

Whenever adding new data access logic, follow the existing pattern: create a repository using Dapper within `Repositories/`, inject it via DI in `MauiProgram`, and consume it from a domain service or Blazor component rather than calling `SqlConnection` directly from the UI.

### Helpers and utilities
- `Helpers/BarcodeHelper.cs` (not detailed here) centralizes barcode-related operations. When extending barcode formats, validations, or encoding rules, this helper is the appropriate place to consolidate logic instead of duplicating it across pages.

## Warp-specific considerations

- Prefer using `dotnet` CLI commands described above for builds and runs so Warp can reason about output consistently.
- When working on database-related features, do not emit or hard-code new secrets into the repository. Connection string selection is centralized in `MauiProgram`; modify that area if connection details need to change, and avoid logging full connection strings in diagnostics.
- For new Blazor pages or modules, follow the existing pattern: define components under `Components/Pages`, wire routes via `@page` directives and `Routes.razor`, and gate navigation visibility through `AuthenticationService` so that authorization remains consistent.
