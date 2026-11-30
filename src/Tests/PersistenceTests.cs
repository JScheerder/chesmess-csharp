using ChessMess.Models;
using ChessMess.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChessMess.Tests;

[TestClass]
public sealed class PersistenceTests
{
    private const string LegacyText = "clubs\n1;Club;Name\nparticipants\n1;Anna;1;2;7\nresults\n1;1;2.0\n";
    private const string NumericCategoryJson = "{\"clubs\":[{\"id\":1,\"name\":\"Club\"}],\"participants\":[{\"id\":1,\"name\":\"Alice\",\"clubId\":1,\"category\":2,\"number\":7}],\"results\":[],\"games\":[]}";

    [TestMethod]
    public void Save_WritesJson() =>
        WithSavedTournament(path => Assert.IsTrue(File.ReadAllText(path).TrimStart().StartsWith('{')));

    [TestMethod]
    public void Load_RestoresClubCount() =>
        WithSavedTournament(path => Assert.AreEqual(1, Load(path).ClubCount));

    [TestMethod]
    public void Load_RestoresParticipantCount() =>
        WithSavedTournament(path => Assert.AreEqual(4, Load(path).ParticipantCount));

    [TestMethod]
    public void Load_RestoresScore() =>
        WithSavedTournament(path => Assert.AreEqual(1.5, Load(path).GetTotalScore(1)));

    [TestMethod]
    public void Load_RestoresGames() =>
        WithSavedTournament(path => Assert.AreEqual(6, Load(path).GetRoundGames(1).Count));

    [TestMethod]
    public void Save_StoresCategoryAsString() =>
        WithSavedTournament(path => Assert.IsTrue(File.ReadAllText(path).Contains("\"category\": \"A\"")));

    [TestMethod]
    public void Save_OmitsObsoleteParticipantNumber() =>
        WithSavedTournament(path => Assert.IsFalse(File.ReadAllText(path).Contains("\"number\":")));

    [TestMethod]
    public void LegacyFile_LoadsClub() =>
        Assert.AreEqual(1, LoadLegacy().ClubCount);

    [TestMethod]
    public void LegacyFile_KeepsNameAfterDelimiter() =>
        Assert.AreEqual("Club;Name", LoadLegacy().Clubs[0].Name);

    [TestMethod]
    public void LegacyFile_MapsNumericCategoryToAge() =>
        Assert.AreEqual(15, LoadLegacy().Participants[0].Age);

    [TestMethod]
    public void LegacyFile_LoadsResult() =>
        Assert.AreEqual(2.0, LoadLegacy().GetTotalScore(1));

    [TestMethod]
    public void OlderJson_MapsNumericCategoryToAge() =>
        Assert.AreEqual(15, LoadNumericCategory().Participants[0].Age);

    [TestMethod]
    public void OlderJson_MapsNumericCategoryToCategoryB() =>
        Assert.AreEqual(Category.B, LoadNumericCategory().Participants[0].Category);

    private static TournamentService Load(string path)
    {
        var loaded = new TournamentService();
        loaded.LoadFromFile(path);
        return loaded;
    }

    private static TournamentService LoadLegacy() => LoadText(LegacyText, ".txt");

    private static TournamentService LoadNumericCategory() => LoadText(NumericCategoryJson, ".json");

    private static TournamentService LoadText(string contents, string extension)
    {
        var path = TempPath(extension);
        try
        {
            File.WriteAllText(path, contents);
            return Load(path);
        }
        finally
        {
            Delete(path);
        }
    }

    private static void WithSavedTournament(Action<string> assert)
    {
        var path = TempPath(".json");
        try
        {
            TournamentSamples.FourPlayersWithTwoResults().SaveToFile(path);
            assert(path);
        }
        finally
        {
            Delete(path);
        }
    }

    private static string TempPath(string extension) =>
        Path.Combine(Path.GetTempPath(), "chesmess-" + Guid.NewGuid().ToString("N") + extension);

    private static void Delete(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}
