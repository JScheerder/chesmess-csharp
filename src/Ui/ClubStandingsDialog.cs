using ChessMess.Services;

namespace ChessMess;

internal static class ClubStandingsDialog
{
    public static void Show(IWin32Window owner, TournamentService service)
    {
        using var form = new Form
        {
            Text = "Clubstand",
            Size = new Size(650, 440),
            StartPosition = FormStartPosition.CenterParent
        };
        var grid = FormUi.NewGrid();
        grid.Columns.Add("rank", "Positie");
        grid.Columns.Add("name", "Club");
        grid.Columns.Add("participants", "Deelnemers");
        grid.Columns.Add("score", "Totaalscore");
        int rank = 1;
        foreach (var standing in service.CurrentClubStandings())
            grid.Rows.Add(rank++, standing.Name, standing.ParticipantCount, TournamentService.FormatScore(standing.TotalScore));
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8)
        };
        var print = new Button { Text = "Afdrukken (PDF)", AutoSize = true };
        print.Click += (_, _) => ScorePrintDialog.ShowClubStandings(form, service);
        actions.Controls.Add(print);
        form.Controls.Add(grid);
        form.Controls.Add(actions);
        form.ShowDialog(owner);
    }
}
