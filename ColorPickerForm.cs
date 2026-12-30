using System.Drawing.Drawing2D;

namespace EcranLCD;

internal sealed class ColorPickerForm : Form
{
    private readonly Panel _palette;
    private readonly TrackBar _brightness;
    private readonly NumericUpDown[] _channels;
    private readonly Label _sample;
    private readonly ListBox _favorites;
    private readonly TextBox _favoriteName;
    private readonly Button _editFavorite;
    private readonly Button _deleteFavorite;
    private readonly Label _favoriteStatus;
    private readonly string? _settingsRoot;
    private float _hue;
    private float _saturation;
    private bool _updating;

    internal Color SelectedColor => Color.FromArgb((int)_channels[0].Value, (int)_channels[1].Value, (int)_channels[2].Value);

    internal ColorPickerForm(Color initial, string? settingsRoot = null)
    {
        _settingsRoot = settingsRoot;
        Text = "Choisir une couleur";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(388, 552);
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

        Controls.Add(new Label { Text = "Favoris", AutoSize = true, Location = new Point(16, 286) });
        _favorites = new ListBox
        {
            AccessibleName = "Couleurs favorites du profil",
            Bounds = new Rectangle(16, 307, 356, 84),
            BackColor = Ui.SurfaceBackground,
            ForeColor = Ui.TextColor,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = Font.Height + 7,
            IntegralHeight = false,
        };
        _favorites.DrawItem += DrawFavorite;
        Controls.Add(_favorites);

        Controls.Add(new Label { Text = "Nom du favori :", AutoSize = true, Location = new Point(16, 406) });
        _favoriteName = new TextBox
        {
            AccessibleName = "Nom du favori",
            PlaceholderText = "Facultatif",
            Bounds = new Rectangle(116, 402, 256, 24),
            BackColor = Ui.SurfaceBackground,
            ForeColor = Ui.TextColor,
            MaxLength = 48,
        };
        Controls.Add(_favoriteName);

        var addFavorite = Ui.DialogButton("Ajouter aux favoris", DialogResult.None, new Size(142, 30));
        addFavorite.Location = new Point(16, 435);
        addFavorite.Click += (_, _) => SaveFavorite(edit: false);
        _editFavorite = Ui.DialogButton("Modifier", DialogResult.None, new Size(100, 30));
        _editFavorite.Location = new Point(166, 435);
        _editFavorite.Click += (_, _) => SaveFavorite(edit: true);
        _deleteFavorite = Ui.DialogButton("Supprimer", DialogResult.None, new Size(98, 30));
        _deleteFavorite.Location = new Point(274, 435);
        _deleteFavorite.Click += (_, _) => DeleteFavorite();
        _favoriteStatus = new Label
        {
            Bounds = new Rectangle(16, 472, 356, 34),
            ForeColor = Ui.SecondaryText,
        };
        Controls.AddRange([addFavorite, _editFavorite, _deleteFavorite, _favoriteStatus]);

        var select = Ui.DialogButton("Valider", DialogResult.OK, new Size(90, 30));
        select.Location = new Point(184, 508);
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        cancel.Location = new Point(282, 508);
        Controls.AddRange([_sample, select, cancel]);
        AcceptButton = select;
        CancelButton = cancel;

        WriteRgb(initial);
        UpdateFromRgb();
        _editFavorite.Enabled = _deleteFavorite.Enabled = false;
        _favorites.SelectedIndexChanged += (_, _) => SelectFavorite();
        try
        {
            IReadOnlyList<ColorFavorite> favorites = ColorFavorites.Load(_settingsRoot);
            _favorites.Items.AddRange(favorites.Cast<object>().ToArray());
            _favoriteStatus.Text = _favorites.Items.Count == 0
                ? "Aucun favori. Choisis une couleur pour en ajouter un."
                : "Choisis un favori ou modifie sa couleur et son nom.";
            int currentColor = initial.ToArgb() & 0xFFFFFF;
            _favorites.SelectedItem = favorites.FirstOrDefault(favorite => favorite.Rgb == currentColor);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Program.WriteLog("Favoris de couleur (lecture) : " + ex.Message);
            _favoriteStatus.Text = "Impossible de lire les favoris du profil.";
            addFavorite.Enabled = false;
        }
    }

    private void SelectFavorite()
    {
        bool selected = _favorites.SelectedItem is ColorFavorite;
        _editFavorite.Enabled = _deleteFavorite.Enabled = selected;
        if (_favorites.SelectedItem is not ColorFavorite favorite)
            return;

        _favoriteName.Text = favorite.Name;
        WriteRgb(favorite.Color);
        UpdateFromRgb();
        _favoriteStatus.Text = "Ajuste la couleur ou le nom, puis clique sur Modifier.";
    }

    private void SaveFavorite(bool edit)
    {
        int index = edit ? _favorites.SelectedIndex : _favorites.Items.Count;
        var favorite = ColorFavorite.Create(_favoriteName.Text, SelectedColor.ToArgb());
        var favorites = _favorites.Items.Cast<ColorFavorite>().ToList();
        int duplicate = favorites.FindIndex(candidate => candidate.Rgb == favorite.Rgb);
        if (duplicate >= 0 && duplicate != index)
        {
            _favoriteStatus.Text = "Cette couleur figure déjà dans les favoris.";
            return;
        }

        if (edit)
            favorites[index] = favorite;
        else
            favorites.Add(favorite);
        StoreFavorites(favorites, index, edit ? "Favori modifié." : "Couleur ajoutée aux favoris.");
    }

    private void DeleteFavorite()
    {
        var favorites = _favorites.Items.Cast<ColorFavorite>().ToList();
        favorites.RemoveAt(_favorites.SelectedIndex);
        StoreFavorites(favorites, -1, "Favori supprimé.");
    }

    private void StoreFavorites(List<ColorFavorite> favorites, int selected, string message)
    {
        try
        {
            ColorFavorites.Save(favorites, _settingsRoot);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Program.WriteLog("Favoris de couleur (enregistrement) : " + ex.Message);
            _favoriteStatus.Text = "Impossible d’enregistrer les favoris du profil.";
            return;
        }

        _favorites.Items.Clear();
        _favorites.Items.AddRange(favorites.Cast<object>().ToArray());
        _favoriteName.Clear();
        _favorites.SelectedIndex = selected;
        _favoriteStatus.Text = message;
    }

    private void DrawFavorite(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || _favorites.Items[e.Index] is not ColorFavorite favorite)
            return;

        e.DrawBackground();
        Color textColor = SystemInformation.HighContrast ? e.ForeColor : Ui.TextColor;
        int size = e.Bounds.Height - 6;
        var swatch = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top + 3, size, size);
        using var brush = new SolidBrush(favorite.Color);
        using var pen = new Pen(textColor);
        e.Graphics.FillRectangle(brush, swatch);
        e.Graphics.DrawRectangle(pen, swatch);
        int textLeft = swatch.Right + 8;
        var textBounds = Rectangle.FromLTRB(textLeft, e.Bounds.Top, e.Bounds.Right - 4, e.Bounds.Bottom);
        TextRenderer.DrawText(e.Graphics, favorite.ToString(), e.Font ?? Font, textBounds, textColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        e.DrawFocusRectangle();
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
