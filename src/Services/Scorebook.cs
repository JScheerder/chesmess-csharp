using ChessMess.Models;

namespace ChessMess.Services;

internal sealed class Scorebook
{
    private readonly TournamentState state;

    public Scorebook(TournamentState state) => this.state = state;

    public void Record(int round, int table, int firstId, int secondId, double firstScore, double secondScore) =>
        Update(round, table, firstId, secondId, firstScore, secondScore, editing: false);

    public void Edit(int round, int table, int firstId, int secondId, double firstScore, double secondScore) =>
        Update(round, table, firstId, secondId, firstScore, secondScore, editing: true);

    public double TableScoreTotal(int round, int table) =>
        state.GamesInRound(round)
            .Where(game => game.TableNumber == table && game.IsComplete)
            .Sum(game => game.ScoreOne!.Value + game.ScoreTwo!.Value);

    public int PlayedGameCount(int participantId) =>
        state.RoundGames.Count(game => game.IsComplete && Involves(game, participantId));

    public double TotalScore(int participantId) =>
        state.RoundResults.Where(result => result.ParticipantId == participantId).Sum(result => result.Score)
        + state.RoundGames.Where(game => game.IsComplete).Sum(game => ScoreFor(game, participantId));

    public double SolkoffPoints(int participantId) =>
        CompletedGames(participantId).Sum(game =>
        {
            int opponentId = Opponent(game, participantId);
            return opponentId > 0 ? TotalScore(opponentId) : 0;
        });

    public double SonnebornBergerPoints(int participantId) =>
        state.RoundGames
            .Where(game => game.IsComplete && game.ParticipantOneId > 0 && game.ParticipantTwoId > 0 && Involves(game, participantId))
            .Sum(game => ScoreFor(game, participantId) * TotalScore(Opponent(game, participantId)));

    public IReadOnlyList<Participant> CurrentStandings()
    {
        foreach (var participant in state.Participants)
            participant.TotalScore = TotalScore(participant.Id);

        return state.Participants
            .OrderByDescending(participant => participant.TotalScore)
            .ThenByDescending(participant => SolkoffPoints(participant.Id))
            .ThenByDescending(participant => SonnebornBergerPoints(participant.Id))
            .ThenBy(participant => participant.Category)
            .ThenBy(participant => participant.Id)
            .ToList();
    }

    public IReadOnlyList<ClubStanding> CurrentClubStandings() =>
        state.Clubs
            .Select(club => new ClubStanding(
                club.Id,
                club.Name,
                state.Participants.Count(participant => participant.ClubId == club.Id),
                state.Participants.Where(participant => participant.ClubId == club.Id).Sum(participant => TotalScore(participant.Id))))
            .OrderBy(standing => string.Equals(standing.Name, "Geen Club", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(standing => standing.TotalScore)
            .ThenBy(standing => standing.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private void Update(int round, int table, int firstId, int secondId, double firstScore, double secondScore, bool editing)
    {
        if (!IsValidScore(firstScore) || !IsValidScore(secondScore) || firstScore + secondScore != 1)
            throw new ArgumentException("Each game score must be 0, 0.5, or 1, and the two scores must total 1.");

        int index = state.RoundGames.FindIndex(game =>
            game.Round == round && game.TableNumber == table && game.ParticipantOneId == firstId && game.ParticipantTwoId == secondId);
        if (index < 0)
            throw new ArgumentException("Game not found in the generated round.");

        var game = state.RoundGames[index];
        if (!editing && game.IsComplete)
            throw new InvalidOperationException("This game already has a result.");
        if (editing && (!game.IsComplete || firstId <= 0 || secondId <= 0))
            throw new InvalidOperationException("Only a completed game between participants can be edited.");

        state.RoundGames[index] = game with { ScoreOne = firstScore, ScoreTwo = secondScore };
        ValidateCompletedTable(round, table);
    }

    private void ValidateCompletedTable(int round, int table)
    {
        var games = state.GamesInRound(round).Where(game => game.TableNumber == table).ToList();
        if (games.Count == TournamentRules.GamesPerTable
            && games.All(game => game.IsComplete)
            && games.Sum(game => game.ScoreOne!.Value + game.ScoreTwo!.Value) != TournamentRules.PointsPerTable)
            throw new InvalidOperationException("A completed table must have a total score of 6.");
    }

    private IEnumerable<RoundGame> CompletedGames(int participantId) =>
        state.RoundGames.Where(game => game.IsComplete && Involves(game, participantId));

    private static bool Involves(RoundGame game, int participantId) =>
        game.ParticipantOneId == participantId || game.ParticipantTwoId == participantId;

    private static int Opponent(RoundGame game, int participantId) =>
        game.ParticipantOneId == participantId ? game.ParticipantTwoId : game.ParticipantOneId;

    private static double ScoreFor(RoundGame game, int participantId) =>
        game.ParticipantOneId == participantId ? game.ScoreOne!.Value
        : game.ParticipantTwoId == participantId ? game.ScoreTwo!.Value
        : 0;

    private static bool IsValidScore(double score) => score is 0 or 0.5 or 1;
}
