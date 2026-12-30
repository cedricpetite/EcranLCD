namespace EcranLCD;

internal static partial class Ui
{
    internal static Color WindowBackground => SystemInformation.HighContrast
        ? SystemColors.Control : Color.FromArgb(31, 35, 44);
    internal static Color SurfaceBackground => SystemInformation.HighContrast
        ? SystemColors.Window : Color.FromArgb(40, 46, 57);
    internal static Color ButtonBackground => SystemInformation.HighContrast
        ? SystemColors.Control : Color.FromArgb(51, 63, 83);
    internal static Color TextColor => SystemInformation.HighContrast ? SystemColors.ControlText : Color.White;
    internal static Color SecondaryText => SystemInformation.HighContrast
        ? SystemColors.ControlText : Color.FromArgb(205, 214, 228);
    internal static Color AlertText => SystemInformation.HighContrast
        ? SystemColors.ControlText : Color.FromArgb(255, 164, 164);

    internal static ToolTip CreateToolTip()
    {
        var toolTip = new ToolTip();
        if (SystemInformation.HighContrast)
            return toolTip;

        toolTip.BackColor = SurfaceBackground;
        toolTip.ForeColor = TextColor;
        toolTip.OwnerDraw = true;
        toolTip.Draw += (_, e) =>
        {
            e.DrawBackground();
            e.DrawBorder();
            e.DrawText();
        };
        return toolTip;
    }

    internal static Color TextOnColor(Color background)
    {
        static double Linear(byte channel)
        {
            double normalized = channel / 255.0;
            return normalized <= 0.04045 ? normalized / 12.92 : Math.Pow((normalized + 0.055) / 1.055, 2.4);
        }

        double luminance = 0.2126 * Linear(background.R) + 0.7152 * Linear(background.G) + 0.0722 * Linear(background.B);
        return luminance > 0.179 ? Color.Black : Color.White;
    }

    internal static DialogResult ShowMessage(string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon,
        bool defaultToCancel = false) => ShowMessage(null, text, title, buttons, icon, defaultToCancel);

    // Les boîtes de message Win32 restent claires même en mode sombre WinForms.
    internal static DialogResult ShowMessage(IWin32Window? owner, string text, string title,
        MessageBoxButtons buttons, MessageBoxIcon icon, bool defaultToCancel = false)
    {
        if (SystemInformation.HighContrast)
            return MessageBox.Show(owner, text, title, buttons, icon,
                defaultToCancel && buttons != MessageBoxButtons.OK
                    ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1);

        using Bitmap iconImage = (icon switch
        {
            MessageBoxIcon.Error => SystemIcons.Error,
            MessageBoxIcon.Warning => SystemIcons.Warning,
            MessageBoxIcon.Question => SystemIcons.Question,
            _ => SystemIcons.Information,
        }).ToBitmap();
        using var form = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = owner is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent,
            ShowInTaskbar = false,
            MinimizeBox = false,
            MaximizeBox = false,
            AutoScaleMode = AutoScaleMode.Dpi,
            AutoScaleDimensions = new SizeF(96, 96),
            BackColor = WindowBackground,
            ForeColor = TextColor,
        };
        var content = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var message = new Label
        {
            Text = text,
            Location = new Point(64, 18),
            MaximumSize = new Size(420, 0),
            AutoSize = true,
            UseMnemonic = false,
        };
        content.Controls.Add(new PictureBox
        {
            Image = iconImage,
            Location = new Point(16, 16),
            Size = new Size(32, 32),
            SizeMode = PictureBoxSizeMode.Zoom,
        });
        content.Controls.Add(message);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            Padding = new Padding(12, 8, 12, 8),
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = SurfaceBackground,
            WrapContents = false,
        };
        bool confirm = buttons == MessageBoxButtons.YesNo;
        var primary = DialogButton(confirm ? "Oui" : "OK", confirm ? DialogResult.Yes : DialogResult.OK,
            new Size(90, 30));
        if (confirm || buttons == MessageBoxButtons.OKCancel)
        {
            var cancel = DialogButton(confirm ? "Non" : "Annuler", confirm ? DialogResult.No : DialogResult.Cancel,
                primary.Size);
            cancel.TabIndex = 1;
            actions.Controls.Add(cancel);
            form.CancelButton = cancel;
        }
        else
            form.CancelButton = primary;
        actions.Controls.Add(primary);
        form.Controls.Add(content);
        form.Controls.Add(actions);
        form.AcceptButton = primary;
        Size measured = message.PreferredSize;
        form.ClientSize = new Size(Math.Max(320, measured.Width + 98), Math.Clamp(measured.Height + 36, 64, 350) + actions.Height);
        form.ActiveControl = defaultToCancel && form.CancelButton is Control cancelControl ? cancelControl : primary;
        return form.ShowDialog(owner);
    }

    private sealed class DialogActionButton : Button
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Enabled || SystemInformation.HighContrast)
            {
                base.OnPaint(e);
                return;
            }

            // Le rendu WinForms des boutons plats ignore ForeColor quand ils sont désactivés.
            e.Graphics.Clear(SurfaceBackground);
            ControlPaint.DrawBorder(e.Graphics, ClientRectangle, Color.FromArgb(64, 74, 91), ButtonBorderStyle.Solid);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, SecondaryText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}
