using ChessMess.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChessMess.Tests;

[TestClass]
public sealed class PairingTests
{
    [TestMethod]
    public void NinePlayers_MakeThreeGroups() =>
        Assert.AreEqual(3, TournamentSamples.NinePlayers().GeneratePairings(1).Count);

    [TestMethod]
    public void SecondGroup_HasFourPlayers() =>
        Assert.AreEqual(4, TournamentSamples.NinePlayers().GeneratePairings(1)[1].Count);

    [TestMethod]
    public void TwentyTwoPlayers_HaveThirtySixGames()
    {
        var games = GeneratedRound();
        Assert.AreEqual(36, games.Count);
    }

    [TestMethod]
    public void TwentyTwoPlayers_HaveSixTables()
    {
        var games = GeneratedRound();
        Assert.AreEqual(6, games.Select(game => game.TableNumber).Distinct().Count());
    }

    [TestMethod]
    public void EachTable_HasThreeSubroundsOfDisjointGames()
    {
        var games = GeneratedRound();

        foreach (var table in games.GroupBy(game => game.TableNumber))
        {
            var tableGames = table.ToList();
            Assert.AreEqual(6, tableGames.Count);

            for (int index = 0; index < tableGames.Count; index += 2)
            {
                var firstGamePlayers = new[] { tableGames[index].ParticipantOneId, tableGames[index].ParticipantTwoId };
                var secondGamePlayers = new[] { tableGames[index + 1].ParticipantOneId, tableGames[index + 1].ParticipantTwoId };
                Assert.IsFalse(firstGamePlayers.Intersect(secondGamePlayers).Any(),
                    $"Table {table.Key}, subround {index / 2 + 1} contains a player in both games.");
            }
        }
    }

    [TestMethod]
    public void LastTable_HasThreeRealGames()
    {
        var games = GeneratedRound();
        Assert.AreEqual(3, games.Count(game => game.TableNumber == 6 && game.ParticipantOneId > 0 && game.ParticipantTwoId > 0));
    }

    [TestMethod]
    public void Bye_AwardsOnePoint()
    {
        var service = TournamentSamples.TwentyTwoPlayers();
        service.GenerateRound(1);
        Assert.AreEqual(1.0, service.GetTotalScore(21));
    }

    [TestMethod]
    public void FirstMeeting_PutsFirstSeatedPlayerOnWhite()
    {
        var service = TournamentSamples.FourPlayers();
        var games = service.GenerateRound(1);
        var game = games.Single(game =>
            (game.ParticipantOneId == 1 && game.ParticipantTwoId == 2) ||
            (game.ParticipantOneId == 2 && game.ParticipantTwoId == 1));

        Assert.AreEqual(1, game.ParticipantOneId);
        Assert.AreEqual(2, game.ParticipantTwoId);
    }

    [TestMethod]
    public void ConsecutiveGames_AlternateTheFirstMentionedPlayer()
    {
        var service = TournamentSamples.FourPlayers();
        var games = service.GenerateRound(1);

        var firstGame = games[0];
        var secondGame = games[1];

        Assert.AreEqual(1, firstGame.ParticipantOneId);
        Assert.AreEqual(3, secondGame.ParticipantOneId);
    }

    [TestMethod]
    public void RepeatedMeeting_SwapsWhiteAndBlack()
    {
        var service = TournamentSamples.FourPlayers();
        var firstRound = service.GenerateRound(1);
        foreach (var game in firstRound)
            service.RecordGameScore(1, game.TableNumber, game.ParticipantOneId, game.ParticipantTwoId, 0.5, 0.5);

        var secondRound = service.GenerateRound(2);
        var repeatedGame = secondRound.Single(game =>
            (game.ParticipantOneId == 1 && game.ParticipantTwoId == 2) ||
            (game.ParticipantOneId == 2 && game.ParticipantTwoId == 1));

        Assert.AreEqual(2, repeatedGame.ParticipantOneId);
        Assert.AreEqual(1, repeatedGame.ParticipantTwoId);
    }

    private static IReadOnlyList<RoundGame> GeneratedRound() =>
        TournamentSamples.TwentyTwoPlayers().GenerateRound(1);
}
