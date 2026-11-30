# Chess Mess PRO (C#)

Windows desktop tournament manager migrated to .NET 11 WinForms. The application version is defined by the `<Version>` property in `src/ChessMess.csproj`. It uses only .NET framework libraries and `System.Text.Json`.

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
