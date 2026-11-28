# AirToolkit project structure

- `src/AirToolkit/Models/` — application settings and recent activity records.
- `src/AirToolkit/ViewModels/` — observable base, relay command, and settings view model (MVVM foundation; tool views are being migrated incrementally).
- `src/AirToolkit/Views/` — WPF tool and settings views.
- `src/AirToolkit/Services/` — PDF operations, application session, logging, theme, UI dialogs, and motion helpers.
- `src/AirToolkit/Data/` — SQLite persistence for local settings and activity history.
- `src/AirToolkit/Resources/` — branding, icons, styles, and local animations.
- `Tests/` — Windows integration and regression test plan; test execution remains a release gate.
- `.github/workflows/` — Windows .NET 10 build and packaging workflow.

All user preference/history data is stored under `%LOCALAPPDATA%\\AirToolkit`; no backend or user account is required.


## Phase 5 v0.5.1 additions
- `src/AirToolkit/Services/AppServices.cs`: DI composition root.
- `src/AirToolkit/Services/NavigationService.cs`: central navigation.
- `src/AirToolkit/Services/IFileProcessingService.cs`: injectable PDF processing boundary.
- `src/AirToolkit/Data/AppDataStore.cs`: versioned SQLite migrations, transactions, locking and recovery.
- `src/AirToolkit/Services/SettingsValidator.cs`: settings normalisation.
- `src/AirToolkit/Services/AppLogger.cs`: structured rolling logs.
- `src/AirToolkit/PHASE5_COMPLETION_REPORT.md`: implementation and validation report.
- `tests/AirToolkit.Tests`: automated SQLite/settings tests.


## Phase 6–7 (v0.7.0)
PDF Quick Inspector and Batch Processing Centre added. See `PHASE6_PHASE7_IMPLEMENTATION_REPORT.md` for implementation scope and validation limitations.

## Phase 8–10 (v0.8.0)
- `src/AirToolkit/Services/PdfAdvancedService.cs` — document pack generation, compression rewrite/comparison and page-number overlay.
- `src/AirToolkit/ViewModels/AdvancedPdfToolsViewModel.cs` — state and command orchestration for all three tools.
- `src/AirToolkit/Views/AdvancedPdfToolsView.xaml` — Smart Pack, Compression and Numbering workspaces.
- `tests/AirToolkit.Tests/Phase8To10Tests.cs` — service-level regression tests.
- `src/AirToolkit/PHASE8_PHASE9_PHASE10_IMPLEMENTATION_REPORT.md` — implementation and validation report.


## Phase 11 additions (v0.9.0)
- `src/AirToolkit/PHASE11_PRIVACY_AND_CI_REPORT.md` — privacy audit scope, storage disclosures, and CI validation boundary.
- `src/AirToolkit/ViewModels/SettingsViewModel.cs` and `Views/SettingsView.xaml` — Local Privacy Centre data and controls.
- `Data/AppDataStore.cs` — local activity count and history clearing/WAL checkpoint.
- `Services/AppLogger.cs` — exposed log location and documented rotation configuration.
- `.github/workflows/build-windows.yml` — .NET 10 Windows restore/build/test/self-contained publish/package workflow.
