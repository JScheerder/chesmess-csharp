using ChessMess.Services;

namespace ChessMess;

internal static class ClubDialog
{
    public static void Show(IWin32Window owner, TournamentService service, Action refreshStandings)
    {
        using var form = new Form
        {
            Text = "Clubs beheren",
            Size = new Size(650, 470),
            StartPosition = FormStartPosition.CenterParent
        };
        var grid = FormUi.NewGrid();
        grid.Columns.Add("id", "ID");
        grid.Columns.Add("club", "Club");
        grid.Columns.Add("count", "Deelnemers");

        void Refresh()
        {
            grid.Rows.Clear();
            foreach (var club in service.Clubs)
                grid.Rows.Add(club.Id, club.Name, service.Participants.Count(participant => participant.ClubId == club.Id));
        }

        var add = new Button { Text = "Club toevoegen" };
        var edit = new Button { Text = "Naam wijzigen" };
        var delete = new Button { Text = "Verwijderen" };
        var close = new Button { Text = "Sluiten" };
        add.Click += (_, _) =>
        {
            string? name = FormUi.Prompt(form, "Clubnaam:");
            if (name != null)
                FormUi.TryAction(form, () => service.AddClub(name), refreshStandings);
            Refresh();
        };
        edit.Click += (_, _) =>
        {
            if (grid.CurrentRow == null)
            {
                FormUi.ShowError(form, "Selecteer eerst een club.");
                return;
            }

            int id = Convert.ToInt32(grid.CurrentRow.Cells[0].Value);
            string? name = FormUi.Prompt(form, "Clubnaam:", service.Clubs.First(club => club.Id == id).Name);
            if (name != null)
                FormUi.TryAction(form, () => service.UpdateClub(id, name), refreshStandings);
            Refresh();
        };
        delete.Click += (_, _) =>
        {
            if (grid.CurrentRow == null)
            {
                FormUi.ShowError(form, "Selecteer eerst een club.");
                return;
            }

            int id = Convert.ToInt32(grid.CurrentRow.Cells[0].Value);
            if (MessageBox.Show(form, "Weet je zeker dat je deze club wilt verwijderen?", "Club verwijderen", MessageBoxButtons.YesNo) == DialogResult.Yes)
                FormUi.TryAction(form, () => service.RemoveClub(id), refreshStandings);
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
}
