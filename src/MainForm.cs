using System.Reflection;
using ChessMess.Services;

namespace ChessMess;

public sealed class MainForm : Form
{
    private static readonly string Version = GetProductVersion();
    private readonly TournamentService service = new();
    private readonly SchedulePrintSettingsStore printSettings = new();
    private readonly DataGridView standings = FormUi.NewGrid();
    private string scheduleExplanation = SchedulePrintSettingsStore.DefaultExplanation;
    private readonly Label status = new() { AutoSize = true, ForeColor = Color.DimGray, Padding = new Padding(3, 10, 3, 5) };
    private readonly Label roundStatus = new() { AutoSize = true, ForeColor = Color.DimGray };
    private readonly Button nextRound = new() { AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };

    public MainForm()
    {
        Text = "Chess Mess PRO";
        BackColor = Color.FromArgb(244, 246, 250);
        AutoScaleMode = AutoScaleMode.None;
        Font = new Font("Segoe UI", 10);
        MinimumSize = new Size(1050, 650);
        Size = new Size(1200, 760);
        StartPosition = FormStartPosition.CenterScreen;

        var actions = CreateActions();
        var body = CreateBody(actions);
        Controls.Add(CreateMenu());
        Controls.Add(body);
        Controls.Add(CreateHeader());
        Controls.Add(CreateFooter());
        Load += (_, _) =>
        {
            body.SplitterDistance = 270;
            FormUi.FitActions(actions);
            try
            {
                scheduleExplanation = printSettings.LoadExplanation();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                FormUi.ShowError(this, "Afdrukinstellingen laden mislukt: " + ex.Message);
            }
        };
        RefreshData();
    }

    private MenuStrip CreateMenu()
    {
        var menu = new MenuStrip();
        var file = new ToolStripMenuItem("Bestand");
        file.DropDownItems.Add("Opslaan", null, (_, _) => Save());
        file.DropDownItems.Add("Laden", null, (_, _) => LoadTournament());
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add("Afsluiten", null, (_, _) => Close());

        var tournament = new ToolStripMenuItem("Toernooi");
        tournament.DropDownItems.Add("Clubs beheren", null, (_, _) => ClubDialog.Show(this, service, RefreshData));
        tournament.DropDownItems.Add("Deelnemers beheren", null, (_, _) => ParticipantDialog.Show(this, service, RefreshData, SetStatus));
        tournament.DropDownItems.Add("Uitslagen huidige ronde", null, (_, _) => EnterResults());
        tournament.DropDownItems.Add("Volgende ronde", null, (_, _) => AdvanceRound());
        tournament.DropDownItems.Add("Ronde bekijken", null, (_, _) => ViewRounds());
        tournament.DropDownItems.Add("Tafelindeling afdrukken", null, (_, _) => ScheduleExportDialog.Show(this, service, scheduleExplanation));
        tournament.DropDownItems.Add("Huidige stand", null, (_, _) => RefreshData());
        tournament.DropDownItems.Add("Huidige stand afdrukken (PDF)", null, (_, _) => ScorePrintDialog.ShowStandings(this, service));
        tournament.DropDownItems.Add("Clubstand", null, (_, _) => ClubStandingsDialog.Show(this, service));
        tournament.DropDownItems.Add("Clubstand afdrukken (PDF)", null, (_, _) => ScorePrintDialog.ShowClubStandings(this, service));

        var help = new ToolStripMenuItem("Help");
        help.DropDownItems.Add("Gebruikershandleiding", null, (_, _) => FormUi.ShowHelp(this));
        var settings = new ToolStripMenuItem("Instellingen");
        settings.DropDownItems.Add("Afdruktoelichting...", null, (_, _) => EditScheduleExplanation());
        menu.Items.AddRange(new ToolStripItem[] { file, tournament, settings, help });
        MainMenuStrip = menu;
        return menu;
    }

    private FlowLayoutPanel CreateActions()
    {
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(10),
            BackColor = Color.White,
            AutoScroll = true
        };
        actions.Controls.Add(new Label
        {
            Text = "Toernooimenu",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(2, 4, 2, 10)
        });
        actions.Controls.Add(FormUi.ActionButton("Clubs beheren", () => ClubDialog.Show(this, service, RefreshData)));
        actions.Controls.Add(FormUi.ActionButton("Deelnemers beheren", () => ParticipantDialog.Show(this, service, RefreshData, SetStatus)));
        actions.Controls.Add(FormUi.ActionButton("Toernooi opslaan", Save));
        actions.Controls.Add(FormUi.ActionButton("Toernooi laden", LoadTournament));
        actions.Controls.Add(FormUi.ActionButton("Uitslagen huidige ronde", EnterResults));
        actions.Controls.Add(FormUi.ActionButton("Volgende ronde", AdvanceRound));
        actions.Controls.Add(FormUi.ActionButton("Tafelindeling afdrukken", () => ScheduleExportDialog.Show(this, service, scheduleExplanation)));
        actions.Controls.Add(FormUi.ActionButton("Huidige stand", RefreshData));
        actions.Controls.Add(FormUi.ActionButton("Huidige stand afdrukken (PDF)", () => ScorePrintDialog.ShowStandings(this, service)));
        actions.Controls.Add(FormUi.ActionButton("Clubstand", () => ClubStandingsDialog.Show(this, service)));
        actions.Controls.Add(FormUi.ActionButton("Clubstand afdrukken (PDF)", () => ScorePrintDialog.ShowClubStandings(this, service)));
        actions.Controls.Add(FormUi.ActionButton("Ronde bekijken", ViewRounds));
        actions.Controls.Add(FormUi.ActionButton("Help", () => FormUi.ShowHelp(this)));
        actions.Resize += (_, _) => FormUi.FitActions(actions);
        return actions;
    }

    private SplitContainer CreateBody(FlowLayoutPanel actions)
    {
        var body = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            Panel1MinSize = 240,
            BackColor = Color.FromArgb(244, 246, 250),
            Padding = new Padding(16)
        };
        body.Panel1.Controls.Add(actions);

        var titles = new Panel { Dock = DockStyle.Fill };
        titles.Controls.Add(new Label { Text = "Huidige stand", Font = new Font("Segoe UI", 15, FontStyle.Bold), AutoSize = true, Location = new Point(0, 0) });
        roundStatus.Location = new Point(0, 30);
        titles.Controls.Add(roundStatus);
        nextRound.Margin = new Padding(12, 7, 0, 0);
        nextRound.Click += (_, _) => AdvanceRound();

        var top = new TableLayoutPanel { Dock = DockStyle.Top, Height = 56, ColumnCount = 2 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.Controls.Add(titles, 0, 0);
        top.Controls.Add(nextRound, 1, 0);

        standings.Dock = DockStyle.Fill;
        standings.Columns.Add("rank", "#");
        standings.Columns.Add("name", "Naam");
        standings.Columns.Add("club", "Club");
        standings.Columns.Add("category", "Cat.");
        standings.Columns.Add("id", "ID");
        standings.Columns.Add("games", "Partijen");
        standings.Columns.Add("score", "Totaal");
        standings.Columns.Add("solkoff", "Solkoff");
        standings.Columns.Add("sb", "Sonneborn-Berger");
        standings.Columns["rank"]!.FillWeight = 40;
        standings.Columns["category"]!.FillWeight = 45;
        standings.Columns["id"]!.FillWeight = 45;
        standings.Columns["sb"]!.MinimumWidth = 150;

        var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(14) };
        right.Controls.Add(standings);
        right.Controls.Add(top);
        body.Panel2.Controls.Add(right);
        return body;
    }

    private Panel CreateHeader()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Color.White, Padding = new Padding(24, 12, 12, 8) };
        header.Controls.Add(new Label { Text = "HSG Jeugdtoernooi", Font = new Font("Segoe UI", 21, FontStyle.Bold), AutoSize = true, Location = new Point(20, 10) });
        header.Controls.Add(new Label { Text = "Toernooibeheer · versie " + Version, ForeColor = Color.DimGray, AutoSize = true, Location = new Point(22, 52) });
        return header;
    }

    private Panel CreateFooter()
    {
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 38, BackColor = Color.White, Padding = new Padding(20, 0, 10, 0) };
        footer.Controls.Add(status);
        return footer;
    }

    private void RefreshData()
    {
        standings.Rows.Clear();
        var clubs = service.Clubs.ToDictionary(club => club.Id, club => club.Name);
        int rank = 1;
        foreach (var participant in service.CurrentStandings())
        {
            standings.Rows.Add(
                rank++,
                participant.Name,
                clubs.GetValueOrDefault(participant.ClubId, "-"),
                participant.Category,
                participant.Id,
                service.GetPlayedGameCount(participant.Id),
                TournamentService.FormatScore(participant.TotalScore),
                TournamentService.FormatScore(service.GetSolkoffPoints(participant.Id)),
                TournamentService.FormatScore(service.GetSonnebornBergerPoints(participant.Id)));
        }

        UpdateRoundStatus();
        status.Text = service.ClubCount == 0
            ? "Voeg eerst een club toe."
            : service.ParticipantCount == 0
                ? "Voeg deelnemers toe."
                : "Stand bijgewerkt.";
    }

    private void UpdateRoundStatus()
    {
        int last = service.LastGeneratedRound;
        if (last == 0)
        {
            roundStatus.Text = "Nog geen ronde gespeeld";
            nextRound.Text = "Start ronde 1";
            nextRound.Enabled = service.ParticipantCount > 0;
            return;
        }

        if (service.IsRoundComplete(last))
        {
            roundStatus.Text = last == 4 ? "Toernooi afgerond · ronde 4 van 4" : $"Ronde {last} van 4 afgerond";
            nextRound.Text = last == 4 ? "Toernooi afgerond" : $"Start ronde {last + 1}";
            nextRound.Enabled = last < 4;
            return;
        }

        roundStatus.Text = $"Ronde {last} van 4 · {service.GetCompletedGameCount(last)} / {service.GetRoundGames(last).Count} partijen";
        nextRound.Text = $"Ga verder met ronde {last}";
        nextRound.Enabled = true;
    }

    private void AdvanceRound()
    {
        int last = service.LastGeneratedRound;
        if (last > 0 && !service.IsRoundComplete(last))
        {
            ShowRound(last, false);
            return;
        }

        if (last == 4)
            return;

        try
        {
            service.GenerateRound(last + 1);
            RefreshData();
            status.Text = $"Ronde {last + 1} gestart.";
            ShowRound(last + 1, false);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            FormUi.ShowError(this, ex.Message);
        }
    }

    private void EnterResults()
    {
        if (service.LastGeneratedRound == 0)
        {
            FormUi.ShowError(this, "Start eerst ronde 1 met de knop Volgende ronde.");
            return;
        }

        ShowRound(service.LastGeneratedRound, false);
    }

    private void ShowRound(int round, bool readOnly) =>
        RoundDialog.Show(this, service, round, readOnly, RefreshData, SetStatus);

    private void ViewRounds() =>
        RoundBrowserDialog.Show(this, service, round => ShowRound(round, true));

    private void Save()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "SQLite database (*.db)|*.db|Alle bestanden (*.*)|*.*",
            FileName = "chessmess-data.db"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            service.SaveToFile(dialog.FileName);
            status.Text = "Opgeslagen in " + dialog.FileName;
        }
        catch (Exception ex)
        {
            FormUi.ShowError(this, "Opslaan mislukt: " + ex.Message);
        }
    }

    private void LoadTournament()
    {
        if (HasTournamentData() && MessageBox.Show(this, "Het huidige toernooi wordt vervangen. Doorgaan?", "Toernooi laden", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        using var dialog = new OpenFileDialog
        {
            Filter = "Chess Mess bestanden (*.db;*.sqlite;*.sqlite3;*.json;*.txt)|*.db;*.sqlite;*.sqlite3;*.json;*.txt|Alle bestanden (*.*)|*.*",
            FileName = "chessmess-data.db"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            service.LoadFromFile(dialog.FileName);
            RefreshData();
            status.Text = "Gegevens geladen uit " + dialog.FileName;
        }
        catch (Exception ex)
        {
            FormUi.ShowError(this, "Laden mislukt: " + ex.Message);
        }
    }

    private bool HasTournamentData() =>
        service.ClubCount > 0 || service.ParticipantCount > 0 || service.LastGeneratedRound > 0;

    private void SetStatus(string message) => status.Text = message;

    private void EditScheduleExplanation() =>
        SchedulePrintSettingsDialog.Show(this, scheduleExplanation, explanation =>
        {
            printSettings.SaveExplanation(explanation);
            scheduleExplanation = explanation;
        });

    private static string GetProductVersion()
    {
        var assembly = typeof(MainForm).Assembly;
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        return string.IsNullOrWhiteSpace(informationalVersion)
            ? assembly.GetName().Version?.ToString(3) ?? "Onbekend"
            : informationalVersion.Split('+')[0];
    }
}
