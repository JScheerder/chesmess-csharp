using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChessMess.Tests;

[TestClass]
public sealed class TournamentProgressTests
{
    [TestMethod]
    public void Roster_IsLockedAfterFirstRound()
    {
        var service = TournamentSamples.TwentyTwoPlayers();
        service.GenerateRound(1);
        Assert.ThrowsExactly<InvalidOperationException>(() => service.UpdateParticipant(1, "Changed", 1, 10, 1));
    }

    [TestMethod]
    public void Round1_Completes() => Assert.IsTrue(TournamentSamples.PlayedThrough(1).IsRoundComplete(1));

    [TestMethod]
    public void Round2_Completes() => Assert.IsTrue(TournamentSamples.PlayedThrough(2).IsRoundComplete(2));

    [TestMethod]
    public void Round3_Completes() => Assert.IsTrue(TournamentSamples.PlayedThrough(3).IsRoundComplete(3));

    [TestMethod]
    public void Round4_Completes() => Assert.IsTrue(TournamentSamples.PlayedThrough(4).IsRoundComplete(4));

    [TestMethod]
    public void AfterFourRounds_FirstPlayerHasTwelveGames() =>
        Assert.AreEqual(12, TournamentSamples.PlayedThrough(4).GetPlayedGameCount(1));

    [TestMethod]
    public void FifthRound_Throws()
    {
        var service = TournamentSamples.PlayedThrough(4);
        Assert.ThrowsExactly<ArgumentException>(() => service.GenerateRound(5));
    }
}
