namespace ChessMess;

internal static class FormUi
{
    public static DataGridView NewGrid() => new()
    {
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        RowHeadersVisible = false,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
        Dock = DockStyle.Fill
    };

    public static void FitActions(FlowLayoutPanel panel)
    {
        int width = panel.ClientSize.Width - panel.Padding.Horizontal;
        if (width < 1)
            return;

        foreach (Control control in panel.Controls)
        {
            if (control is Button button)
                button.Width = width;
        }
    }

    public static Button ActionButton(string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            Height = 38,
            TextAlign = ContentAlignment.MiddleLeft,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 3, 0, 3)
        };
        button.Click += (_, _) => action();
        return button;
    }

    public static void AddRow(TableLayoutPanel panel, int row, string label, Control control)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / panel.RowCount));
        panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    public static string? Prompt(IWin32Window owner, string message, string initial = "")
    {
        using var form = new Form
        {
            Text = message,
            Width = 370,
            Height = 145,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog
        };
        var input = new TextBox { Text = initial, Left = 12, Top = 12, Width = 330 };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 180, Top = 48 };
        var cancel = new Button { Text = "Annuleren", DialogResult = DialogResult.Cancel, Left = 265, Top = 48 };
        form.Controls.AddRange(new Control[] { input, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        return form.ShowDialog(owner) == DialogResult.OK ? input.Text : null;
    }

    public static void TryAction(IWin32Window owner, Action action, Action refresh)
    {
        try
        {
            action();
            refresh();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError(owner, ex.Message);
        }
    }

    public static void ShowError(IWin32Window owner, string message) =>
        MessageBox.Show(owner, message, "Gegevens controleren", MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static void ShowHelp(IWin32Window owner) =>
        MessageBox.Show(owner, """
            AAN DE SLAG
            1. Voeg clubs toe en registreer deelnemers. De categorie volgt automatisch uit de leeftijd.
            2. Sla regelmatig op; JSON en legacy tekstbestanden kunnen worden geladen.

            LEEFTIJDSCATEGORIEËN
            A: 17-18 · B: 15-16 · C: 13-14 · D: 11-12 · E: jonger dan 11. Leeftijd boven 18 wordt niet geaccepteerd.

            RONDES EN UITSLAGEN
            Het toernooi telt vier rondes. Deelnemers worden over round-robin tafels verdeeld (zes partijen per tafel); byes leveren automatisch 1 punt op. Een volgende ronde start pas als de vorige compleet is. Scores: 1-0, 0,5-0,5 of 0-1. Standen gebruiken totaalscore, Solkoff en Sonneborn-Berger. Na de eerste ronde staat rosterbeheer vast. Uitslagen kunnen via Ronde bekijken worden aangepast.
            """, "Help - Chess Mess PRO", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
