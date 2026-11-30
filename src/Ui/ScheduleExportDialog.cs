using ChessMess.Services;

namespace ChessMess;

internal static class ScheduleExportDialog
{
    public static void Show(IWin32Window owner, TournamentService service, string explanation)
    {
        int lastRound = service.LastGeneratedRound;
        if (lastRound == 0)
        {
            FormUi.ShowError(owner, "Genereer eerst een ronde voordat je de tafelindeling afdrukt.");
            return;
        }

        using var form = new Form
        {
            Text = "Tafelindeling afdrukken",
            Size = new Size(420, 270),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent
        };
        var round = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Left = 154,
            Top = 18,
            Width = 210
        };
        for (int number = 1; number <= lastRound; number++)
            round.Items.Add(number);
        round.SelectedIndex = lastRound - 1;

        var html = new CheckBox { Text = "HTML", Left = 24, Top = 64, AutoSize = true };
        var pdf = new CheckBox { Text = "PDF", Left = 154, Top = 64, AutoSize = true, Checked = true };
        var export = new Button { Text = "Opslaan", Left = 254, Top = 164, Width = 110, Height = 34 };
        var cancel = new Button { Text = "Annuleren", Left = 134, Top = 164, Width = 110, Height = 34, DialogResult = DialogResult.Cancel };

        export.Click += (_, _) =>
        {
            if (!html.Checked && !pdf.Checked)
            {
                FormUi.ShowError(form, "Selecteer HTML, PDF of beide formaten.");
                return;
            }

            using var folder = new FolderBrowserDialog
            {
                Description = "Kies de map waarin de tafelindeling wordt opgeslagen."
            };
            if (folder.ShowDialog(form) != DialogResult.OK)
                return;

            int selectedRound = (int)round.SelectedItem!;
            var games = service.GetRoundGames(selectedRound);
            var names = service.Participants.ToDictionary(participant => participant.Id, participant => participant.Name);
            string fileStem = $"ChessMess-Ronde-{selectedRound}";
            var outputPaths = new List<string>();
            if (html.Checked)
                outputPaths.Add(Path.Combine(folder.SelectedPath, fileStem + ".html"));
            if (pdf.Checked)
                outputPaths.Add(Path.Combine(folder.SelectedPath, fileStem + ".pdf"));

            var existingFiles = outputPaths.Where(File.Exists).ToList();
            if (existingFiles.Count > 0 &&
                MessageBox.Show(form, "Deze bestanden bestaan al en worden vervangen:\n" + string.Join("\n", existingFiles),
                    "Bestanden vervangen?", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                foreach (string path in outputPaths)
                {
                    if (Path.GetExtension(path).Equals(".html", StringComparison.OrdinalIgnoreCase))
                        ScheduleExporter.ExportHtml(path, selectedRound, games, names, explanation);
                    else
                        ScheduleExporter.ExportPdf(path, selectedRound, games, names, explanation);
                }

                MessageBox.Show(form, "Tafelindeling opgeslagen:\n" + string.Join("\n", outputPaths), "Export voltooid",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                form.Close();
            }
            catch (Exception ex)
            {
                FormUi.ShowError(form, "Tafelindeling opslaan mislukt: " + ex.Message);
            }
        };

        form.Controls.Add(new Label { Text = "Ronde", Left = 24, Top = 21, AutoSize = true });
        form.Controls.Add(round);
        form.Controls.Add(html);
        form.Controls.Add(pdf);
        form.Controls.Add(new Label
        {
            Text = "Elk bestand bevat één afdrukbare pagina per tafel.",
            Left = 24,
            Top = 104,
            Width = 340,
            Height = 40
        });
        form.Controls.Add(export);
        form.Controls.Add(cancel);
        form.AcceptButton = export;
        form.CancelButton = cancel;
        form.ShowDialog(owner);
    }
}
