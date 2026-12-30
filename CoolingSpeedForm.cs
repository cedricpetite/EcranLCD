namespace EcranLCD;

internal sealed class CoolingSpeedForm : Form
{
    private readonly NumericUpDown _speed;

    internal int Speed => (int)_speed.Value;

    internal CoolingSpeedForm(string label, CoolingControl.Status status)
    {
        Text = label + " — vitesse manuelle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(390, 125);
        BackColor = Ui.WindowBackground;
        ForeColor = Ui.TextColor;

        float current = status.Duty is float duty && float.IsFinite(duty) ? duty : status.Minimum;
        int initial = Math.Clamp(status.ManualSpeed ?? (int)Math.Round(Math.Clamp(current, 0, 100)),
            status.Minimum, status.Maximum);
        _speed = new NumericUpDown
        {
            Location = new Point(285, 23),
            Width = 60,
            Minimum = status.Minimum,
            Maximum = status.Maximum,
            Value = initial,
            BackColor = Ui.SurfaceBackground,
            ForeColor = Ui.TextColor,
            AccessibleName = "Vitesse en pourcentage",
        };
        var slider = new TrackBar
        {
            Location = new Point(16, 16),
            Width = 260,
            Maximum = status.Maximum,
            Minimum = status.Minimum,
            Value = initial,
            TickFrequency = 10,
            AccessibleName = _speed.AccessibleName,
        };
        slider.ValueChanged += (_, _) => _speed.Value = slider.Value;
        _speed.ValueChanged += (_, _) => slider.Value = Speed;

        var percent = new Label { Text = "%", AutoSize = true, Location = new Point(351, 25) };
        var apply = Ui.DialogButton("Appliquer", DialogResult.OK, new Size(90, 30));
        apply.Location = new Point(184, 75);
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        cancel.Location = new Point(284, 75);
        Controls.AddRange(new Control[] { slider, _speed, percent, apply, cancel });
        AcceptButton = apply;
        CancelButton = cancel;
    }
}
