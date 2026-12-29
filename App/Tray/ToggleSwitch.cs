namespace BHelper.App.Tray;

// A CheckBox drawn as a full-width row: text on the left, switch on the right.
// Keeps the CheckBox behavior (Space key, CheckedChanged, screen readers).
internal sealed class ToggleSwitch : CheckBox
{
    private Color _accent = TrayTheme.Text;

    public ToggleSwitch()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        AutoSize = false;
        Cursor = Cursors.Hand;
        ForeColor = TrayTheme.Text;
    }

    public Color Accent
    {
        get => _accent;
        set
        {
            if (_accent == value) return;
            _accent = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Parent?.BackColor ?? TrayTheme.Surface);

        var pad = TrayTheme.Scale(this, RowButton.PadX);
        var width = TrayTheme.Scale(this, 40);
        var height = TrayTheme.Scale(this, 20);
        var track = new RectangleF(Width - pad - width, (Height - height) / 2f, width - 1, height - 1);

        TextRenderer.DrawText(
            graphics, Text, Font,
            new Rectangle(pad, 0, Math.Max(0, (int)track.X - pad * 2), Height),
            ForeColor, RowButton.LeftText);

        var inset = TrayTheme.Scale(this, 4);
        var thumb = track.Height - inset * 2;
        if (Checked)
        {
            UiDraw.FillRounded(graphics, track, track.Height / 2f, _accent);
            using var brush = new SolidBrush(TrayTheme.OnAccent(_accent));
            graphics.FillEllipse(brush, track.Right - inset - thumb, track.Y + inset, thumb, thumb);
        }
        else
        {
            UiDraw.StrokeRounded(graphics, track, track.Height / 2f, TrayTheme.TextMuted, DeviceDpi / 96f);
            using var brush = new SolidBrush(TrayTheme.TextMuted);
            graphics.FillEllipse(brush, track.X + inset, track.Y + inset, thumb, thumb);
        }

        if (Focused && ShowFocusCues)
            UiDraw.StrokeRounded(
                graphics, new RectangleF(1, 1, Width - 3, Height - 3),
                TrayTheme.Scale(this, 6), TrayTheme.Text, DeviceDpi / 96f);
    }
}
