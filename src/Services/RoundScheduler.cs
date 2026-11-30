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

    private List<RoundGame> BuildGames(int round, IReadOnlyList<Participant> sorted)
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

            var subrounds = new[]
            {
                new[] { (0, 1), (2, 3) },
                new[] { (0, 2), (1, 3) },
                new[] { (0, 3), (1, 2) }
            };

            foreach (var subround in subrounds)
                foreach (var (first, second) in subround)
                    games.Add(CreateGame(round, table, seats[first], seats[second], games));
        }

        return games;
    }

    private RoundGame CreateGame(int round, int table, int firstId, int secondId, IReadOnlyCollection<RoundGame> generatedGames)
    {
        if (firstId > 0 && secondId > 0)
        {
            var previousMeeting = generatedGames
                .Concat(state.RoundGames)
                .LastOrDefault(game =>
                    game.ParticipantOneId > 0 &&
                    game.ParticipantTwoId > 0 &&
                    ((game.ParticipantOneId == firstId && game.ParticipantTwoId == secondId) ||
                     (game.ParticipantOneId == secondId && game.ParticipantTwoId == firstId)));

            int whiteId;
            int blackId;
            if (previousMeeting != null)
            {
                // Alternate colors whenever these two players meet again.
                whiteId = previousMeeting.ParticipantOneId == firstId ? secondId : firstId;
                blackId = whiteId == firstId ? secondId : firstId;
            }
            else
            {
                whiteId = firstId;
                blackId = secondId;

                var knownGames = generatedGames.Concat(state.RoundGames);
                int firstWhiteCount = knownGames.Count(game => game.ParticipantOneId == firstId);
                int secondWhiteCount = knownGames.Count(game => game.ParticipantOneId == secondId);
                if (secondWhiteCount < firstWhiteCount)
                    (whiteId, blackId) = (secondId, firstId);
            }

            return new RoundGame(round, table, whiteId, blackId, null, null);
        }

        double firstScore = firstId <= 0 && secondId <= 0 ? 1 : firstId > 0 ? 1 : 0;
        return new RoundGame(round, table, firstId, secondId, firstScore, 1 - firstScore);
    }
}
