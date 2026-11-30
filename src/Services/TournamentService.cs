using System.Globalization;
using ChessMess.Models;

namespace ChessMess.Services;

public sealed class TournamentService
{
    private readonly TournamentState state = new();
    private readonly Roster roster;
    private readonly Scorebook scores;
    private readonly RoundScheduler rounds;
    private readonly TournamentStore store;

    public TournamentService()
    {
        roster = new Roster(state);
        scores = new Scorebook(state);
        rounds = new RoundScheduler(state, scores);
        store = new TournamentStore(state);
    }

    public IReadOnlyList<Club> Clubs => state.Clubs;
    public IReadOnlyList<Participant> Participants => state.Participants;
    public IReadOnlyList<RoundResult> RoundResults => state.RoundResults;
    public int ClubCount => state.Clubs.Count;
    public int ParticipantCount => state.Participants.Count;
    public int LastGeneratedRound => rounds.LastGeneratedRound;

    public void AddClub(string name) => roster.AddClub(name);
    public void UpdateClub(int id, string name) => roster.UpdateClub(id, name);
    public void RemoveClub(int id) => roster.RemoveClub(id);

    public void AddParticipant(string name, int clubId, int age, int number) => roster.AddParticipant(name, clubId, age, number);
    public void UpdateParticipant(int id, string name, int clubId, int age, int number) => roster.UpdateParticipant(id, name, clubId, age, number);
    public void RemoveParticipant(int id) => roster.RemoveParticipant(id);

    public IReadOnlyList<RoundGame> GetRoundGames(int round) => rounds.GamesInRound(round);
    public int GetCompletedGameCount(int round) => rounds.CompletedGameCount(round);
    public bool IsRoundComplete(int round) => rounds.IsRoundComplete(round);
    public bool CanStartNextRound() => rounds.CanStartNextRound();
    public IReadOnlyList<RoundGame> GenerateRound(int round) => rounds.GenerateRound(round);
    public IReadOnlyList<IReadOnlyList<Participant>> GeneratePairings(int round) => rounds.GeneratePairings(round);

    public void RecordGameScore(int round, int table, int participantOneId, int participantTwoId, double scoreOne, double scoreTwo) =>
        scores.Record(round, table, participantOneId, participantTwoId, scoreOne, scoreTwo);

    public void EditGameScore(int round, int table, int participantOneId, int participantTwoId, double scoreOne, double scoreTwo) =>
        scores.Edit(round, table, participantOneId, participantTwoId, scoreOne, scoreTwo);

    public double GetTableScoreTotal(int round, int table) => scores.TableScoreTotal(round, table);
    public int GetPlayedGameCount(int participantId) => scores.PlayedGameCount(participantId);
    public double GetTotalScore(int participantId) => scores.TotalScore(participantId);
    public double GetSolkoffPoints(int participantId) => scores.SolkoffPoints(participantId);
    public double GetSonnebornBergerPoints(int participantId) => scores.SonnebornBergerPoints(participantId);
    public IReadOnlyList<Participant> CurrentStandings() => scores.CurrentStandings();
    public IReadOnlyList<ClubStanding> CurrentClubStandings() => scores.CurrentClubStandings();

    public static string FormatScore(double value) =>
        value == Math.Round(value)
            ? value.ToString("0", CultureInfo.InvariantCulture)
            : value.ToString("0.0", CultureInfo.InvariantCulture);

    public void SaveToFile(string path) => store.Save(path);
    public void LoadFromFile(string path) => store.Load(path);
}
