using ChessMess.Models;
using ChessMess.Services;

namespace ChessMess;

internal static class ParticipantDialog
{
    public static void Show(IWin32Window owner, TournamentService service, Action refreshStandings, Action<string> setStatus)
    {
        using var form = new Form
        {
            Text = "Deelnemers beheren",
            Size = new Size(960, 520),
            StartPosition = FormStartPosition.CenterParent
        };
        var grid = FormUi.NewGrid();
        foreach (var column in new[] { "ID", "Naam", "Leeftijd", "Categorie", "Club", "Nummer", "Partijen", "Score", "Solkoff", "Sonneborn-Berger" })
            grid.Columns.Add(column, column);

        void Refresh()
        {
            grid.Rows.Clear();
            foreach (var participant in service.Participants)
            {
                grid.Rows.Add(
                    participant.Id,
                    participant.Name,
                    participant.Age,
                    participant.Category,
                    service.Clubs.FirstOrDefault(club => club.Id == participant.ClubId)?.Name ?? "-",
                    participant.Number,
                    service.GetPlayedGameCount(participant.Id),
                    TournamentService.FormatScore(service.GetTotalScore(participant.Id)),
                    TournamentService.FormatScore(service.GetSolkoffPoints(participant.Id)),
                    TournamentService.FormatScore(service.GetSonnebornBergerPoints(participant.Id)));
            }
        }

        var add = new Button { Text = "Deelnemer toevoegen" };
        var edit = new Button { Text = "Wijzigen" };
        var delete = new Button { Text = "Verwijderen" };
        var close = new Button { Text = "Sluiten" };
        add.Click += (_, _) =>
        {
            if (service.Clubs.Count == 0)
            {
                FormUi.ShowError(form, "Voeg eerst een club toe voordat je deelnemers registreert.");
                return;
            }

            if (Edit(form, service, null, setStatus))
            {
                Refresh();
                refreshStandings();
            }
        };
        edit.Click += (_, _) =>
        {
            if (grid.CurrentRow == null)
            {
                FormUi.ShowError(form, "Selecteer eerst een deelnemer.");
                return;
            }

            int id = Convert.ToInt32(grid.CurrentRow.Cells[0].Value);
            var participant = service.Participants.First(item => item.Id == id);
            if (Edit(form, service, participant, setStatus))
            {
                Refresh();
                refreshStandings();
            }
        };
        delete.Click += (_, _) =>
        {
            if (grid.CurrentRow == null)
            {
                FormUi.ShowError(form, "Selecteer eerst een deelnemer.");
                return;
            }

            int id = Convert.ToInt32(grid.CurrentRow.Cells[0].Value);
            if (MessageBox.Show(form, "Verwijder deze deelnemer en uitslagen?", "Deelnemer verwijderen", MessageBoxButtons.YesNo) == DialogResult.Yes)
                FormUi.TryAction(form, () => service.RemoveParticipant(id), refreshStandings);
            Refresh();
        };
        close.Click += (_, _) => form.Close();

        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48 };
        bar.Controls.AddRange(new Control[] { add, edit, delete, close });
        form.Controls.Add(grid);
        form.Controls.Add(bar);
        Refresh();
        form.ShowDialog(owner);
    }

    private static bool Edit(IWin32Window owner, TournamentService service, Participant? participant, Action<string> setStatus)
    {
        using var form = new Form
        {
            Text = participant == null ? "Deelnemer toevoegen" : "Deelnemer wijzigen",
            Size = new Size(430, 290),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 2, RowCount = 6 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));

        var name = new TextBox { Text = participant?.Name ?? "", Dock = DockStyle.Fill };
        var club = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        foreach (var item in service.Clubs)
            club.Items.Add(item);
        if (participant != null)
            club.SelectedItem = service.Clubs.FirstOrDefault(item => item.Id == participant.ClubId);
        if (club.SelectedIndex < 0 && club.Items.Count > 0)
            club.SelectedIndex = 0;

        var age = new NumericUpDown { Minimum = 0, Maximum = 18, Value = participant?.Age ?? 10, Dock = DockStyle.Left };
        var category = new Label { AutoSize = true, Text = CategoryExtensions.FromAge((int)age.Value).ToString() };
        age.ValueChanged += (_, _) => category.Text = CategoryExtensions.FromAge((int)age.Value).ToString();
        var number = new NumericUpDown { Minimum = 0, Maximum = 100000, Value = participant?.Number ?? 1, Dock = DockStyle.Left };

        FormUi.AddRow(layout, 0, "Naam", name);
        FormUi.AddRow(layout, 1, "Club", club);
        FormUi.AddRow(layout, 2, "Leeftijd (0-18)", age);
        FormUi.AddRow(layout, 3, "Categorie", category);
        FormUi.AddRow(layout, 4, "Nummer", number);
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        var ok = new Button { Text = "Opslaan", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Annuleren", DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 1, 5);
        form.Controls.Add(layout);
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        while (form.ShowDialog(owner) == DialogResult.OK)
        {
            try
            {
                var selected = (Club?)club.SelectedItem ?? throw new ArgumentException("Selecteer een club.");
                if (participant == null)
                    service.AddParticipant(name.Text, selected.Id, (int)age.Value, (int)number.Value);
                else
                    service.UpdateParticipant(participant.Id, name.Text, selected.Id, (int)age.Value, (int)number.Value);
                setStatus("Deelnemer bijgewerkt.");
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                FormUi.ShowError(form, "Controleer de gegevens: " + ex.Message);
            }
        }

        return false;
    }
}
