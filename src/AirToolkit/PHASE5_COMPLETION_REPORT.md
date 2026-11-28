# AirToolkit Phase 5 Completion — v0.5.1

## Source baseline
Updated from the user-supplied `AirToolkit-Phase5-Updated-Source.zip` (v0.5.0). Existing Merge, Split, and Images-to-PDF screens and processing algorithms were preserved.

## 5A — MVVM architecture and dependency injection
- Added Microsoft.Extensions.DependencyInjection composition root (`AppServices`).
- Registered SQLite store, navigation service, PDF processing abstraction, and screen view models.
- Added `DashboardViewModel`, `MergeViewModel`, `SplitViewModel`, and `ImagesToPdfViewModel`.
- Added shared `ScreenViewModel` state and navigation commands.
- Added a central `NavigationService` and routed shell navigation through it.
- Added `IFileProcessingService` / `PdfFileProcessingService` as an injectable boundary; views now consume this abstraction rather than directly calling static `PdfService` methods.
- Settings screen uses a dedicated `SettingsViewModel`.
- Existing code-behind still coordinates WPF-specific interactions, dialogs, drag/drop, and progress presentation. This is an incremental MVVM migration, not a claim that every event handler has been eliminated.

## 5B — SQLite strengthening
- Added schema versioning using `PRAGMA user_version`.
- Added transactional migrations from the previous unversioned schema to schema version 2.
- Added transactional settings writes, activity inserts, history trimming, and history clearing.
- Added a process-level `SemaphoreSlim` gate, SQLite busy timeout, WAL mode, foreign keys, and synchronous NORMAL.
- Added startup `PRAGMA quick_check` integrity verification.
- Added corruption recovery: close pooled connections, retain a timestamped copy of the corrupt database and sidecars, then initialise a fresh database. Recovery does not silently overwrite the backup.
- Added settings normalisation for invalid enum values and malformed paths.
- Added an injectable database-path constructor for isolated automated tests.

## 5C — Recent activity
- Persists successful, failed, and cancelled Merge, Split, and Images-to-PDF operations.
- Stores input paths, operation, timestamp, result, error summary, primary output, and JSON list of every output path.
- Split Every Page and Split by Ranges now report each output as it is created, so partial outputs from cancellation/failure can be recorded.
- Preserves compatibility with previous activity rows through migration and fallback parsing.
- Search includes filenames, operation, inputs, result and output paths.
- Existing open-output and File Explorer actions continue to work using the primary output path.
- History remains limited to the latest 100 entries. Clearing history removes metadata only.

## 5D — Settings and themes
- Normalises settings when loaded and before saving.
- Validates that the default output folder exists before saving.
- Preserves default output folder, last-used-folder preference, page size, image orientation, image quality and theme.
- Missing saved output folders fall back safely to Documents when opening file dialogs.
- Theme application continues through the existing ThemeService.
- Settings save, reset and clear-history actions now report storage failures to the user instead of silently failing.

## 5E — Logging and error handling
- Added structured JSON-lines logging with timestamp, level, category, exception type/message and stack trace.
- Added bounded log rotation (2 MB per file, five rotated backups).
- Added categories for storage, settings, file processing, startup, background tasks and fatal errors.
- Added application dispatcher, AppDomain and unobserved-task exception logging.
- Unknown dispatcher exceptions are not silently swallowed because continuing after an unknown UI failure can leave the application inconsistent.
- File-processing screens record failed/cancelled outcomes and log failures.

## Automated tests added
A Windows-targeted `AirToolkit.Tests` project was added to the solution with tests for:
- Settings round-trip persistence.
- Settings enum normalisation.
- Multi-output activity persistence.
- Latest-100 activity retention.
- Clearing history without deleting output files.
- Migration from the previous unversioned schema.

The GitHub Actions workflow now builds the solution, runs the automated test project, publishes the Windows x64 app, and uploads test results.

## Static checks performed in this environment
- ZIP extraction and source inventory.
- XAML, project, manifest and workflow XML parsing.
- Solution/project-reference path checks.
- Lottie JSON parsing.
- C# source-level checks for service registrations, view model construction, handler names and processing-service calls.
- Confirmed split output callbacks and activity outcome records are connected in source.

## Not certified here
This environment does not provide the .NET 10 SDK or Windows WPF runtime. Therefore no `dotnet restore`, `dotnet build`, `dotnet test`, Windows UI run, SQLite runtime test, database corruption simulation, restart-persistence test, or end-to-end PDF operation was executed here. These are not marked as passed. The new GitHub Actions workflow is the next required runtime gate.

## Known architecture boundary
The application now has DI, central navigation, screen view models, and an injected file-processing boundary. The individual WPF views still contain UI event orchestration and view-specific state. Moving every control interaction and full workflow state into binding-only MVVM is a larger follow-up refactor and should be done screen-by-screen with regression tests rather than risking the existing tools in one rewrite.


## MVVM follow-up (v0.5.2)

See the root `MVVM_ARCHITECTURE_REPORT.md`. This follow-up adds dialog/service abstraction, command infrastructure, shell/dashboard navigation bindings and command-driven settings. It also explicitly records remaining Merge/Split/Images workflow orchestration in view code-behind; the MVVM migration is improved but not yet fully complete or runtime-certified.
