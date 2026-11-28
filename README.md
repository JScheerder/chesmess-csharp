# Chess Mess PRO (C#)

Windows desktop tournament manager migrated to .NET 7 WinForms. Application version: **2.0.0**. It uses only .NET framework libraries and `System.Text.Json`.

## Build and run

```powershell
dotnet build ChessMess.sln
dotnet run --project src\ChessMess.csproj
```

The WinForms project targets `net7.0-windows` and sets `EnableWindowsTargeting` so the installed .NET 7 SDK can build it.

## Tests

The package-free core behavior test harness can be run with:

```powershell
dotnet run --project src\Tests\ChessMess.Tests.csproj
```

## Save files

Saving writes indented JSON with `clubs`, `participants`, `results`, and `games`. Loading accepts this JSON format, older JSON participant categories stored as numbers, and the original semicolon-delimited text format (`clubs`, `participants`, `results` sections). New saves use JSON.
