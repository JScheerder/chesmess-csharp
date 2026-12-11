using ChessMess.Services;
using PdfSharp.Pdf.IO;

namespace ChessMess.Tests;

[TestClass]
public sealed class ScoreExportTests
{
    [TestMethod]
    public void ExportStandingsPdf_PaginatesAtTwentyParticipants()
    {
        var service = new TournamentService();
        service.AddClub("Club");
        for (int number = 1; number <= 41; number++)
            service.AddParticipant("Player " + number, 1, 18);

        string path = TempPath();
        try
        {
            ScoreExporter.ExportStandingsPdf(path, service.CurrentStandings(),
                service.Clubs.ToDictionary(club => club.Id, club => club.Name),
                service.GetPlayedGameCount, service.GetSolkoffPoints, service.GetSonnebornBergerPoints);

            using var pdf = PdfReader.Open(path, PdfDocumentOpenMode.Import);
            Assert.AreEqual(3, pdf.PageCount);
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [TestMethod]
    public void ExportClubStandingsPdf_PaginatesAllClubs()
    {
        var service = new TournamentService();
        for (int number = 1; number <= 21; number++)
            service.AddClub("Club " + number);

        string path = TempPath();
        try
        {
            ScoreExporter.ExportClubStandingsPdf(path, service.CurrentClubStandings());

            using var pdf = PdfReader.Open(path, PdfDocumentOpenMode.Import);
            Assert.AreEqual(2, pdf.PageCount);
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    private static string TempPath() =>
        Path.Combine(Path.GetTempPath(), "chesmess-" + Guid.NewGuid().ToString("N") + ".pdf");

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}
