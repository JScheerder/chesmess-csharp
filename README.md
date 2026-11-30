# Chess Mess PRO (C#)

Windows desktop tournament manager migrated to .NET 11 WinForms. The application version is defined by the `<Version>` property in `src/ChessMess.csproj`. Tournament data uses `System.Text.Json`, and schedule PDFs are generated with PDFsharp-GDI.

## Build and run

```powershell
dotnet build ChessMess.sln
dotnet run --project src\ChessMess.csproj
```

The WinForms project targets `net11.0-windows`. `src/global.json` selects the .NET 11 SDK.

## Tests

The MSTest project can be run with:

```powershell
dotnet test src\Tests\ChessMess.Tests.csproj
```

## Save files

Saving writes indented JSON with `clubs`, `participants`, `results`, and `games`. Loading accepts this JSON format, older JSON participant categories stored as numbers, and the original semicolon-delimited text format (`clubs`, `participants`, `results` sections). New saves use JSON.

## Printing table schedules

Use **Toernooi → Tafelindeling afdrukken** to export a generated round as HTML, PDF, or both. Each output contains one page per table and can be printed from a browser or PDF reader.

Edit the global print explanation using **Instellingen → Afdruktoelichting**. The setting is stored locally in the user's application data and applies to all future HTML and PDF exports without rebuilding.
