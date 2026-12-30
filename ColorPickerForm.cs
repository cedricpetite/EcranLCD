using System.Drawing.Drawing2D;

namespace EcranLCD;

internal sealed class ColorPickerForm : Form
{
    private readonly Panel _palette;
    private readonly TrackBar _brightness;
    private readonly NumericUpDown[] _channels;
    private readonly Label _sample;
    private float _hue;
    private float _saturation;
    private bool _updating;

    internal Color SelectedColor => Color.FromArgb((int)_channels[0].Value, (int)_channels[1].Value, (int)_channels[2].Value);

    internal ColorPickerForm(Color initial)
    {
        Text = "Choisir une couleur";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(388, 332);
        BackColor = Ui.WindowBackground;
        ForeColor = Ui.TextColor;

        Controls.Add(new Label { Text = "Teinte et saturation", AutoSize = true, Location = new Point(16, 12) });
        _palette = new Panel
        {
            AccessibleName = "Palette de teinte et de saturation",
            Bounds = new Rectangle(16, 34, 356, 122),
            Cursor = Cursors.Cross,
        };
        _palette.Paint += DrawPalette;
        _palette.MouseDown += (_, e) => PickFromPalette(e);
        _palette.MouseMove += (_, e) => PickFromPalette(e);
        Controls.Add(_palette);

        Controls.Add(new Label { Text = "Luminosité", AutoSize = true, Location = new Point(16, 171) });
        _brightness = new TrackBar
        {
            AccessibleName = "Luminosité",
            Bounds = new Rectangle(105, 163, 267, 32),
            AutoSize = false,
            Maximum = 255,
            TickStyle = TickStyle.None,
            LargeChange = 16,
        };
        _brightness.ValueChanged += (_, _) => UpdateFromPalette();
        Controls.Add(_brightness);

        string[] labels = ["Rouge", "Vert", "Bleu"];
        _channels = labels.Select((label, index) =>
        {
            int x = 16 + 122 * index;
            Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(x, 201) });
            var input = new NumericUpDown
            {
                AccessibleName = label,
                Location = new Point(x + 45, 198),
                Width = 67,
                Maximum = 255,
                BackColor = Ui.SurfaceBackground,
                ForeColor = Ui.TextColor,
            };
            input.ValueChanged += (_, _) => UpdateFromRgb();
            Controls.Add(input);
            return input;
        }).ToArray();
        _sample = new Label
        {
            Bounds = new Rectangle(16, 236, 356, 38),
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleCenter,
            AccessibleName = "Aperçu de la couleur",
        };
        var select = Ui.DialogButton("Valider", DialogResult.OK, new Size(90, 30));
        select.Location = new Point(184, 288);
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        cancel.Location = new Point(282, 288);
        Controls.AddRange([_sample, select, cancel]);
        AcceptButton = select;
        CancelButton = cancel;

        WriteRgb(initial);
        UpdateFromRgb();
    }

    private void PickFromPalette(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;

        _hue = 360f * Math.Clamp(e.X, 0, _palette.Width - 1) / _palette.Width;
        _saturation = 1f - (float)Math.Clamp(e.Y, 0, _palette.Height - 1) / (_palette.Height - 1);
        if (_brightness.Value == 0)
            _brightness.Value = 255;
        else
            UpdateFromPalette();
    }

    private void UpdateFromPalette()
    {
        if (_updating)
            return;

        WriteRgb(FromPalette(_hue, _saturation, _brightness.Value));
        UpdateSample();
    }

    private void UpdateFromRgb()
    {
        if (_updating)
            return;

        Color color = SelectedColor;
        int max = Math.Max(color.R, Math.Max(color.G, color.B));
        int min = Math.Min(color.R, Math.Min(color.G, color.B));
        _hue = color.GetHue();
        _saturation = max == 0 ? 0f : (max - min) / (float)max;
        _updating = true;
        _brightness.Value = max;
        _updating = false;
        UpdateSample();
    }

    private void WriteRgb(Color color)
    {
        _updating = true;
        _channels[0].Value = color.R;
        _channels[1].Value = color.G;
        _channels[2].Value = color.B;
        _updating = false;
    }

    private void UpdateSample()
    {
        Color color = SelectedColor;
        _sample.BackColor = color;
        _sample.ForeColor = Ui.TextOnColor(color);
        _sample.Text = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        _palette.Invalidate();
    }

    private void DrawPalette(object? sender, PaintEventArgs e)
    {
        Rectangle bounds = _palette.ClientRectangle;
        using var hues = new LinearGradientBrush(bounds, Color.Red, Color.Red, LinearGradientMode.Horizontal);
        hues.InterpolationColors = new ColorBlend
        {
            Colors = [Color.Red, Color.Yellow, Color.Lime, Color.Cyan, Color.Blue, Color.Magenta, Color.Red],
            Positions = [0f, 1f / 6, 2f / 6, 3f / 6, 4f / 6, 5f / 6, 1f],
        };
        e.Graphics.FillRectangle(hues, bounds);
        using var tint = new LinearGradientBrush(bounds, Color.Transparent, Color.White, LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(tint, bounds);

        float x = Math.Clamp(_hue / 360f * bounds.Width, 6, bounds.Width - 6);
        float y = Math.Clamp((1f - _saturation) * (bounds.Height - 1), 6, bounds.Height - 6);
        e.Graphics.DrawEllipse(Pens.Black, x - 5, y - 5, 10, 10);
        e.Graphics.DrawEllipse(Pens.White, x - 4, y - 4, 8, 8);
    }

    internal static Color FromPalette(float hue, float saturation, int brightness)
    {
        float minimum = brightness * (1f - saturation);
        float fraction = hue / 60f;
        float middle = (brightness - minimum) * (1f - Math.Abs(fraction % 2f - 1f)) + minimum;
        int low = (int)Math.Round(minimum);
        int mid = (int)Math.Round(middle);
        return (int)fraction switch
        {
            0 => Color.FromArgb(brightness, mid, low),
            1 => Color.FromArgb(mid, brightness, low),
            2 => Color.FromArgb(low, brightness, mid),
            3 => Color.FromArgb(low, mid, brightness),
            4 => Color.FromArgb(mid, low, brightness),
            _ => Color.FromArgb(brightness, low, mid),
        };
    }
}
