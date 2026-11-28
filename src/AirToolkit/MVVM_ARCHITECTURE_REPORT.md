# AirToolkit MVVM Architecture — v0.5.3 implementation report

## Scope completed in source

This pass addresses the five explicitly outstanding workflow architecture items from v0.5.2.

### Merge workflow — moved into `MergeViewModel`
- Owns the observable PDF input collection and its item state (inspection/page count/validation).
- Performs PDF inspection through `IFileProcessingService`.
- Owns add/remove/reorder/clear operations and merge eligibility.
- Owns save-dialog invocation through `IUserInteractionService`.
- Owns asynchronous merge execution, progress reporting, cancellation token lifetime, status, error handling, and recent-activity persistence.
- XAML binds the collection, summary, status, progress and command availability.
- The view now only translates WPF file drag/drop and drag-reorder gestures into ViewModel calls, and relays shell toast/history events.

### Split workflow — moved into `SplitViewModel`
- Owns selected input path, page count, observable page tiles, per-page selection and rotation, page ordering, output folder, split mode, range text, last output and status.
- Performs PDF inspection and thumbnail rendering through `IFileProcessingService`.
- Owns select-all/clear-selection, page movement, rotation, folder selection, range parsing/validation, extraction/splitting execution, progress, cancellation, error handling and activity persistence.
- Split modes and range text are bound to ViewModel properties; page list, selection count, progress, status and output actions are bound.
- The view retains only mode-panel visibility/label presentation and checkbox notification adapters.

### Images-to-PDF workflow — moved into `ImagesToPdfViewModel`
- Owns the observable image collection, selected item, thumbnail metadata, page order and per-image rotation.
- Owns page size, orientation, fit mode, margin and quality selections.
- Owns image loading, duplicate filtering, remove/clear/reorder/rotate operations, save-dialog invocation, export option construction, asynchronous PDF generation, progress, cancellation, status, errors and recent-activity persistence.
- XAML binds the image collection, selection, options, status, progress and commands.
- The view retains WPF drag/drop gesture translation and drawing the illustrative live preview only.

### Shared workflow architecture
- `PdfFileItem`, `PageTile` and `ImageFileItem` are now ViewModel-layer workflow items rather than types declared inside view code-behind.
- Merge/Split/Images buttons now bind directly to `ICommand` implementations, including typed item command parameters in DataTemplates.
- All three workflows use the injected `IFileProcessingService` and `IUserInteractionService`; ViewModels do not instantiate native dialog classes.
- `RelayCommand` and `RelayCommand<T>` now respect `CanExecute` when `Execute` is called, not just when WPF queries button state.
- Progress and cancellation token sources are owned by their ViewModels; UI progress bars are bound to computed progress properties.
- Added workflow ViewModel tests for merge inspection/order/eligibility, split page selection/order, and image collection/order/export readiness.

## Code-behind boundary

Code-behind is intentionally not zero. WPF still needs small adapters for:
- Native WPF drag/drop event payloads and mouse-based drag-reorder gestures.
- Split mode-specific panel visibility and button-label presentation.
- Image preview drawing and preview layout calculations.
- Shell toast/history refresh notifications.

These adapters no longer perform PDF operations, parse split ranges, own workflow collections, create cancellation tokens, coordinate progress, write activity history, or decide export options. Those responsibilities now live in ViewModels/services.

## Validation performed in this environment

- ZIP source archive was opened and its original archive integrity checked before editing.
- All application XAML files were parsed as XML after editing.
- Checked that remaining XAML event handlers resolve to methods in the corresponding view code-behind.
- Checked the three tool views for stale Click handlers: workflow buttons now use XAML command bindings; remaining events are WPF presentation/drag-drop adapters.
- Checked for duplicate workflow item class declarations; the three item types now have one definition in `ViewModels/WorkflowItems.cs`.
- Added `WorkflowViewModelTests.cs` and retained the command tests.
- Updated application version metadata to 0.5.3.

## Validation not performed — important

This environment does not have the .NET SDK/compiler or a Windows WPF runtime. Therefore:
- `dotnet restore`, `dotnet build`, and `dotnet test` were not run.
- The new ViewModel tests have been authored but not executed.
- Actual Windows UI interaction, PDF processing, progress updates, cancellation, drag/drop and regression behavior have not been runtime-verified.

A successful Windows CI build/test run and manual smoke tests on Windows are still required before this source can be called build-certified or release-certified. The implementation is now architecturally migrated in source for the five listed workflow gaps, but it is not runtime-certified in this environment.
