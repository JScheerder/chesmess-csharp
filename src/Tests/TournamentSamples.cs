using ChessMess.Services;

namespace ChessMess.Tests;

internal static class TournamentSamples
{
    public static TournamentService FourPlayers()
    {
        var service = new TournamentService();
        service.AddClub("Club");
        for (int number = 1; number <= 4; number++)
            service.AddParticipant($"Player {number}", 1, 18, number);
        return service;
    }

    public static TournamentService FourPlayersWithTwoResults()
    {
        var service = FourPlayers();
        service.GenerateRound(1);
        RecordPairResult(service, 1, 2, 1, 0);
        RecordPairResult(service, 1, 3, 0.5, 0.5);
        return service;
    }

    public static TournamentService ClubTie()
    {
        var service = new TournamentService();
        service.AddClub("North");
        service.AddClub("South");
        service.AddParticipant("A", 1, 18, 1);
        service.AddParticipant("B", 1, 18, 2);
        service.AddParticipant("C", 2, 18, 3);
        service.GenerateRound(1);
        RecordPairResult(service, 1, 2, 1, 0);
        RecordPairResult(service, 1, 3, 0.5, 0.5);
        RecordPairResult(service, 2, 3, 1, 0);
        return service;
    }

    public static TournamentService NinePlayers()
    {
        var service = new TournamentService();
        service.AddClub("C");
        for (int number = 0; number < 9; number++)
            service.AddParticipant("P" + number, 1, 10, number);
        return service;
    }

    public static TournamentService TwentyTwoPlayers()
    {
        var service = new TournamentService();
        service.AddClub("C");
        for (int number = 1; number <= 22; number++)
            service.AddParticipant("P" + number, 1, 10, number);
        return service;
    }

    public static TournamentService PlayedThrough(int round)
    {
        var service = TwentyTwoPlayers();
        service.GenerateRound(1);
        for (int current = 1; current <= round; current++)
        {
            foreach (var game in service.GetRoundGames(current).Where(game => !game.IsComplete))
                service.RecordGameScore(current, game.TableNumber, game.ParticipantOneId, game.ParticipantTwoId, 0.5, 0.5);
            if (current < round)
                service.GenerateRound(current + 1);
        }

        return service;
    }

    private static void RecordPairResult(TournamentService service, int participantOneId, int participantTwoId, double scoreOne, double scoreTwo)
    {
        var game = service.GetRoundGames(1).Single(game =>
            (game.ParticipantOneId == participantOneId && game.ParticipantTwoId == participantTwoId) ||
            (game.ParticipantOneId == participantTwoId && game.ParticipantTwoId == participantOneId));

        if (game.ParticipantOneId == participantOneId)
            service.RecordGameScore(1, game.TableNumber, game.ParticipantOneId, game.ParticipantTwoId, scoreOne, scoreTwo);
        else
            service.RecordGameScore(1, game.TableNumber, game.ParticipantOneId, game.ParticipantTwoId, scoreTwo, scoreOne);
    }
}
