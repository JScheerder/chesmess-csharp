using ChessMess.Services;

namespace ChessMess;

internal static class ScorePrintDialog
{
    public static void ShowStandings(IWin32Window owner, TournamentService service) =>
        SavePdf(owner, "ChessMess-Huidige-stand.pdf", "Huidige stand", path =>
        {
            var clubs = service.Clubs.ToDictionary(club => club.Id, club => club.Name);
            ScoreExporter.ExportStandingsPdf(path, service.CurrentStandings(), clubs,
                service.GetPlayedGameCount, service.GetSolkoffPoints, service.GetSonnebornBergerPoints);
        });

    public static void ShowClubStandings(IWin32Window owner, TournamentService service) =>
        SavePdf(owner, "ChessMess-Clubstand.pdf", "Clubstand", path =>
            ScoreExporter.ExportClubStandingsPdf(path, service.CurrentClubStandings()));

    private static void SavePdf(IWin32Window owner, string fileName, string title, Action<string> export)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "PDF-bestand (*.pdf)|*.pdf",
            FileName = fileName,
            DefaultExt = "pdf",
            AddExtension = true
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK)
            return;

        try
        {
            export(dialog.FileName);
            MessageBox.Show(owner, title + " opgeslagen:\n" + dialog.FileName, "Export voltooid",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            FormUi.ShowError(owner, title + " opslaan mislukt: " + ex.Message);
        }
    }
}
