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

    private static IReadOnlyList<RoundGame> GeneratedRound() =>
        TournamentSamples.TwentyTwoPlayers().GenerateRound(1);
}
