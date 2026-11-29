using ChessMess.Models;
using ChessMess.Services;

namespace ChessMess;

internal static class RoundGrid
{
    public static DataGridView Create()
    {
        var grid = FormUi.NewGrid();
        grid.Columns.Add("table", "Tafel");
        grid.Columns.Add("p1", "Speler 1");
        grid.Columns.Add("s1", "Score 1");
        grid.Columns.Add("s2", "Score 2");
        grid.Columns.Add("p2", "Speler 2");
        return grid;
    }

    public static void Fill(DataGridView grid, TournamentService service, IEnumerable<RoundGame> games)
    {
        grid.Rows.Clear();
        var names = service.Participants.ToDictionary(participant => participant.Id, participant => participant.Name);
        foreach (var game in games)
        {
            grid.Rows.Add(
                game.TableNumber,
                NameOf(game.ParticipantOneId, names),
                ScoreText(game.ScoreOne),
                ScoreText(game.ScoreTwo),
                NameOf(game.ParticipantTwoId, names));
        }
    }

    public static string NameOf(int id, IReadOnlyDictionary<int, string> names) =>
        id <= 0 ? "Bye (1 punt)" : names.GetValueOrDefault(id, "Onbekend");

    private static string ScoreText(double? score) =>
        score.HasValue ? TournamentService.FormatScore(score.Value) : "";
}
