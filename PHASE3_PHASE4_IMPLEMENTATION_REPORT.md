# AirToolkit — Phase 3 and Phase 4 Implementation Report

Source baseline: `AirToolkit-Phase1-2-Updated-Source.zip`
Target: Windows x64, WPF, .NET 10

## Phase 3 — Split PDF

### Implemented in source
- Three split modes:
  1. Extract selected pages into one PDF.
  2. Split every page into its own PDF.
  3. Split custom inclusive ranges into separate PDFs (one range per line).
- Local PDF page raster thumbnails using Docnet.Core/PDFium.
- Thumbnail generation is performed off the UI thread and uses one PDFium document reader per preview batch.
- First 160 pages are raster-previewed to bound memory use. All pages remain selectable as numbered page tiles; pages after 160 do not have rendered thumbnails in this iteration.
- Page selection and deselection, Select All, Clear Selection.
- Page rotation in 90-degree increments, applied to extracted pages as PDF page rotation metadata.
- Page ordering using up/down controls; the selected output order follows the visual page organizer order.
- Remove-from-selection control.
- Page-range validation for invalid values, descending ranges, out-of-document pages, duplicate pages, and overlapping output ranges.
- Password/encryption and damaged/unsupported-file errors are routed through PDF inspection before splitting.
- Background processing, progress reporting, cancellation checks between pages/ranges, output-folder selection, open-output and open-folder actions.
- Collision-safe generated names for batch outputs; existing files are not silently overwritten by generated split outputs.
- Source PDFs are opened for import and are not modified.

### Known behavior / limitations
- PDFium is an additional native dependency. The project is configured for Windows x64; the GitHub Actions Windows x64 publish must verify native asset inclusion and loading.
- Cancellation is cooperative between page operations and cannot interrupt PDFsharp's final serialization call. In split-every-page and split-by-ranges modes, outputs completed before cancellation remain in the selected folder.
- Thumbnail rendering is capped at 160 pages in this iteration. Pages beyond the cap are still available through numbered page tiles and all split modes.
- The PDFium renderer is used for previews only; PDFsharp remains the writer for generated files.

## Phase 4 — Images to PDF

### Implemented in source
- Image selection can be accumulated from different folders across repeated Browse operations, plus drag-and-drop.
- JPG, JPEG, PNG, BMP, GIF, TIF and TIFF input validation.
- Image thumbnails and pixel dimensions in the page list, plus a live selected-page layout preview that reflects selected image, rotation, page size/orientation, fit mode and margin preset.
- Per-image 90-degree rotation, removal, clear-all, up/down reordering and drag-to-reorder.
- A4, A3, US Letter and Original Image Size page options.
- Portrait and Landscape orientation.
- Fit (contain full image), Fill (clip/crop to available page area), and Original Proportions (100% scale) modes.
- Small, Medium and Large margins.
- Standard and High quality modes. Standard downsamples images whose longest edge exceeds 2200 pixels; JPEG output is encoded at quality 85 and PNG remains PNG to preserve transparency. High keeps the original raster dimensions.
- Large image processing and PDF creation run in a background task with per-image progress and cooperative cancellation between images.
- Output file selection, overwrite prompt, open completed PDF and open containing folder.
- The generated PDF embeds each image on its own page and does not modify source images.

### Known behavior / limitations
- Standard quality does not reduce already-small images (longest edge at or below 2200 pixels), so Standard and High can produce the same result for those inputs.
- Original Proportions is intentionally 100% raster-pixel scale; if the image is larger than the page, it may extend beyond the page area. Fit is the recommended default when the entire image must remain visible.
- PDFsharp's final serialization is not interruptible; cancellation is checked before each image and before committing the temporary PDF.
- Transparent PNG preservation is implemented through PNG re-encoding in Standard mode and direct PNG embedding in High mode, but must still be verified with actual transparent fixtures in Windows output testing.

## Static validation performed in this environment
- Parsed every XAML file as XML successfully.
- Parsed the project file as XML successfully.
- Checked XAML event-handler names against code-behind methods; no missing handlers were found in Merge, Dashboard, Split or Images-to-PDF views.
- Reviewed the added PDFsharp page-rotation API against the PDFsharp 6.2.4 API reference.
- Confirmed the Docnet.Core 2.6.0 package version and its PDFium page-rendering API from its package/repository documentation.

## Not verified here
This environment does not have the .NET SDK, Windows WPF runtime or Windows PDFium runtime available. Therefore the following have **not** been claimed as passed:
- `dotnet restore`, `dotnet build`, or `dotnet publish`.
- Actual GitHub Actions Windows x64 build and native PDFium loading.
- Functional split output tests in independent PDF readers.
- Real password-protected/damaged PDF tests.
- Large-document memory/performance tests.
- Actual PNG transparency, rotation, Fill clipping, and high-resolution image output tests.
- Runtime UI, drag-and-drop, DPI and cancellation tests on Windows.

## Required next verification
Run the existing GitHub Actions workflow on Windows x64, then test each split mode with a multi-page fixture, mixed page sizes, an encrypted PDF, a damaged PDF, and a large PDF. Test Images to PDF with transparent PNG, JPEG, mixed orientations, very large images, all page sizes/fitting modes, rotations, and output collision cases. Open every generated PDF in an independent PDF reader.
