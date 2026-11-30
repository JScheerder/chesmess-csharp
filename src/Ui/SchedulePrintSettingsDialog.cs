using ChessMess.Services;

namespace ChessMess;

internal static class SchedulePrintSettingsDialog
{
    public static void Show(IWin32Window owner, string currentExplanation, Action<string> saveExplanation)
    {
        using var form = new Form
        {
            Text = "Afdrukinstellingen",
            Size = new Size(540, 340),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent
        };
        var explanation = new TextBox
        {
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = true,
            MaxLength = 500,
            Text = currentExplanation,
            Left = 20,
            Top = 58,
            Width = 480,
            Height = 170
        };
        var save = new Button { Text = "Opslaan", Left = 390, Top = 246, Width = 110, Height = 34 };
        var cancel = new Button { Text = "Annuleren", Left = 270, Top = 246, Width = 110, Height = 34, DialogResult = DialogResult.Cancel };

        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(explanation.Text))
            {
                FormUi.ShowError(form, "De afdruktoelichting mag niet leeg zijn.");
                return;
            }

            try
            {
                saveExplanation(explanation.Text.Trim());
                form.Close();
            }
            catch (Exception ex)
            {
                FormUi.ShowError(form, "Afdrukinstellingen opslaan mislukt: " + ex.Message);
            }
        };

        form.Controls.Add(new Label
        {
            Text = "Deze toelichting verschijnt op iedere tafelpagina en geldt voor alle toernooien.",
            Left = 20,
            Top = 18,
            Width = 480,
            Height = 32
        });
        form.Controls.Add(explanation);
        form.Controls.Add(save);
        form.Controls.Add(cancel);
        form.AcceptButton = save;
        form.CancelButton = cancel;
        form.ShowDialog(owner);
    }
}
