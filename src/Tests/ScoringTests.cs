using Microsoft.VisualStudio.TestTools.UnitTesting;
using ChessMess.Services;

namespace ChessMess.Tests;

[TestClass]
public sealed class ScoringTests
{
    [TestMethod]
    public void FourSeatRound_HasSixGames()
    {
        var games = TournamentSamples.FourPlayers().GenerateRound(1);
        Assert.AreEqual(6, games.Count);
    }

    [TestMethod]
    public void RecordedGames_TotalScore() =>
        Assert.AreEqual(1.5, TournamentSamples.FourPlayersWithTwoResults().GetTotalScore(1));

    [TestMethod]
    public void RecordedGames_PlayedCount() =>
        Assert.AreEqual(2, TournamentSamples.FourPlayersWithTwoResults().GetPlayedGameCount(1));

    [TestMethod]
    public void InvalidScore_Throws()
    {
        var service = TournamentSamples.FourPlayersWithTwoResults();
        Assert.ThrowsExactly<ArgumentException>(() => service.RecordGameScore(1, 1, 1, 4, 0.25, 0.75));
    }

    [TestMethod]
    public void IncompleteRound_BlocksNextRound()
    {
        var service = TournamentSamples.FourPlayersWithTwoResults();
        Assert.ThrowsExactly<InvalidOperationException>(() => service.GenerateRound(2));
    }

    [TestMethod]
    public void ClubStandings_CountsBothClubs() =>
        Assert.AreEqual(2, TournamentSamples.ClubTie().CurrentClubStandings().Count);

    [TestMethod]
    public void ClubStandings_RanksNorthFirst() =>
        Assert.AreEqual("North", TournamentSamples.ClubTie().CurrentClubStandings()[0].Name);

    [TestMethod]
    public void ClubStandings_PlaceNoClubLastWithoutChangingOtherClubOrder()
    {
        var service = new TournamentService();
        service.AddClub("South");
        service.AddClub("Geen Club");
        service.AddClub("North");

        CollectionAssert.AreEqual(
            new[] { "North", "South", "Geen Club" },
            service.CurrentClubStandings().Select(standing => standing.Name).ToArray());
    }

    [TestMethod]
    public void EditedScore_RecalculatesTotal()
    {
        var service = TournamentSamples.ClubTie();
        double beforeEdit = service.GetTotalScore(1);
        service.EditGameScore(1, 1, 1, 2, 0, 1);
        Assert.AreEqual(beforeEdit - 1, service.GetTotalScore(1));
    }
}
