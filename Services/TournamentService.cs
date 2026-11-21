using System.Text.Json;
using ChessMess.Models;

namespace ChessMess.Services;

public sealed class TournamentService
{
    private readonly List<Club> clubs = new();
    private readonly List<Participant> participants = new();
    private readonly List<RoundResult> roundResults = new();
    private readonly List<RoundGame> roundGames = new();
    private int nextClubId = 1, nextParticipantId = 1;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public IReadOnlyList<Club> Clubs => clubs;
    public IReadOnlyList<Participant> Participants => participants;
    public IReadOnlyList<RoundResult> RoundResults => roundResults;
    public int ClubCount => clubs.Count;
    public int ParticipantCount => participants.Count;
    public int LastGeneratedRound => roundGames.Count == 0 ? 0 : roundGames.Max(g => g.Round);

    public void AddClub(string name) => clubs.Add(new Club(nextClubId++, RequireName(name, "Club name")));
    public void UpdateClub(int id, string name) { var club = FindClub(id) ?? throw new ArgumentException($"Club not found: {id}"); club.Name = RequireName(name, "Club name"); }
    public void RemoveClub(int id) { if (participants.Any(p => p.ClubId == id)) throw new InvalidOperationException("Cannot delete a club that has participants."); if (!clubs.RemoveAll(c => c.Id == id).Equals(1)) throw new ArgumentException($"Club not found: {id}"); }

    public void AddParticipant(string name, int clubId, int age, int number) { RequireRosterEditable(); RequireClub(clubId); _ = CategoryExtensions.FromAge(age); participants.Add(new Participant(nextParticipantId++, RequireName(name, "Participant name"), clubId, age, number)); }
    public void UpdateParticipant(int id, string name, int clubId, int age, int number) { RequireRosterEditable(); var p = FindParticipant(id) ?? throw new ArgumentException($"Participant not found: {id}"); RequireClub(clubId); _ = CategoryExtensions.FromAge(age); p.Name = RequireName(name, "Participant name"); p.ClubId = clubId; p.Age = age; p.Number = number; }
    public void RemoveParticipant(int id) { RequireRosterEditable(); if (participants.RemoveAll(p => p.Id == id) == 0) throw new ArgumentException($"Participant not found: {id}"); roundResults.RemoveAll(r => r.ParticipantId == id); roundGames.RemoveAll(g => g.ParticipantOneId == id || g.ParticipantTwoId == id); }
    public IReadOnlyList<RoundGame> GetRoundGames(int round) => roundGames.Where(g => g.Round == round).ToList();
    public int GetCompletedGameCount(int round) => GetRoundGames(round).Count(g => g.IsComplete);
    public bool IsRoundComplete(int round) { var games = GetRoundGames(round); return games.Count > 0 && games.All(g => g.IsComplete); }
    public bool CanStartNextRound() => LastGeneratedRound < 4 && (LastGeneratedRound == 0 || IsRoundComplete(LastGeneratedRound));

    public IReadOnlyList<RoundGame> GenerateRound(int round)
    {
        if (round < 1 || round > 4) throw new ArgumentException("A tournament has exactly four rounds.");
        var existing = GetRoundGames(round); if (existing.Count > 0) return existing;
        if (round != LastGeneratedRound + 1) throw new InvalidOperationException("Rounds must be generated in order, one at a time.");
        if (participants.Count == 0) throw new InvalidOperationException("Add participants before generating a round.");
        if (!CanStartNextRound()) throw new InvalidOperationException("Complete the previous round before generating this round.");
        var sorted = CurrentStandings(); var games = new List<RoundGame>(); int placeholder = -1;
        int tableCount = (sorted.Count + 3) / 4, perTable = sorted.Count / tableCount, larger = sorted.Count % tableCount, index = 0;
        for (int table = 1; table <= tableCount; table++)
        {
            var seats = new List<int>(); int count = perTable + (table <= larger ? 1 : 0);
            for (int i = 0; i < count; i++) seats.Add(sorted[index++].Id);
            while (seats.Count < 4) seats.Add(placeholder--);
            for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
            {
                int p1 = seats[a], p2 = seats[b]; double? s1 = null, s2 = null;
                if (p1 <= 0 || p2 <= 0) { s1 = p1 <= 0 && p2 <= 0 ? 1 : p1 > 0 ? 1 : 0; s2 = 1 - s1; }
                games.Add(new RoundGame(round, table, p1, p2, s1, s2));
            }
        }
        roundGames.AddRange(games); return games;
    }

    public void RecordGameScore(int round, int table, int p1, int p2, double s1, double s2) => UpdateGameScore(round, table, p1, p2, s1, s2, false);
    public void EditGameScore(int round, int table, int p1, int p2, double s1, double s2) => UpdateGameScore(round, table, p1, p2, s1, s2, true);
    private void UpdateGameScore(int round, int table, int p1, int p2, double s1, double s2, bool edit)
    {
        if (!ValidScore(s1) || !ValidScore(s2) || s1 + s2 != 1) throw new ArgumentException("Each game score must be 0, 0.5, or 1, and the two scores must total 1.");
        int index = roundGames.FindIndex(g => g.Round == round && g.TableNumber == table && g.ParticipantOneId == p1 && g.ParticipantTwoId == p2);
        if (index < 0) throw new ArgumentException("Game not found in the generated round.");
        var game = roundGames[index];
        if (!edit && game.IsComplete) throw new InvalidOperationException("This game already has a result.");
        if (edit && (!game.IsComplete || p1 <= 0 || p2 <= 0)) throw new InvalidOperationException("Only a completed game between participants can be edited.");
        roundGames[index] = game with { ScoreOne = s1, ScoreTwo = s2 }; ValidateCompletedTable(round, table);
    }
    public double GetTableScoreTotal(int round, int table) => GetRoundGames(round).Where(g => g.TableNumber == table && g.IsComplete).Sum(g => g.ScoreOne!.Value + g.ScoreTwo!.Value);
    public int GetPlayedGameCount(int id) => roundGames.Count(g => g.IsComplete && (g.ParticipantOneId == id || g.ParticipantTwoId == id));
    public double GetTotalScore(int id) => roundResults.Where(r => r.ParticipantId == id).Sum(r => r.Score) + roundGames.Where(g => g.IsComplete).Sum(g => g.ParticipantOneId == id ? g.ScoreOne!.Value : g.ParticipantTwoId == id ? g.ScoreTwo!.Value : 0);
    public double GetSolkoffPoints(int id) => roundGames.Where(g => g.IsComplete && (g.ParticipantOneId == id || g.ParticipantTwoId == id)).Sum(g => { int opp = g.ParticipantOneId == id ? g.ParticipantTwoId : g.ParticipantOneId; return opp > 0 ? GetTotalScore(opp) : 0; });
    public double GetSonnebornBergerPoints(int id) => roundGames.Where(g => g.IsComplete && g.ParticipantOneId > 0 && g.ParticipantTwoId > 0 && (g.ParticipantOneId == id || g.ParticipantTwoId == id)).Sum(g => g.ParticipantOneId == id ? g.ScoreOne!.Value * GetTotalScore(g.ParticipantTwoId) : g.ScoreTwo!.Value * GetTotalScore(g.ParticipantOneId));
    public IReadOnlyList<Participant> CurrentStandings() => participants.OrderByDescending(p => p.TotalScore = GetTotalScore(p.Id)).ThenByDescending(p => GetSolkoffPoints(p.Id)).ThenByDescending(p => GetSonnebornBergerPoints(p.Id)).ThenBy(p => p.Category).ThenBy(p => p.Number).ToList();
    public IReadOnlyList<ClubStanding> CurrentClubStandings() => clubs.Select(c => new ClubStanding(c.Id, c.Name, participants.Count(p => p.ClubId == c.Id), participants.Where(p => p.ClubId == c.Id).Sum(p => GetTotalScore(p.Id)))).OrderByDescending(s => s.TotalScore).ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList();
    public IReadOnlyList<IReadOnlyList<Participant>> GeneratePairings(int round) { var groups = new List<IReadOnlyList<Participant>>(); var sorted = CurrentStandings(); for (int i = 0; i < sorted.Count; i += 4) groups.Add(sorted.Skip(i).Take(4).ToList()); return groups; }
    public static string FormatScore(double value) => value == Math.Round(value) ? value.ToString("0", System.Globalization.CultureInfo.InvariantCulture) : value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

    public void SaveToFile(string path)
    {
        var data = new { clubs = clubs.Select(c => new { id = c.Id, name = c.Name }), participants = participants.Select(p => new { id = p.Id, name = p.Name, clubId = p.ClubId, age = p.Age, category = p.Category.ToString(), number = p.Number }), results = roundResults.Select(r => new { round = r.Round, participantId = r.ParticipantId, score = r.Score }), games = roundGames.Select(g => new { round = g.Round, tableNumber = g.TableNumber, participantOneId = g.ParticipantOneId, participantTwoId = g.ParticipantTwoId, scoreOne = g.ScoreOne, scoreTwo = g.ScoreTwo }) };
        File.WriteAllText(path, JsonSerializer.Serialize(data, JsonOptions));
    }
    public void LoadFromFile(string path)
    {
        if (!File.Exists(path)) { ReplaceData(new(), new(), new(), new()); return; }
        string text = File.ReadAllText(path);
        if (text.TrimStart().StartsWith("{")) { LoadJson(text); return; }
        var loadedClubs = new List<Club>(); var loadedParticipants = new List<Participant>(); var loadedResults = new List<RoundResult>(); string section = "";
        foreach (var raw in text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
        {
            var line = raw.TrimEnd(); if (string.IsNullOrWhiteSpace(line)) continue;
            if (line.StartsWith("clubs", StringComparison.Ordinal)) { section = "clubs"; continue; }
            if (line.StartsWith("participants", StringComparison.Ordinal)) { section = "participants"; continue; }
            if (line.StartsWith("results", StringComparison.Ordinal)) { section = "results"; continue; }
            var f = section switch { "clubs" => line.Split(';', 2), "participants" => line.Split(';', 5), _ => line.Split(';', 3) };
            switch (section)
            {
                case "clubs": loadedClubs.Add(new Club(int.Parse(f[0]), f[1])); break;
                case "participants": { int age = CategoryExtensions.RepresentativeAge(int.Parse(f[3])); loadedParticipants.Add(new Participant(int.Parse(f[0]), f[1], int.Parse(f[2]), age, int.Parse(f[4]))); break; }
                case "results": loadedResults.Add(new RoundResult(int.Parse(f[0]), int.Parse(f[1]), double.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture))); break;
                default: throw new InvalidOperationException($"Unknown section in tournament save file: {section}");
            }
        }
        ReplaceData(loadedClubs, loadedParticipants, loadedResults, new());
    }
    private void LoadJson(string text)
    {
        using var doc = JsonDocument.Parse(text); var root = doc.RootElement;
        var cs = root.TryGetProperty("clubs", out var cArray) ? cArray.EnumerateArray().Select(c => new Club(c.GetProperty("id").GetInt32(), c.GetProperty("name").GetString() ?? "")).ToList() : new();
        var ps = new List<Participant>();
        if (root.TryGetProperty("participants", out var pArray)) foreach (var p in pArray.EnumerateArray())
        {
            int age;
            if (p.TryGetProperty("age", out var ageNode) && ageNode.ValueKind == JsonValueKind.Number) age = ageNode.GetInt32();
            else { var cat = p.GetProperty("category"); int numeric = cat.ValueKind == JsonValueKind.Number ? cat.GetInt32() : int.TryParse(cat.GetString(), out int n) ? n : "ABCDE".IndexOf(cat.GetString() ?? "A", StringComparison.Ordinal) + 1; age = CategoryExtensions.RepresentativeAge(numeric); }
            ps.Add(new Participant(p.GetProperty("id").GetInt32(), p.GetProperty("name").GetString() ?? "", p.GetProperty("clubId").GetInt32(), age, p.GetProperty("number").GetInt32()));
        }
        var rs = root.TryGetProperty("results", out var rArray) ? rArray.EnumerateArray().Select(r => new RoundResult(r.GetProperty("round").GetInt32(), r.GetProperty("participantId").GetInt32(), r.GetProperty("score").GetDouble())).ToList() : new();
        var gs = new List<RoundGame>();
        if (root.TryGetProperty("games", out var gArray) && gArray.ValueKind == JsonValueKind.Array) foreach (var g in gArray.EnumerateArray()) gs.Add(new RoundGame(g.GetProperty("round").GetInt32(), g.GetProperty("tableNumber").GetInt32(), g.GetProperty("participantOneId").GetInt32(), g.GetProperty("participantTwoId").GetInt32(), NullableDouble(g, "scoreOne"), NullableDouble(g, "scoreTwo")));
        ReplaceData(cs, ps, rs, gs);
    }
    private static double? NullableDouble(JsonElement e, string key) => !e.TryGetProperty(key, out var v) || v.ValueKind == JsonValueKind.Null ? null : v.GetDouble();
    private void ReplaceData(List<Club> cs, List<Participant> ps, List<RoundResult> rs, List<RoundGame> gs) { clubs.Clear(); clubs.AddRange(cs); participants.Clear(); participants.AddRange(ps); roundResults.Clear(); roundResults.AddRange(rs); roundGames.Clear(); roundGames.AddRange(gs); nextClubId = clubs.Select(c => c.Id).DefaultIfEmpty().Max() + 1; nextParticipantId = participants.Select(p => p.Id).DefaultIfEmpty().Max() + 1; }
    private void ValidateCompletedTable(int round, int table) { var games = GetRoundGames(round).Where(g => g.TableNumber == table).ToList(); if (games.Count == 6 && games.All(g => g.IsComplete) && games.Sum(g => g.ScoreOne!.Value + g.ScoreTwo!.Value) != 6) throw new InvalidOperationException("A completed table must have a total score of 6."); }
    private void RequireRosterEditable() { if (roundGames.Count > 0) throw new InvalidOperationException("The participant list cannot be changed after a round has been generated."); }
    private static string RequireName(string name, string field) => string.IsNullOrWhiteSpace(name) ? throw new ArgumentException($"{field} cannot be empty.") : name.Trim();
    private static bool ValidScore(double score) => score is 0 or 0.5 or 1;
    private Club? FindClub(int id) => clubs.FirstOrDefault(c => c.Id == id);
    private Participant? FindParticipant(int id) => participants.FirstOrDefault(p => p.Id == id);
    private void RequireClub(int id) { if (FindClub(id) is null) throw new ArgumentException($"Club not found: {id}"); }
    public sealed record ClubStanding(int Id, string Name, int ParticipantCount, double TotalScore);
}

