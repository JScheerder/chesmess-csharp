using ChessMess.Services;

namespace ChessMess;

internal static class RoundBrowserDialog
{
    public static void Show(IWin32Window owner, TournamentService service, Action<int> editRound)
    {
        int last = service.LastGeneratedRound;
        if (last == 0)
        {
            FormUi.ShowError(owner, "Er zijn nog geen rondes gegenereerd.");
            return;
        }

        using var form = new Form
        {
            Text = "Ronde bekijken",
            Size = new Size(900, 600),
            StartPosition = FormStartPosition.CenterParent,
            MinimumSize = new Size(760, 450)
        };
        var select = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        for (int round = 1; round <= last; round++)
            select.Items.Add(round);

        var grid = RoundGrid.Create();
        var edit = new Button { Text = "Uitslagen wijzigen", Dock = DockStyle.Bottom, Height = 40 };
        void ShowSelected()
        {
            if (!int.TryParse(select.SelectedItem?.ToString(), out int round))
                return;
            RoundGrid.Fill(grid, service, service.GetRoundGames(round));
        }

        edit.Click += (_, _) =>
        {
            if (!int.TryParse(select.SelectedItem?.ToString(), out int round))
                return;
            editRound(round);
            ShowSelected();
        };
        select.SelectedIndexChanged += (_, _) => ShowSelected();
        select.SelectedIndex = last - 1;
        form.Controls.Add(grid);
        form.Controls.Add(edit);
        form.Controls.Add(select);
        form.ShowDialog(owner);
    }
}
