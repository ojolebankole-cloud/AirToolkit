# AirToolkit Phase 5 — Implementation report

## Source baseline

Built on the supplied `AirToolkit-Phase3-4-Updated-Source.zip` (version 0.4.0). Existing Merge, Split, and Images-to-PDF implementations were retained and integrated with the new persistence/settings services.

## Implemented

### Local persistence
- Added `Microsoft.Data.Sqlite` and a SQLite database at `%LOCALAPPDATA%\\AirToolkit\\airtoolkit.db`.
- Added `Settings` and `RecentActivity` tables and a timestamp index.
- Settings are stored as a versionable JSON payload in SQLite.
- Activity records store operation type, source-file path list, output filename, timestamp, output path, and result.
- Keeps the latest 100 activities; Clear history deletes metadata only, never output files.
- SQLite uses WAL and a busy timeout for safer local access.

### Recent activity
- Loads on startup and survives application restarts.
- Records Merge, Split, and Images-to-PDF completions with source paths and output location.
- Double-click opens a generated PDF or its containing output folder.
- Missing output locations are handled with a user-facing message.

### Settings
- Default output folder.
- Remember last-used output folder.
- Default image page size, orientation, and quality.
- Light, Dark, and Windows System theme selection.
- Clear activity history and reset preferences.
- Settings are persisted locally and loaded on startup.

### Architecture and reliability
- Added `Data/AppDataStore.cs`, `Models/AppSettings.cs`, expanded `Models/RecentActivity.cs`, `ViewModels/ObservableObject.cs`, `ViewModels/RelayCommand.cs`, and `ViewModels/SettingsViewModel.cs`.
- Added central local file logging under `%LOCALAPPDATA%\\AirToolkit\\Logs\\airtoolkit.log`.
- Added application-level UI and fatal exception logging/handling.
- Existing PDF operations remain asynchronous from the UI through `Task.Run`; new SQLite operations are short local metadata operations.
- Existing reusable PDF processing service remains in `Services/PdfService.cs`.
- Added a test-plan directory; actual Windows integration tests remain a release gate.

## Validation performed in this environment

- Source ZIP extraction and integrity check.
- XML parsing of XAML, project, manifest, and workflow files.
- Lottie JSON parsing.
- Static reference checks for event handlers and project files.

## Not certified here

This environment does not contain the .NET 10 SDK or Windows WPF runtime. Therefore no `dotnet restore`, `dotnet build`, Windows execution, SQLite runtime round-trip, actual restart persistence test, theme visual test, or PDF regression test was run. A Windows GitHub Actions build and runtime test are still required.

## Scope boundary

The PDF Quick Inspector, Batch Processing Centre, Smart Document Pack, PDF Compression, and PDF Page Numbering were presented as product differentiators/future features, not Phase 5 storage/settings/architecture requirements. They have not been represented as implemented. The Local Privacy Centre information and history controls are included in Settings.
