namespace BHelper.App.Tray;

internal sealed class ThinProgressBar : Control
{
    private float _percent;
    private Color _accent = TrayTheme.Text;

    public ThinProgressBar()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    public float Percent
    {
        get => _percent;
        set
        {
            var clamped = Math.Clamp(value, 0f, 100f);
            if (clamped == _percent) return;
            _percent = clamped;
            Invalidate();
        }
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
        e.Graphics.Clear(Parent?.BackColor ?? TrayTheme.Surface);

        var radius = (Height - 1) / 2f;
        UiDraw.FillRounded(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), radius, TrayTheme.Track);

        if (_percent <= 0f) return;

        // Never narrower than its own height, so the rounded ends keep their shape.
        var width = Math.Max(Height - 1, (Width - 1) * _percent / 100f);
        UiDraw.FillRounded(e.Graphics, new RectangleF(0, 0, width, Height - 1), radius, _accent);
    }
}
