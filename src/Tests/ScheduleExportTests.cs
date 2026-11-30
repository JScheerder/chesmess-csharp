using ChessMess.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PdfSharp.Pdf.IO;

namespace ChessMess.Tests;

[TestClass]
public sealed class ScheduleExportTests
{
    [TestMethod]
    public void ExportsHtmlAndPdf_WithOnePagePerTable()
    {
        var service = TournamentSamples.TwentyTwoPlayers();
        var games = service.GenerateRound(1);
        var names = service.Participants.ToDictionary(participant => participant.Id, participant => participant.Name);
        string explanation = "Toelichting: Testuitleg voor alle tafelbladen.";
        string htmlPath = TempPath(".html");
        string pdfPath = TempPath(".pdf");

        try
        {
            ScheduleExporter.ExportHtml(htmlPath, 1, games, names, explanation);
            ScheduleExporter.ExportPdf(pdfPath, 1, games, names, explanation);

            string html = File.ReadAllText(htmlPath);
            Assert.AreEqual(6, CountOccurrences(html, "<section class=\"table-page\">"));
            Assert.IsTrue(html.Contains("break-after: page"));
            Assert.IsTrue(html.Contains("Tafel 6"));
            Assert.IsTrue(html.Contains(explanation));
            Assert.AreEqual(6, CountOccurrences(html, explanation));

            using var pdf = PdfReader.Open(pdfPath, PdfDocumentOpenMode.Import);
            Assert.AreEqual(6, pdf.PageCount);
        }
        finally
        {
            DeleteIfExists(htmlPath);
            DeleteIfExists(pdfPath);
        }
    }

    [TestMethod]
    public void ExportHtml_EncodesParticipantNames()
    {
        var games = TournamentSamples.FourPlayers().GenerateRound(1);
        var names = new Dictionary<int, string> { [1] = "A < B & C" };
        string path = TempPath(".html");

        try
        {
            ScheduleExporter.ExportHtml(path, 1, games, names, SchedulePrintSettingsStore.DefaultExplanation);

            string html = File.ReadAllText(path);
            Assert.IsTrue(html.Contains("A &lt; B &amp; C"));
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    private static int CountOccurrences(string text, string value)
    {
        int count = 0;
        int next = 0;
        while ((next = text.IndexOf(value, next, StringComparison.Ordinal)) >= 0)
        {
            count++;
            next += value.Length;
        }

        return count;
    }

    private static string TempPath(string extension) =>
        Path.Combine(Path.GetTempPath(), "chesmess-" + Guid.NewGuid().ToString("N") + extension);

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}
