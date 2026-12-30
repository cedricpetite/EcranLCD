namespace EcranLCD;

internal sealed class TaskbarLayoutForm : Form
{
    private readonly CheckedListBox _measures;
    private readonly ComboBox _mode;
    private readonly Button _up;
    private readonly Button _down;
    private readonly CheckBox _priority;
    private readonly Label _previewStatus;
    private readonly PictureBox _previewImage;
    private readonly System.Windows.Forms.Timer _previewTimer;
    private readonly TaskbarFontSettings _font;
    private readonly Func<TaskbarMetrics?> _readMetrics;
    private TaskbarDisplaySettings _draft;
    private TaskbarMonitorForm.TaskbarLayouts? _layouts;
    private uint _previewDpi;

    internal TaskbarDisplaySettings Selection { get; private set; }

    internal TaskbarLayoutForm(TaskbarDisplaySettings current, TaskbarFontSettings font,
        Func<TaskbarMetrics?> readMetrics)
    {
        Selection = current;
        _draft = current;
        _font = font;
        _readMetrics = readMetrics;
        Text = "TrafficMonitor — Disposition";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Ui.WindowBackground;
        ForeColor = Ui.TextColor;
        ClientSize = new Size(570, 512);

        Controls.Add(new Label
        {
            Text = "Choisis les mesures à afficher (haut, bas, puis colonne suivante).",
            Location = new Point(16, 16),
            AutoSize = true,
        });
        _measures = new CheckedListBox
        {
            AccessibleName = "Mesures du bandeau",
            Location = new Point(16, 40),
            Size = new Size(352, 224),
            IntegralHeight = false,
            BackColor = Ui.SurfaceBackground,
            ForeColor = Ui.TextColor,
        };
        foreach (TaskbarMeasureOption option in current.Measures)
            _measures.Items.Add(option, option.Visible);
        Controls.Add(_measures);

        _up = Ui.DialogButton("Monter", DialogResult.None, new Size(96, 30));
        _up.Location = new Point(384, 40);
        _up.Click += (_, _) => MoveMeasure(-1);
        _down = Ui.DialogButton("Descendre", DialogResult.None, new Size(96, 30));
        _down.Location = new Point(384, 76);
        _down.Click += (_, _) => MoveMeasure(1);
        Controls.Add(_up);
        Controls.Add(_down);
        _priority = new CheckBox
        {
            Text = "Prioritaire",
            Location = new Point(384, 119),
            AutoSize = true,
        };
        _priority.Click += (_, _) => SetPriority();
        Controls.Add(_priority);
        Controls.Add(new Label
        {
            Text = "★ À conserver si le bandeau compact complet ne tient pas.",
            Location = new Point(384, 145),
            Size = new Size(166, 68),
        });
        _measures.SelectedIndexChanged += (_, _) => UpdateSelectionButtons();
        _measures.SelectedIndex = 0;
        UpdateSelectionButtons();

        Controls.Add(new Label
        {
            Text = "Mode :",
            Location = new Point(16, 273),
            AutoSize = true,
        });
        _mode = new ComboBox
        {
            AccessibleName = "Mode du bandeau",
            Location = new Point(16, 295),
            Size = new Size(352, 26),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        _mode.Items.AddRange(["Automatique (compact si nécessaire)", "Normal", "Compact"]);
        _mode.SelectedIndex = (int)current.Mode;
        Controls.Add(_mode);

        Controls.Add(new Label
        {
            Text = "Aperçu sur l’écran principal",
            Location = new Point(16, 334),
            AutoSize = true,
        });
        var preview = new Panel
        {
            AutoScroll = true,
            Location = new Point(16, 355),
            Size = new Size(538, 72),
            BackColor = Color.FromArgb(15, 15, 20),
        };
        _previewImage = new PictureBox { SizeMode = PictureBoxSizeMode.AutoSize, TabStop = false };
        preview.Controls.Add(_previewImage);
        Controls.Add(preview);
        _previewStatus = new Label
        {
            AccessibleName = "Place disponible sur la barre des tâches principale",
            Location = new Point(16, 434),
            Size = new Size(538, 39),
        };
        Controls.Add(_previewStatus);
        _previewTimer = new System.Windows.Forms.Timer { Interval = 750 };
        _previewTimer.Tick += (_, _) => RefreshPreview();
        _mode.SelectedIndexChanged += (_, _) => UpdateDraft();
        // ItemCheck précède la mise à jour de la case.
        _measures.ItemCheck += (_, _) => BeginInvoke(UpdateDraft);

        var apply = Ui.DialogButton("Valider", DialogResult.None, new Size(90, 30));
        apply.Location = new Point(368, 474);
        apply.Click += (_, _) => ValidateSelection();
        var cancel = Ui.DialogButton("Annuler", DialogResult.Cancel, new Size(90, 30));
        cancel.Location = new Point(464, 474);
        Controls.Add(apply);
        Controls.Add(cancel);
        AcceptButton = apply;
        CancelButton = cancel;
        ActiveControl = _measures;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        RefreshPreview();
        _previewTimer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _previewTimer.Dispose();
            ReplacePreviewImage(null);
        }
        base.Dispose(disposing);
    }

    private void MoveMeasure(int step)
    {
        int index = _measures.SelectedIndex;
        int target = index + step;
        if (index < 0 || target < 0 || target >= _measures.Items.Count)
            return;

        object item = _measures.Items[index];
        bool isChecked = _measures.GetItemChecked(index);
        _measures.Items.RemoveAt(index);
        _measures.Items.Insert(target, item);
        _measures.SetItemChecked(target, isChecked);
        _measures.SelectedIndex = target;
        _measures.Focus();
        UpdateDraft();
    }

    private void SetPriority()
    {
        int index = _measures.SelectedIndex;
        if (index < 0)
            return;

        var option = (TaskbarMeasureOption)_measures.Items[index];
        bool isChecked = _measures.GetItemChecked(index);
        _measures.Items[index] = option with { Priority = _priority.Checked };
        _measures.SetItemChecked(index, isChecked);
        _measures.SelectedIndex = index;
        UpdateDraft();
    }

    private void UpdateSelectionButtons()
    {
        int index = _measures.SelectedIndex;
        _up.Enabled = index > 0;
        _down.Enabled = index >= 0 && index < _measures.Items.Count - 1;
        _priority.Enabled = index >= 0;
        _priority.Checked = index >= 0 && ((TaskbarMeasureOption)_measures.Items[index]).Priority;
    }

    private TaskbarDisplaySettings ReadSelection()
    {
        var measures = new TaskbarMeasureOption[_measures.Items.Count];
        for (int i = 0; i < measures.Length; i++)
            measures[i] = ((TaskbarMeasureOption)_measures.Items[i]) with { Visible = _measures.GetItemChecked(i) };
        return new TaskbarDisplaySettings(measures, (TaskbarDisplayMode)_mode.SelectedIndex);
    }

    private void UpdateDraft()
    {
        if (IsDisposed || Disposing)
            return;
        _draft = ReadSelection();
        _layouts = null;
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        TaskbarMonitorForm.TaskbarArea? area = TaskbarMonitorForm.ReadPrimaryTaskbar();
        uint dpi = area?.Dpi ?? (uint)DeviceDpi;
        if (_layouts is null || _previewDpi != dpi)
        {
            _layouts = TaskbarMonitorForm.CreateLayouts(_font, _draft, dpi);
            _previewDpi = dpi;
        }

        int count = _layouts.Normal.MeasureCount;
        if (count == 0)
        {
            ReplacePreviewImage(null);
            _previewStatus.Text = "Coche au moins une mesure pour voir l’aperçu.";
            return;
        }

        int available = area?.Space.Width ?? 0;
        var fitting = TaskbarMonitorForm.SelectLayout(_layouts, _draft.Mode, available);
        var layout = fitting ?? (_draft.Mode == TaskbarDisplayMode.Normal ? _layouts.Normal : _layouts.Compact);
        string mode = layout.Compact ? "Compact" : "Normal";
        string width = $"{layout.Width} px / {available} px libres";
        _previewStatus.Text = fitting is null
            ? $"Masqué : manque de place. Aperçu {mode.ToLowerInvariant()} ({width})."
            : layout.MeasureCount < count
                ? $"Prioritaires : {layout.MeasureCount} sur {count} mesures ({width})."
                : $"{mode} : {count} mesure(s) ({width}).";

        int height = area is { Space.Height: > 0 } ? area.Value.Space.Height : (int)(48 * dpi / 96);
        var bitmap = new Bitmap(layout.Width, height);
        try
        {
            using Graphics graphics = Graphics.FromImage(bitmap);
            TaskbarMonitorForm.DrawMetrics(graphics, height, _readMetrics(), _font.FamilyName, layout);
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
        ReplacePreviewImage(bitmap);
    }

    private void ReplacePreviewImage(Image? image)
    {
        Image? previous = _previewImage.Image;
        _previewImage.Image = image;
        previous?.Dispose();
    }

    private void ValidateSelection()
    {
        if (_measures.CheckedItems.Count == 0)
        {
            Ui.ShowMessage(this, "Coche au moins une mesure à afficher.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Selection = ReadSelection();
        DialogResult = DialogResult.OK;
    }
}
