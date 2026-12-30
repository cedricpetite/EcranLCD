namespace EcranLCD;

internal sealed class GameExclusionsForm : Form
{
    private readonly TextBox _applications;

    internal GameExclusionsForm(string[] names)
    {
        Text = "Applications ignorées en plein écran";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(480, 300);
        BackColor = Ui.WindowBackground;
        ForeColor = Ui.TextColor;

        Controls.Add(new Label
        {
            Text = "Un nom de processus par ligne, avec ou sans .exe.\n"
                + "Les navigateurs et lecteurs courants sont déjà ignorés.",
            Location = new Point(16, 16),
            Size = new Size(448, 46),
        });
        _applications = new TextBox
        {
            AccessibleName = "Noms des processus à ignorer",
            Location = new Point(16, 66),
            Size = new Size(448, 174),
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Ui.SurfaceBackground,
            ForeColor = Ui.TextColor,
            Text = string.Join(Environment.NewLine, names),
        };
        Controls.Add(_applications);

        var validate = Ui.DialogButton("Valider", DialogResult.OK, new Size(90, 30));
        validate.Location = new Point(276, 254);
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        cancel.Location = new Point(374, 254);
        Controls.Add(validate);
        Controls.Add(cancel);
        AcceptButton = validate;
        CancelButton = cancel;
    }

    internal string[] Applications => _applications.Lines;
}
