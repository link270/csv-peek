# CSV Peek

A small, native Windows CSV reader. Open a file, read the table, and click column headers to sort. Editing and saving are intentionally deferred.

## Use

Run `CsvPeek.exe`. Choose **Open CSV**, press **Ctrl+O**, or drag a file into the window. A CSV path can also be passed on the command line or dropped onto the executable.

- Dark mode is enabled on every launch. Use **Light mode** in the top-right corner to switch themes for the current window.
- Click a column header to alternate ascending and descending sorting.
- Numeric-only columns sort numerically; other columns use case-insensitive text order. Blank values come first ascending and last descending. Equal values retain source order.
- Resize or reorder columns. Select a cell to read and copy its complete value in the bottom panel. Ctrl+C copies selected table cells.
- Turn off **First row contains headers** for headerless files.
- CSV text is preserved, including leading zeros and whitespace. Files are never modified.

Supports comma-separated files, quoted commas, escaped quotes, embedded newlines, UTF-8, and BOM-marked UTF-16. Blank lines are skipped. Short rows display empty cells; longer rows create extra columns. Invalid CSV and unsupported text encodings show an error. Other delimiters and legacy encodings are outside this first version.

## Build and verify

Requires Windows and the .NET 10 SDK. No third-party packages.

```powershell
dotnet build src/CsvPeek/CsvPeek.csproj -c Release
dotnet run --project tests/CsvPeek.Tests -c Release
dotnet publish src/CsvPeek/CsvPeek.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o artifacts/win-x64
```

The published app includes .NET, so users do not need to install a runtime. The test runner covers parsing, preserved values, sorting, and a real WPF window loading/sorting the included sample. It briefly opens a test window.

Try `samples/example.csv` for quoted fields, numeric sorting, leading zeros, and multiline values.
