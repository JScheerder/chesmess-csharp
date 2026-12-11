using ChessMess.Services;

namespace ChessMess.Tests;

[TestClass]
public sealed class HundredParticipantTournamentTests
{
    [TestMethod]
    public void OneHundredParticipants_CanCompleteFourRounds()
    {
        var service = new TournamentService();
        for (int club = 1; club <= 4; club++)
            service.AddClub("Club " + club);
        for (int participant = 1; participant <= 100; participant++)
            service.AddParticipant("Player " + participant, ((participant - 1) % 4) + 1, 18);

        for (int round = 1; round <= 4; round++)
        {
            var games = service.GenerateRound(round);
            Assert.AreEqual(150, games.Count, $"Round {round} should contain 150 games.");

            foreach (var game in games.Where(game => !game.IsComplete))
                service.RecordGameScore(round, game.TableNumber, game.ParticipantOneId, game.ParticipantTwoId, 0.5, 0.5);

            Assert.IsTrue(service.IsRoundComplete(round), $"Round {round} should be complete.");
            Assert.AreEqual(150, service.GetCompletedGameCount(round));
        }

        Assert.AreEqual(100, service.CurrentStandings().Count);
        for (int participant = 1; participant <= 100; participant++)
        {
            Assert.AreEqual(12, service.GetPlayedGameCount(participant), $"Participant {participant} should play 12 games.");
            Assert.AreEqual(6, service.GetTotalScore(participant), $"Participant {participant} should score 6 points.");
        }
    }
}
