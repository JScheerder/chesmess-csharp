using ChessMess.Models;
using ChessMess.Services;

namespace ChessMess;

internal static class RoundDialog
{
    public static void Show(IWin32Window owner, TournamentService service, int round, bool readOnly, Action refreshStandings, Action<string> setStatus)
    {
        var games = service.GetRoundGames(round);
        if (games.Count == 0)
        {
            FormUi.ShowError(owner, "Er zijn nog geen rondes gegenereerd.");
            return;
        }

        using var form = new Form
        {
            Text = $"Ronde {round}",
            Size = new Size(920, 590),
            StartPosition = FormStartPosition.CenterParent,
            MinimumSize = new Size(760, 450)
        };
        var grid = RoundGrid.Create();
        RoundGrid.Fill(grid, service, games);

        var score = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        score.Items.AddRange(new object[] { "1 - 0", "0,5 - 0,5", "0 - 1" });
        score.SelectedIndex = 1;
        var save = new Button { Text = readOnly ? "Uitslag wijzigen" : "Uitslag opslaan", AutoSize = true };
        var scoreLabel = new Label { AutoSize = true, Padding = new Padding(4, 8, 0, 0) };
        var totals = new Label { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(12, 4, 8, 0) };
        var participantNames = service.Participants.ToDictionary(participant => participant.Id, participant => participant.Name);

        void RefreshTotals() =>
            totals.Text = string.Join("   |   ", games.Select(game => game.TableNumber).Distinct().Select(table =>
                $"Tafel {table}: {TournamentService.FormatScore(service.GetTableScoreTotal(round, table))} / 6"));

        void UpdateScoreSelection()
        {
            if (grid.CurrentRow is not { } row)
                return;

            var game = games[row.Index];
            scoreLabel.Text = $"Score {RoundGrid.NameOf(game.ParticipantOneId, participantNames)} - {RoundGrid.NameOf(game.ParticipantTwoId, participantNames)}:";
            bool real = game.ParticipantOneId > 0 && game.ParticipantTwoId > 0;
            save.Enabled = real && (!readOnly || game.IsComplete);
            score.SelectedIndex = !game.ScoreOne.HasValue ? 1 : game.ScoreOne.Value == 1 ? 0 : game.ScoreOne.Value == 0 ? 2 : 1;
        }

        save.Click += (_, _) =>
        {
            if (grid.CurrentRow == null)
            {
                FormUi.ShowError(form, "Selecteer eerst een partij.");
                return;
            }

            int row = grid.CurrentRow.Index;
            var game = games[row];
            if (game.ParticipantOneId <= 0 || game.ParticipantTwoId <= 0)
            {
                FormUi.ShowError(form, "Bye-partijen worden automatisch verwerkt.");
                return;
            }

            double scoreOne = score.SelectedIndex switch { 0 => 1, 1 => .5, _ => 0 };
            try
            {
                if (readOnly || game.IsComplete)
                    service.EditGameScore(round, game.TableNumber, game.ParticipantOneId, game.ParticipantTwoId, scoreOne, 1 - scoreOne);
                else
                    service.RecordGameScore(round, game.TableNumber, game.ParticipantOneId, game.ParticipantTwoId, scoreOne, 1 - scoreOne);

                grid.Rows[row].Cells[2].Value = TournamentService.FormatScore(scoreOne);
                grid.Rows[row].Cells[3].Value = TournamentService.FormatScore(1 - scoreOne);
                games = service.GetRoundGames(round);
                RefreshTotals();
                refreshStandings();
                UpdateScoreSelection();
                setStatus($"Uitslag opgeslagen voor ronde {round}.");
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                FormUi.ShowError(form, ex.Message);
            }
        };
        grid.SelectionChanged += (_, _) => UpdateScoreSelection();

        var close = new Button { Text = "Sluiten", AutoSize = true };
        close.Click += (_, _) => form.Close();
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(8)
        };
        actions.Controls.Add(scoreLabel);
        actions.Controls.Add(score);
        actions.Controls.Add(save);
        actions.Controls.Add(close);
        form.Controls.Add(grid);
        form.Controls.Add(totals);
        form.Controls.Add(actions);
        RefreshTotals();
        UpdateScoreSelection();
        form.ShowDialog(owner);
    }
}
