using System.Net;
using System.Text;
using ChessMess.Models;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Drawing.Layout;
using PdfSharp.Pdf;

namespace ChessMess.Services;

public static class ScheduleExporter
{
    public static void ExportHtml(string path, int round, IReadOnlyList<RoundGame> games, IReadOnlyDictionary<int, string> participantNames, string explanation)
    {
        var pages = BuildPages(games);
        var html = new StringBuilder();
        html.AppendLine("<!doctype html>");
        html.AppendLine("<html lang=\"nl\"><head><meta charset=\"utf-8\">");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.AppendLine("<title>Tafelindeling ronde " + round + "</title>");
        html.AppendLine("""
            <style>
            @page { size: A4 portrait; margin: 14mm; }
            * { box-sizing: border-box; }
            body { font-family: Arial, sans-serif; color: #172033; margin: 0; }
            .table-page { min-height: 265mm; page-break-after: always; break-after: page; padding: 10mm; border: 1px solid #cbd2df; }
            .table-page:last-child { page-break-after: auto; break-after: auto; }
            h1 { font-size: 24pt; margin: 0 0 10mm; }
            table { width: 100%; border-collapse: collapse; table-layout: fixed; font-size: 14pt; }
            th, td { border: 1px solid #718096; padding: 8mm 4mm; text-align: left; overflow-wrap: anywhere; }
            th { background: #edf1f7; }
            th.result, td.result { width: 25%; text-align: center; }
            .explanation { font-size: 11pt; margin-top: 12mm; }
            @media screen {
              body { background: #e6eaf0; padding: 12px; }
              .table-page { background: white; max-width: 190mm; margin: 0 auto 12px; }
            }
            @media print {
              .table-page { border: 0; padding: 0; min-height: 0; }
            }
            </style></head><body>
            """);

        foreach (var page in pages)
        {
            html.Append("<section class=\"table-page\"><h1>Ronde ")
                .Append(round)
                .Append(" · Tafel ")
                .Append(page.TableNumber)
                .AppendLine("</h1><table><thead><tr><th>Wit</th><th class=\"result\">Uitslag</th><th>Zwart</th></tr></thead><tbody>");

            foreach (var game in page.Games)
            {
                html.Append("<tr><td>")
                    .Append(WebUtility.HtmlEncode(NameOf(game.ParticipantOneId, participantNames)))
                    .Append("</td><td class=\"result\">")
                    .Append(WebUtility.HtmlEncode(ResultText(game)))
                    .Append("</td><td>")
                    .Append(WebUtility.HtmlEncode(NameOf(game.ParticipantTwoId, participantNames)))
                    .AppendLine("</td></tr>");
            }
            html.AppendLine("</tbody></table>");
            html.Append("<p class=\"explanation\">")
                .Append(WebUtility.HtmlEncode(explanation))
                .AppendLine("</p></section>");
        }
        html.AppendLine("</body></html>");
        File.WriteAllText(path, html.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public static void ExportPdf(string path, int round, IReadOnlyList<RoundGame> games, IReadOnlyDictionary<int, string> participantNames, string explanationText)
    {
        var pages = BuildPages(games);
        using var document = new PdfDocument();

        var titleFont = new XFont("Arial", 24, XFontStyleEx.Bold);
        var headerFont = new XFont("Arial", 13, XFontStyleEx.Bold);
        var rowFont = new XFont("Arial", 12);
        var explanationFont = new XFont("Arial", 10);
        var linePen = new XPen(XColors.DarkSlateGray, 0.8);
        var headerBrush = new XSolidBrush(XColor.FromArgb(237, 241, 247));

        foreach (var table in pages)
        {
            var page = document.AddPage();
            page.Size = PageSize.A4;
            page.Orientation = PageOrientation.Portrait;
            using var graphics = XGraphics.FromPdfPage(page);

            double margin = 42;
            double width = page.Width.Point - margin * 2;
            double top = 56;
            double headerHeight = 38;
            double rowHeight = 94;
            double firstColumn = width * 0.39;
            double resultColumn = width * 0.22;

            graphics.DrawString($"Ronde {round} · Tafel {table.TableNumber}", titleFont, XBrushes.Black,
                new XRect(margin, 20, width, 32), XStringFormats.TopLeft);

            DrawCell(graphics, "Wit", margin, top, firstColumn, headerHeight, headerFont, headerBrush, linePen, XStringAlignment.Near);
            DrawCell(graphics, "Uitslag", margin + firstColumn, top, resultColumn, headerHeight, headerFont, headerBrush, linePen, XStringAlignment.Center);
            DrawCell(graphics, "Zwart", margin + firstColumn + resultColumn, top, width - firstColumn - resultColumn, headerHeight, headerFont, headerBrush, linePen, XStringAlignment.Near);

            for (int index = 0; index < table.Games.Count; index++)
            {
                var game = table.Games[index];
                double y = top + headerHeight + index * rowHeight;
                DrawCell(graphics, NameOf(game.ParticipantOneId, participantNames), margin, y, firstColumn, rowHeight, rowFont, XBrushes.White, linePen, XStringAlignment.Near);
                DrawCell(graphics, ResultText(game), margin + firstColumn, y, resultColumn, rowHeight, rowFont, XBrushes.White, linePen, XStringAlignment.Center);
                DrawCell(graphics, NameOf(game.ParticipantTwoId, participantNames), margin + firstColumn + resultColumn, y, width - firstColumn - resultColumn, rowHeight, rowFont, XBrushes.White, linePen, XStringAlignment.Near);
            }

            var explanation = new XTextFormatter(graphics);
            explanation.DrawString(explanationText, explanationFont, XBrushes.Black,
                new XRect(margin, top + headerHeight + table.Games.Count * rowHeight + 20, width, page.Height.Point - margin - (top + headerHeight + table.Games.Count * rowHeight + 20)));
        }

        document.Save(path);
    }

    private static IReadOnlyList<TablePage> BuildPages(IReadOnlyList<RoundGame> games)
    {
        if (games.Count == 0)
            throw new ArgumentException("The selected round has no generated table schedule.", nameof(games));

        return games
            .GroupBy(game => game.TableNumber)
            .OrderBy(table => table.Key)
            .Select(table => new TablePage(table.Key, table.ToList()))
            .ToList();
    }

    private static void DrawCell(XGraphics graphics, string text, double x, double y, double width, double height, XFont font, XBrush background, XPen border, XStringAlignment alignment)
    {
        var rectangle = new XRect(x, y, width, height);
        graphics.DrawRectangle(background, rectangle);
        graphics.DrawRectangle(border, rectangle);
        graphics.DrawString(text, font, XBrushes.Black, new XRect(x + 8, y + 6, width - 16, height - 12),
            new XStringFormat { Alignment = alignment, LineAlignment = XLineAlignment.Center });
    }

    private static string NameOf(int participantId, IReadOnlyDictionary<int, string> participantNames) =>
        participantId <= 0 ? "Bye (1 punt)" : participantNames.GetValueOrDefault(participantId, "Onbekend");

    private static string ResultText(RoundGame game) =>
        game.ScoreOne.HasValue && game.ScoreTwo.HasValue
            ? $"{TournamentService.FormatScore(game.ScoreOne.Value)} - {TournamentService.FormatScore(game.ScoreTwo.Value)}"
            : "_____ - _____";

    private sealed record TablePage(int TableNumber, IReadOnlyList<RoundGame> Games);
}
