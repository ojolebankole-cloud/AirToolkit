# AirToolkit Phase 6–7 Implementation Report (v0.7.0)

## Phase 6 — PDF Quick Inspector
- Added a dedicated inspector service, ViewModel and screen.
- Read-only inspection reports file name/path, file size, page count, first-page dimensions and orientation, title/author/creation/modification metadata, encryption-open result, and document-open status.
- Renders a first-page preview using Docnet when available. Preview failure does not discard successfully extracted document information.
- Explains missing, invalid, encrypted/password-protected, damaged and unsupported document errors.
- The inspector opens documents for reading/import only and does not save or modify the source PDF.

## Phase 7 — Batch Processing Centre
- Added a central in-session queue with merge, split-every-page, and images-to-PDF job creation.
- Jobs expose Waiting, Processing, Completed, Failed and Cancelled states, progress, details and output paths.
- Queue execution is sequential to avoid concurrent file-processing resource contention.
- Supports removing non-processing jobs, retrying failed jobs, cancelling the active queue run, and opening completed outputs.
- Queue is session-scoped; it is not persisted across application restarts.

## Important limitations
- The batch UI creates standard preset jobs: merge selected PDFs to a chosen output file; split the first selected PDF into individual pages in a chosen folder; convert selected images to an A4 portrait PDF. Advanced per-job configuration is not included in this phase implementation.
- For batch Merge, the current interface does not report page-level progress; it reports job state. Split reports operation progress; image conversion uses the PDF service progress API but current implementation can be enhanced to expose it consistently.
- PDF encryption reporting is based on whether PDFsharp can open/import the document. It is not a cryptographic audit of every encryption dictionary or permission flag.
- The preview is best-effort and only the first page is rendered.

## Automated tests added
- `Phase6Phase7Tests.cs` checks queue-item state/progress notifications and verifies invalid-PDF inspection leaves the original file bytes unchanged.

## Validation
- Source archive integrity and static XML/XAML parsing should be run after packaging.
- This environment does not have the .NET SDK/compiler or Windows WPF runtime. Therefore restore, compilation, automated test execution and real PDF workflow testing have NOT been performed here. Windows CI/build and manual regression testing remain mandatory before release certification.
