# AirToolkit testing

A Windows-targeted automated test project is included at `tests/AirToolkit.Tests`.

Run on Windows with .NET 10:

```powershell
dotnet restore AirToolkit.sln
dotnet build AirToolkit.sln --configuration Release --no-restore
dotnet test tests/AirToolkit.Tests/AirToolkit.Tests.csproj --configuration Release --no-build
```

Current automated coverage:
- SQLite settings round-trip.
- Settings enum normalisation.
- Activity persistence including multiple output paths and result.
- Latest-100 history retention.
- Clear history without deleting output files.
- Migration from the previous unversioned Phase 5 schema.

Still required for Phase 6 / release certification:
- Real PDF fixtures for merge/split regression tests.
- Image fixtures including alpha PNG, large images and mixed orientations.
- WPF UI integration tests on a Windows runner.
- Runtime database corruption/recovery and concurrent-access tests.
- Manual Windows DPI, theme, drag/drop, cancellation and responsiveness tests.

Static XML/source inspection is not a substitute for executing the Windows build and tests.
