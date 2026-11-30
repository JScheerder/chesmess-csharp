using System.Text;
using System.Text.Json;

namespace ChessMess.Services;

public sealed class SchedulePrintSettingsStore
{
    public const string DefaultExplanation = "Toelichting: De uitslag kan worden ingevuld op het scoreformulier. De uitslag wordt pas definitief na goedkeuring van de wedstrijdleider.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string path;

    public SchedulePrintSettingsStore()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChessMess", "settings.json"))
    {
    }

    public SchedulePrintSettingsStore(string path) =>
        this.path = string.IsNullOrWhiteSpace(path) ? throw new ArgumentException("A settings path is required.", nameof(path)) : path;

    public string LoadExplanation()
    {
        if (!File.Exists(path))
            return DefaultExplanation;

        try
        {
            var settings = JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(path), JsonOptions)
                ?? throw new InvalidDataException("The schedule settings file is empty.");
            if (string.IsNullOrWhiteSpace(settings.ScheduleExplanation))
                throw new InvalidDataException("The schedule explanation in the settings file cannot be empty.");

            return settings.ScheduleExplanation;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The schedule settings file contains invalid JSON.", ex);
        }
    }

    public void SaveExplanation(string explanation)
    {
        if (string.IsNullOrWhiteSpace(explanation))
            throw new ArgumentException("The schedule explanation cannot be empty.", nameof(explanation));

        var directory = Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException("The settings file must have a parent directory.");
        Directory.CreateDirectory(directory);
        File.WriteAllText(path, JsonSerializer.Serialize(new SettingsFile(explanation.Trim()), JsonOptions),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private sealed record SettingsFile(string ScheduleExplanation);
}
