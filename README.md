# AirToolkit

AirToolkit is an offline-first Windows desktop PDF workspace built with C#, WPF, XAML and .NET 10.

## Phase 1 update — v0.3.0

This release focuses on the dashboard, shared design system, app branding and motion language.

### Branding
- Added the supplied AirToolkit logo as the in-app brand mark.
- Generated a multi-resolution Windows `.ico` from the supplied transparent PNG.
- Set the application icon and product/version metadata.

### Dashboard and shell
- Refined the sidebar and active navigation state.
- Added a branded welcome banner and responsive tool-card wrapping.
- Added a functional global search for dashboard tools and recent activity.
- Added a designed empty state for recent activity.
- Added a responsive right-side activity rail that collapses at narrower window widths.
- Added animated screen transitions.

### Shared design system
- Shared button, navigation, card, file-card, upload-area, tool-header and progress styles.
- Consistent typography, spacing, colour and surface treatments.
- Reusable UI motion helpers for drop highlighting, item reveal/reorder and status feedback.
- Shared toast notification and dialog helpers.

### Lottie animation placement
The supplied animations are bundled as WPF resources and rendered with LottieSharp:
- `code-window.json` — dashboard welcome banner.
- `document.json` — Merge PDFs card and recent-activity empty state.
- `pdf-file.json` — Split PDF card.
- `image.json` — Images to PDF card.
- `tools-wrench.json` — Settings screen.
- `loading-document.json` — processing indicator on the three tool screens.

The supplied `sign in red.json` was intentionally not added: AirToolkit is designed to work without accounts or sign-in, so a sign-in animation would imply a feature the product does not have.

## Technology
- .NET 10 WPF
- PDFsharp-WPF 6.2.4
- LottieSharp 2.4.3
- Windows x64 GitHub Actions build

## Build locally on Windows
Install the .NET 10 SDK, then run:

```powershell
dotnet restore AirToolkit.sln
dotnet build AirToolkit.sln --configuration Release
dotnet run --project src/AirToolkit/AirToolkit.csproj
```

The project is configured for a self-contained Windows x64 publish in GitHub Actions.

## Verification note
The source package has been checked for:
- Valid XML in all XAML files.
- Corresponding code-behind handlers for declared XAML events.
- Valid JSON syntax for all bundled Lottie assets.
- Existing paths for all referenced logo and animation resources.

A real Windows/.NET compilation and runtime visual verification are still required. The build must be confirmed by GitHub Actions before treating this phase as build-certified.

## Phase 3 and Phase 4 update

Split PDF now has three modes (extract selected pages, split every page, and split by ranges), a page organizer with PDFium-rendered thumbnails, page selection/order/rotation controls, progress and cancellation, and output-folder actions. Page thumbnails are limited to the first 160 pages for memory control; all pages remain addressable as numbered tiles.

Images to PDF now includes thumbnails, rotation, reordering, drag-and-drop, A4/A3/Letter/original page sizing, orientation, Fit/Fill/Original Proportions, margin presets, Standard/High image handling, progress, cancellation and output actions. Standard mode downsamples oversized images while retaining PNG transparency.

Docnet.Core 2.6.0 is used for local PDF page preview rendering through PDFium. PDFsharp remains responsible for PDF output. The GitHub Actions workflow targets Windows x64 and self-extracts native libraries for single-file publishing.

See `PHASE3_PHASE4_IMPLEMENTATION_REPORT.md` for implementation details, limitations and the Windows verification checklist. The current environment did not have the .NET SDK or Windows runtime, so Windows compilation and functional tests remain unverified.

## Phase 5 — Local storage and settings (v0.5.1)

- Local SQLite database: `%LOCALAPPDATA%\AirToolkit\airtoolkit.db`
- Local diagnostic log: `%LOCALAPPDATA%\AirToolkit\Logs\airtoolkit.log`
- Persistent recent activity and preferences; no account or backend.
- Settings include default output folder, remembered output folder, image defaults, and Light/Dark/System theme.
- Recent output items can be double-clicked to open the generated PDF or containing folder.
- Clear activity history removes metadata only, not user documents.

See `PHASE5_IMPLEMENTATION_REPORT.md` for scope and validation limits.


## Phase 5 completion

See `src/AirToolkit/PHASE5_COMPLETION_REPORT.md` for the storage, MVVM, SQLite migration, recent activity, settings, diagnostics and testing changes in v0.5.1.


## MVVM architecture update — v0.7.0

The Merge, Split and Images-to-PDF workflows now keep their collections, selection/order state, options, commands, progress, cancellation, processing orchestration, errors and activity-history writes in dedicated ViewModels. Their XAML binds to those ViewModels and uses commands for workflow actions. Remaining code-behind is limited to WPF-specific drag/drop gesture translation, presentation of mode/preview layouts, and shell notification adapters.

See `MVVM_ARCHITECTURE_REPORT.md` for the implementation details and the distinction between static validation completed here and Windows build/runtime validation that still needs to run.


## Phase 6–7 (v0.7.0)
PDF Quick Inspector and Batch Processing Centre added. See `PHASE6_PHASE7_IMPLEMENTATION_REPORT.md` for implementation scope and validation limitations.

## Phase 8–10 (v0.8.0)

- **Smart Document Pack:** combine multiple PDFs in a user-defined order, review page counts, add a generated cover and per-document divider pages, and export a new pack without editing source PDFs.
- **PDF Compression:** High Quality, Balanced and Smaller File presets use PDFsharp's lossless stream/eligible image compression options; actual byte sizes and percentage reduction/increase are reported. No reduction is guaranteed and raster images are not downsampled.
- **PDF Page Numbering:** top/bottom placement, left/centre/right alignment, start number, `{n}` custom format, exclude-first-page option and live format preview. Numbers are drawn 28 pt from the selected edge; content collision detection is not implemented, so inspect the output before distribution.

See `src/AirToolkit/PHASE8_PHASE9_PHASE10_IMPLEMENTATION_REPORT.md` for detailed scope and known limitations. Windows build, test execution and manual PDF validation are still required.


## Phase 11 — Local Privacy Centre and Windows CI (v0.9.0)

- Settings now includes a Local Privacy Centre showing the actual SQLite database path, recent-history count and stored metadata categories, diagnostic-log path and rotation policy, plus controls to open the local data/log folders.
- Clear history removes activity records from the local database and checkpoints the SQLite WAL; it does not delete generated documents and is not advertised as a forensic secure erase. Reset settings restores preferences while retaining history.
- Source audit found no application HTTP client, web upload, account/sign-in, telemetry or analytics integration. Document processing and persistence use local files and local libraries. Exception logs may contain local paths; the Privacy Centre discloses this.
- GitHub Actions now runs on pushes and pull requests to main/master, restores and builds the full solution with .NET 10, runs tests, publishes self-contained Windows x64, verifies the executable exists, packages it and uploads build/test artifacts.

See `src/AirToolkit/PHASE11_PRIVACY_AND_CI_REPORT.md` for the audit scope, implementation details and remaining validation boundaries. GitHub Actions must pass on the repository before the Windows build can be called CI-certified.
