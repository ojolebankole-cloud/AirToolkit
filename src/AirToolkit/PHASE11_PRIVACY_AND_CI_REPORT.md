# Phase 11 — Local Privacy Centre and Windows CI Report (v0.9.0)

## Implemented

### Local Privacy Centre
- Displays the real SQLite database path under the current Windows user's Local Application Data folder.
- Explains that preferences and activity metadata share this SQLite database and that PDF/image document bytes are not stored there.
- Displays the current activity-history record count and explains the fields stored: operation, timestamp, input/output names and paths, result and error summary. Retention is capped at 100 entries.
- Displays the real diagnostic log path and rotation policy (2 MB active log plus up to five rotated files).
- Discloses that exception messages/stack traces can contain local file paths.
- Provides controls to open the application-data folder and log folder.
- Clear History asks for confirmation, deletes history rows, checkpoints the SQLite WAL, refreshes the visible count and leaves user documents untouched. This is not represented as a forensic secure erase.
- Reset Settings restores default preferences and retains activity history. The ViewModel is rebound to the replacement settings instance so the reset state is reflected correctly.

### Privacy/source audit
The application source was searched for HTTP clients, WebClient/WebRequest, explicit HTTP(S) endpoints, upload logic, telemetry/analytics SDKs and account/sign-in integrations. No application network transport, document-upload endpoint, backend/account flow, telemetry or analytics integration was found in the inspected source. PDF/image operations use local file APIs and local PDF libraries. The app invokes Windows Explorer/shell only when the user explicitly opens or reveals a local output/folder.

Privacy promises are intentionally scoped: Windows itself may perform OS/security/update network activity, and GitHub Actions requires network access to restore packages and upload build artifacts. Neither is an AirToolkit document-processing upload. The source audit does not prove that the operating system, installed security software, or future third-party dependency versions never communicate externally.

### GitHub Actions build pipeline
- Supports manual dispatch, push and pull-request validation for `main` and `master`.
- Installs .NET 10 on `windows-latest`.
- Restores and builds the complete solution in Release.
- Runs the xUnit test project and uploads TRX results.
- Publishes self-contained `win-x64` output as a single-file executable with native library extraction enabled.
- Verifies `AirToolkit.exe` exists before packaging.
- Uploads the Windows x64 ZIP artifact.
- Uses read-only repository permissions and per-ref concurrency cancellation.

## Validation performed in this environment
- Inspected the supplied v0.8.0 source ZIP and confirmed the project, SQLite store, logger, settings UI, test project and workflow.
- Searched application source for network/upload/account/telemetry indicators; no app-level network client or upload path was found. XAML XML namespace URLs are framework namespace identifiers, not HTTP requests.
- Updated XAML/project XML parsed successfully; workflow YAML parsed structurally where parser support permits; source references and expected files were checked.
- Added automated tests for activity-count tracking and clearing.
- ZIP archive integrity checked after packaging.

## Not verified here
This environment has no .NET SDK, MSBuild, C# compiler or Windows WPF runtime. Therefore `dotnet restore`, `dotnet build`, `dotnet test`, `dotnet publish`, application launch and actual Windows network monitoring could not be executed. The GitHub Actions workflow is configured but has not been run from the user's repository in this environment. A successful GitHub Actions run is required before calling the app build-certified.

## Privacy details and limits
- The database stores settings and history metadata, including file paths; it does not store the contents of the PDFs/images processed by the listed workflows.
- Logs store structured messages and exception information, including exception messages and stack traces; those can include local paths.
- Clearing history removes rows from the SQLite database and checkpoints the WAL, but it does not promise secure deletion of all remnants from filesystem snapshots, backups, storage wear-levelling or previously copied database files.
- The application itself has no configured account, backend, telemetry or document upload integration in the audited source. Package restore and artifact upload occur in GitHub-hosted CI, not in the desktop app's document workflow.
