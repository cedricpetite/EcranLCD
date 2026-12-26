using System.Drawing.Text;

namespace EcranLCD;

internal sealed class TaskbarFontForm : Form
{
    private readonly ComboBox _family;
    private readonly NumericUpDown _size;

    internal TaskbarFontSettings Selection { get; private set; }

    internal TaskbarFontForm(TaskbarFontSettings current)
    {
        Selection = current;
        Text = "TrafficMonitor — Police";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(24, 24, 28);
        ForeColor = Color.FromArgb(220, 220, 228);
        ClientSize = new Size(380, 150);

        Controls.Add(new Label
        {
            Text = "Famille de police :",
            Location = new Point(16, 14),
            AutoSize = true,
        });
        _family = new ComboBox
        {
            Location = new Point(16, 38),
            Size = new Size(348, 26),
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(32, 32, 38),
            ForeColor = Color.FromArgb(220, 220, 228),
        };
        using (var installedFonts = new InstalledFontCollection())
        {
            FontFamily[] families = installedFonts.Families;
            try
            {
                _family.Items.AddRange(families
                    .Select(family => family.Name)
                    .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
                    .ToArray());
            }
            finally
            {
                foreach (FontFamily family in families)
                    family.Dispose();
            }
        }
        _family.SelectedItem = current.FamilyName;
        if (_family.SelectedIndex < 0)
            _family.SelectedItem = TaskbarFontSettings.Default.FamilyName;
        Controls.Add(_family);

        Controls.Add(new Label
        {
            Text = "Taille (points) :",
            Location = new Point(16, 74),
            AutoSize = true,
        });
        _size = new NumericUpDown
        {
            Location = new Point(16, 98),
            Size = new Size(100, 26),
            Minimum = (decimal)TaskbarMonitorSettings.MinFontSizePoints,
            Maximum = (decimal)TaskbarMonitorSettings.MaxFontSizePoints,
            DecimalPlaces = 2,
            Increment = 0.5m,
            Value = (decimal)Math.Clamp(current.SizePoints,
                TaskbarMonitorSettings.MinFontSizePoints, TaskbarMonitorSettings.MaxFontSizePoints),
            BackColor = Color.FromArgb(32, 32, 38),
            ForeColor = Color.FromArgb(220, 220, 228),
            BorderStyle = BorderStyle.FixedSingle,
        };
        Controls.Add(_size);

        var validate = Ui.DialogButton("Valider", DialogResult.None, new Size(90, 30));
        validate.Location = new Point(184, 108);
        validate.Click += (_, _) =>
        {
            Selection = new TaskbarFontSettings(
                _family.SelectedItem?.ToString() ?? TaskbarFontSettings.Default.FamilyName,
                (float)_size.Value);
            DialogResult = DialogResult.OK;
        };
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        cancel.Location = new Point(274, 108);
        Controls.Add(validate);
        Controls.Add(cancel);
        AcceptButton = validate;
        CancelButton = cancel;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _family.Focus();
    }
}
