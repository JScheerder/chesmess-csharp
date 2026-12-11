using ChessMess.Models;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Pdf;

namespace ChessMess.Services;

public static class ScoreExporter
{
    private const int RowsPerPage = 20;

    public static void ExportStandingsPdf(string path, IReadOnlyList<Participant> standings, IReadOnlyDictionary<int, string> clubNames,
        Func<int, int> playedGameCount, Func<int, double> solkoffPoints, Func<int, double> sonnebornBergerPoints)
    {
        var rows = standings.Select((participant, index) => new[]
        {
            (index + 1).ToString(),
            participant.Name,
            clubNames.GetValueOrDefault(participant.ClubId, "-"),
            participant.Category.ToString(),
            playedGameCount(participant.Id).ToString(),
            TournamentService.FormatScore(participant.TotalScore),
            TournamentService.FormatScore(solkoffPoints(participant.Id)),
            TournamentService.FormatScore(sonnebornBergerPoints(participant.Id))
        }).ToList();

        ExportPdf(path, "Huidige stand", new[] { "#", "Naam", "Club", "Cat.", "Partijen", "Totaal", "Solkoff", "Sonneborn-Berger" },
            new[] { 34d, 170d, 130d, 42d, 60d, 60d, 80d, 202d }, rows);
    }

    public static void ExportClubStandingsPdf(string path, IReadOnlyList<ClubStanding> standings)
    {
        var rows = standings.Select((standing, index) => new[]
        {
            (index + 1).ToString(),
            standing.Name,
            standing.ParticipantCount.ToString(),
            TournamentService.FormatScore(standing.TotalScore)
        }).ToList();

        ExportPdf(path, "Clubstand", new[] { "Positie", "Club", "Deelnemers", "Totaalscore" },
            new[] { 70d, 420d, 130d, 158d }, rows);
    }

    private static void ExportPdf(string path, string title, IReadOnlyList<string> headers, IReadOnlyList<double> columnWidths,
        IReadOnlyList<string[]> rows)
    {
        using var document = new PdfDocument();
        var titleFont = new XFont("Arial", 20, XFontStyleEx.Bold);
        var headerFont = new XFont("Arial", 9, XFontStyleEx.Bold);
        var rowFont = new XFont("Arial", 9);
        var linePen = new XPen(XColors.DarkSlateGray, 0.6);
        var headerBrush = new XSolidBrush(XColor.FromArgb(237, 241, 247));
        var pages = rows.Chunk(RowsPerPage).ToList();
        if (pages.Count == 0)
            pages.Add(Array.Empty<string[]>());

        foreach (var pageRows in pages)
        {
            var page = document.AddPage();
            page.Size = PageSize.A4;
            page.Orientation = PageOrientation.Landscape;
            using var graphics = XGraphics.FromPdfPage(page);

            const double margin = 32;
            const double top = 58;
            const double headerHeight = 28;
            const double rowHeight = 23;
            double x = margin;
            double y = top;

            graphics.DrawString(title, titleFont, XBrushes.Black, new XRect(margin, 20, page.Width.Point - margin * 2, 30), XStringFormats.TopLeft);
            for (int column = 0; column < headers.Count; column++)
            {
                DrawCell(graphics, headers[column], x, y, columnWidths[column], headerHeight, headerFont, headerBrush, linePen);
                x += columnWidths[column];
            }

            y += headerHeight;
            foreach (var row in pageRows)
            {
                x = margin;
                for (int column = 0; column < row.Length; column++)
                {
                    DrawCell(graphics, row[column], x, y, columnWidths[column], rowHeight, rowFont, XBrushes.White, linePen);
                    x += columnWidths[column];
                }
                y += rowHeight;
            }
        }

        document.Save(path);
    }

    private static void DrawCell(XGraphics graphics, string text, double x, double y, double width, double height, XFont font, XBrush background, XPen border)
    {
        var rectangle = new XRect(x, y, width, height);
        graphics.DrawRectangle(background, rectangle);
        graphics.DrawRectangle(border, rectangle);
        var formatter = new XTextFormatter(graphics);
        formatter.DrawString(text, font, XBrushes.Black, new XRect(x + 5, y + 3, width - 10, height - 6),
            XStringFormats.TopLeft);
    }
}
