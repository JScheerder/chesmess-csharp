using ChessMess.Models;

namespace ChessMess.Services;

internal sealed class RoundScheduler
{
    private readonly TournamentState state;
    private readonly Scorebook scores;

    public RoundScheduler(TournamentState state, Scorebook scores)
    {
        this.state = state;
        this.scores = scores;
    }

    public int LastGeneratedRound => state.LastGeneratedRound;

    public IReadOnlyList<RoundGame> GamesInRound(int round) => state.GamesInRound(round);

    public int CompletedGameCount(int round) => GamesInRound(round).Count(game => game.IsComplete);

    public bool IsRoundComplete(int round)
    {
        var games = GamesInRound(round);
        return games.Count > 0 && games.All(game => game.IsComplete);
    }

    public bool CanStartNextRound() =>
        LastGeneratedRound < TournamentRules.RoundCount && (LastGeneratedRound == 0 || IsRoundComplete(LastGeneratedRound));

    public IReadOnlyList<RoundGame> GenerateRound(int round)
    {
        if (round < 1 || round > TournamentRules.RoundCount)
            throw new ArgumentException("A tournament has exactly four rounds.");

        var existing = GamesInRound(round);
        if (existing.Count > 0)
            return existing;

        if (round != LastGeneratedRound + 1)
            throw new InvalidOperationException("Rounds must be generated in order, one at a time.");

        if (state.Participants.Count == 0)
            throw new InvalidOperationException("Add participants before generating a round.");

        if (!CanStartNextRound())
            throw new InvalidOperationException("Complete the previous round before generating this round.");

        var games = BuildGames(round, scores.CurrentStandings());
        state.RoundGames.AddRange(games);
        return games;
    }

    public IReadOnlyList<IReadOnlyList<Participant>> GeneratePairings(int round)
    {
        // Groups follow the current standings. The round is part of the caller's contract and does not change the grouping.
        _ = round;
        var groups = new List<IReadOnlyList<Participant>>();
        var sorted = scores.CurrentStandings();
        for (int index = 0; index < sorted.Count; index += TournamentRules.SeatsPerTable)
            groups.Add(sorted.Skip(index).Take(TournamentRules.SeatsPerTable).ToList());
        return groups;
    }

    private static List<RoundGame> BuildGames(int round, IReadOnlyList<Participant> sorted)
    {
        var games = new List<RoundGame>();
        int byeId = -1;
        int tableCount = (sorted.Count + TournamentRules.SeatsPerTable - 1) / TournamentRules.SeatsPerTable;
        int baseSize = sorted.Count / tableCount;
        int largerTables = sorted.Count % tableCount;
        int index = 0;

        for (int table = 1; table <= tableCount; table++)
        {
            int seatCount = baseSize + (table <= largerTables ? 1 : 0);
            var seats = new List<int>(TournamentRules.SeatsPerTable);
            for (int seat = 0; seat < seatCount; seat++)
                seats.Add(sorted[index++].Id);

            while (seats.Count < TournamentRules.SeatsPerTable)
                seats.Add(byeId--);

            for (int first = 0; first < TournamentRules.SeatsPerTable; first++)
            {
                for (int second = first + 1; second < TournamentRules.SeatsPerTable; second++)
                    games.Add(CreateGame(round, table, seats[first], seats[second]));
            }
        }

        return games;
    }

    private static RoundGame CreateGame(int round, int table, int firstId, int secondId)
    {
        if (firstId > 0 && secondId > 0)
            return new RoundGame(round, table, firstId, secondId, null, null);

        double firstScore = firstId <= 0 && secondId <= 0 ? 1 : firstId > 0 ? 1 : 0;
        return new RoundGame(round, table, firstId, secondId, firstScore, 1 - firstScore);
    }
}
