using System.Globalization;
using System.Text.Json;
using ChessMess.Models;
using Microsoft.Data.Sqlite;

namespace ChessMess.Services;

internal sealed class TournamentStore
{
    private readonly TournamentState state;

    public TournamentStore(TournamentState state) => this.state = state;

    public void Save(string path)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        EnsureSchema(connection);

        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "DELETE FROM games; DELETE FROM results; DELETE FROM participants; DELETE FROM clubs;");

        foreach (var club in state.Clubs)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO clubs (id, name) VALUES ($id, $name);";
            command.Parameters.AddWithValue("$id", club.Id);
            command.Parameters.AddWithValue("$name", club.Name);
            command.ExecuteNonQuery();
        }

        foreach (var participant in state.Participants)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO participants (id, name, club_id, age) VALUES ($id, $name, $club_id, $age);";
            command.Parameters.AddWithValue("$id", participant.Id);
            command.Parameters.AddWithValue("$name", participant.Name);
            command.Parameters.AddWithValue("$club_id", participant.ClubId);
            command.Parameters.AddWithValue("$age", participant.Age);
            command.ExecuteNonQuery();
        }

        foreach (var result in state.RoundResults)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO results (round, participant_id, score) VALUES ($round, $participant_id, $score);";
            command.Parameters.AddWithValue("$round", result.Round);
            command.Parameters.AddWithValue("$participant_id", result.ParticipantId);
            command.Parameters.AddWithValue("$score", result.Score);
            command.ExecuteNonQuery();
        }

        foreach (var game in state.RoundGames)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO games (round, table_number, participant_one_id, participant_two_id, score_one, score_two)
                VALUES ($round, $table_number, $participant_one_id, $participant_two_id, $score_one, $score_two);
                """;
            command.Parameters.AddWithValue("$round", game.Round);
            command.Parameters.AddWithValue("$table_number", game.TableNumber);
            command.Parameters.AddWithValue("$participant_one_id", game.ParticipantOneId);
            command.Parameters.AddWithValue("$participant_two_id", game.ParticipantTwoId);
            command.Parameters.AddWithValue("$score_one", game.ScoreOne.HasValue ? game.ScoreOne.Value : DBNull.Value);
            command.Parameters.AddWithValue("$score_two", game.ScoreTwo.HasValue ? game.ScoreTwo.Value : DBNull.Value);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public void Load(string path)
    {
        if (!File.Exists(path))
        {
            state.Replace(new(), new(), new(), new());
            return;
        }

        if (IsSqliteFile(path))
        {
            LoadDatabase(path);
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

    private void LoadDatabase(string path)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        EnsureSchema(connection);

        var clubs = new List<Club>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT id, name FROM clubs ORDER BY id;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                clubs.Add(new Club(reader.GetInt32(0), reader.GetString(1)));
        }

        var participants = new List<Participant>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT id, name, club_id, age FROM participants ORDER BY id;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                participants.Add(new Participant(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3)));
        }

        var results = new List<RoundResult>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT round, participant_id, score FROM results ORDER BY rowid;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                results.Add(new RoundResult(reader.GetInt32(0), reader.GetInt32(1), reader.GetDouble(2)));
        }

        var games = new List<RoundGame>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT round, table_number, participant_one_id, participant_two_id, score_one, score_two
                FROM games ORDER BY rowid;
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                games.Add(new RoundGame(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetInt32(2),
                    reader.GetInt32(3),
                    reader.IsDBNull(4) ? null : reader.GetDouble(4),
                    reader.IsDBNull(5) ? null : reader.GetDouble(5)));
            }
        }

        state.Replace(clubs, participants, results, games);
    }

    private static void EnsureSchema(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS clubs (
                id INTEGER PRIMARY KEY,
                name TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS participants (
                id INTEGER PRIMARY KEY,
                name TEXT NOT NULL,
                club_id INTEGER NOT NULL,
                age INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS results (
                round INTEGER NOT NULL,
                participant_id INTEGER NOT NULL,
                score REAL NOT NULL
            );
            CREATE TABLE IF NOT EXISTS games (
                round INTEGER NOT NULL,
                table_number INTEGER NOT NULL,
                participant_one_id INTEGER NOT NULL,
                participant_two_id INTEGER NOT NULL,
                score_one REAL,
                score_two REAL
            );
            """;
        command.ExecuteNonQuery();
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static bool IsSqliteFile(string path)
    {
        var extension = Path.GetExtension(path);
        if (extension.Equals(".db", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".sqlite", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".sqlite3", StringComparison.OrdinalIgnoreCase))
            return true;

        using var stream = File.OpenRead(path);
        Span<byte> header = stackalloc byte[16];
        return stream.Read(header) == header.Length &&
            header.SequenceEqual("SQLite format 3\0"u8);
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
                participants.Add(new Participant(int.Parse(fields[0]), fields[1], int.Parse(fields[2]), age));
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
                ReadAge(participant)));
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
