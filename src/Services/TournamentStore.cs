using System.Globalization;
using System.Text.Json;
using ChessMess.Models;

namespace ChessMess.Services;

internal sealed class TournamentStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly TournamentState state;

    public TournamentStore(TournamentState state) => this.state = state;

    public void Save(string path)
    {
        var data = new
        {
            clubs = state.Clubs.Select(club => new { id = club.Id, name = club.Name }),
            participants = state.Participants.Select(participant => new
            {
                id = participant.Id,
                name = participant.Name,
                clubId = participant.ClubId,
                age = participant.Age,
                category = participant.Category.ToString(),
                number = participant.Number
            }),
            results = state.RoundResults.Select(result => new { round = result.Round, participantId = result.ParticipantId, score = result.Score }),
            games = state.RoundGames.Select(game => new
            {
                round = game.Round,
                tableNumber = game.TableNumber,
                participantOneId = game.ParticipantOneId,
                participantTwoId = game.ParticipantTwoId,
                scoreOne = game.ScoreOne,
                scoreTwo = game.ScoreTwo
            })
        };
        File.WriteAllText(path, JsonSerializer.Serialize(data, JsonOptions));
    }

    public void Load(string path)
    {
        if (!File.Exists(path))
        {
            state.Replace(new(), new(), new(), new());
            return;
        }

        string text = File.ReadAllText(path);
        if (text.TrimStart().StartsWith('{'))
        {
            LoadJson(text);
            return;
        }

        LoadLegacy(text);
    }

    private void LoadJson(string text)
    {
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement;
        state.Replace(ReadClubs(root), ReadParticipants(root), ReadResults(root), ReadGames(root));
    }

    private void LoadLegacy(string text)
    {
        var clubs = new List<Club>();
        var participants = new List<Participant>();
        var results = new List<RoundResult>();
        var section = "";

        foreach (var rawLine in text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
        {
            var line = rawLine.TrimEnd();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (line.StartsWith("clubs", StringComparison.Ordinal)) { section = "clubs"; continue; }
            if (line.StartsWith("participants", StringComparison.Ordinal)) { section = "participants"; continue; }
            if (line.StartsWith("results", StringComparison.Ordinal)) { section = "results"; continue; }

            AddLegacyRow(section, line, clubs, participants, results);
        }

        state.Replace(clubs, participants, results, new());
    }

    private static void AddLegacyRow(string section, string line, List<Club> clubs, List<Participant> participants, List<RoundResult> results)
    {
        var fields = section switch
        {
            "clubs" => line.Split(';', 2),
            "participants" => line.Split(';', 5),
            _ => line.Split(';', 3)
        };

        switch (section)
        {
            case "clubs":
                clubs.Add(new Club(int.Parse(fields[0]), fields[1]));
                break;
            case "participants":
                int age = CategoryExtensions.RepresentativeAge(int.Parse(fields[3]));
                participants.Add(new Participant(int.Parse(fields[0]), fields[1], int.Parse(fields[2]), age, int.Parse(fields[4])));
                break;
            case "results":
                results.Add(new RoundResult(int.Parse(fields[0]), int.Parse(fields[1]), double.Parse(fields[2], CultureInfo.InvariantCulture)));
                break;
            default:
                throw new InvalidOperationException($"Unknown section in tournament save file: {section}");
        }
    }

    private static List<Club> ReadClubs(JsonElement root)
    {
        if (!root.TryGetProperty("clubs", out var clubs))
            return new();

        return clubs.EnumerateArray()
            .Select(club => new Club(club.GetProperty("id").GetInt32(), club.GetProperty("name").GetString() ?? ""))
            .ToList();
    }

    private static List<Participant> ReadParticipants(JsonElement root)
    {
        var participants = new List<Participant>();
        if (!root.TryGetProperty("participants", out var array))
            return participants;

        foreach (var participant in array.EnumerateArray())
        {
            participants.Add(new Participant(
                participant.GetProperty("id").GetInt32(),
                participant.GetProperty("name").GetString() ?? "",
                participant.GetProperty("clubId").GetInt32(),
                ReadAge(participant),
                participant.GetProperty("number").GetInt32()));
        }

        return participants;
    }

    private static List<RoundResult> ReadResults(JsonElement root)
    {
        if (!root.TryGetProperty("results", out var results))
            return new();

        return results.EnumerateArray()
            .Select(result => new RoundResult(result.GetProperty("round").GetInt32(), result.GetProperty("participantId").GetInt32(), result.GetProperty("score").GetDouble()))
            .ToList();
    }

    private static List<RoundGame> ReadGames(JsonElement root)
    {
        var games = new List<RoundGame>();
        if (!root.TryGetProperty("games", out var array) || array.ValueKind != JsonValueKind.Array)
            return games;

        foreach (var game in array.EnumerateArray())
        {
            games.Add(new RoundGame(
                game.GetProperty("round").GetInt32(),
                game.GetProperty("tableNumber").GetInt32(),
                game.GetProperty("participantOneId").GetInt32(),
                game.GetProperty("participantTwoId").GetInt32(),
                ReadNullableDouble(game, "scoreOne"),
                ReadNullableDouble(game, "scoreTwo")));
        }

        return games;
    }

    private static int ReadAge(JsonElement participant)
    {
        if (participant.TryGetProperty("age", out var age) && age.ValueKind == JsonValueKind.Number)
            return age.GetInt32();

        var category = participant.GetProperty("category");
        int numeric = category.ValueKind == JsonValueKind.Number
            ? category.GetInt32()
            : int.TryParse(category.GetString(), out int parsed)
                ? parsed
                : "ABCDE".IndexOf(category.GetString() ?? "A", StringComparison.Ordinal) + 1;
        return CategoryExtensions.RepresentativeAge(numeric);
    }

    private static double? ReadNullableDouble(JsonElement element, string key) =>
        !element.TryGetProperty(key, out var value) || value.ValueKind == JsonValueKind.Null ? null : value.GetDouble();
}
