using System.Drawing.Drawing2D;

namespace BHelper.App.Tray;

// Base for hand-painted buttons: tracks hover and press, clears the background and draws the focus ring.
internal abstract class UiButton : Button
{
    protected UiButton()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        Cursor = Cursors.Hand;
        ForeColor = TrayTheme.Text;
    }

    protected bool Hovered { get; private set; }
    protected bool Pressed { get; private set; }
    protected RectangleF PaintBounds => new(0, 0, Width - 1, Height - 1);

    protected int S(int logical) => TrayTheme.Scale(this, logical);

    protected abstract void PaintButton(Graphics graphics);

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? TrayTheme.Background);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        PaintButton(e.Graphics);

        if (Focused && ShowFocusCues)
            UiDraw.StrokeRounded(
                e.Graphics, new RectangleF(1, 1, Width - 3, Height - 3), S(6), TrayTheme.Text, DeviceDpi / 96f);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        Hovered = true;
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        Hovered = false;
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        Pressed = mevent.Button == MouseButtons.Left;
        base.OnMouseDown(mevent);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        Pressed = false;
        base.OnMouseUp(mevent);
        Invalidate();
    }

    // Hiding the window under the cursor sends no MouseLeave, which would leave the hover color stuck.
    protected override void OnVisibleChanged(EventArgs e)
    {
        Hovered = false;
        Pressed = false;
        base.OnVisibleChanged(e);
    }
}

// Full-width settings row: text on the left, current value on the right, whole row clickable.
internal sealed class RowButton : UiButton
{
    public const int PadX = 12;
    public const TextFormatFlags LeftText =
        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    private string _value = string.Empty;

    public string Value
    {
        get => _value;
        set
        {
            if (_value == value) return;
            _value = value;
            AccessibleDescription = value;
            Invalidate();
        }
    }

    protected override void PaintButton(Graphics graphics)
    {
        if (Hovered)
            UiDraw.FillRounded(graphics, PaintBounds, S(6), TrayTheme.SurfaceHover);

        var pad = S(PadX);
        var rect = new Rectangle(pad, 0, Width - pad * 2, Height);
        var labelWidth = TextRenderer.MeasureText(graphics, Text, Font, rect.Size, LeftText).Width;
        TextRenderer.DrawText(graphics, Text, Font, rect, ForeColor, LeftText);

        var valueLeft = rect.X + labelWidth + pad;
        TextRenderer.DrawText(
            graphics, _value, Font,
            new Rectangle(valueLeft, 0, Math.Max(0, rect.Right - valueLeft), Height),
            TrayTheme.TextMuted, LeftText | TextFormatFlags.Right);
    }
}

internal sealed class CloseButton : UiButton
{
    public CloseButton()
    {
        TabStop = false;
        AccessibleName = "Close";
    }

    protected override void PaintButton(Graphics graphics)
    {
        if (Hovered)
            UiDraw.FillRounded(graphics, PaintBounds, S(6), Pressed ? TrayTheme.Surface : TrayTheme.SurfaceHover);

        using var pen = new Pen(TrayTheme.Text, 1.2f * DeviceDpi / 96f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var cx = (Width - 1) / 2f;
        var cy = (Height - 1) / 2f;
        var half = 4.5f * DeviceDpi / 96f;
        graphics.DrawLine(pen, cx - half, cy - half, cx + half, cy + half);
        graphics.DrawLine(pen, cx - half, cy + half, cx + half, cy - half);
    }
}

// Pushpin toggle, dev builds only. Filled while the dashboard is kept on top.
internal sealed class PinButton : UiButton
{
    private bool _pinned;

    public PinButton()
    {
        TabStop = false;
        AccessibleName = "Keep on top";
    }

    public bool Pinned
    {
        get => _pinned;
        set
        {
            if (_pinned == value) return;
            _pinned = value;
            Invalidate();
        }
    }

    protected override void PaintButton(Graphics graphics)
    {
        if (_pinned)
            UiDraw.FillRounded(graphics, PaintBounds, S(6), TrayTheme.Text);
        else if (Hovered)
            UiDraw.FillRounded(graphics, PaintBounds, S(6), Pressed ? TrayTheme.Surface : TrayTheme.SurfaceHover);

        var color = _pinned ? TrayTheme.Background : TrayTheme.Text;
        var d = DeviceDpi / 96f;
        using var pen = new Pen(color, 1.4f * d) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var brush = new SolidBrush(color);
        var cx = (Width - 1) / 2f;
        var cy = (Height - 1) / 2f;

        // Cap, body, collar and needle.
        graphics.DrawLine(pen, cx - 4 * d, cy - 7 * d, cx + 4 * d, cy - 7 * d);
        graphics.FillRectangle(brush, cx - 2.5f * d, cy - 7 * d, 5 * d, 7 * d);
        graphics.DrawLine(pen, cx - 5 * d, cy + d, cx + 5 * d, cy + d);
        graphics.DrawLine(pen, cx, cy + d, cx, cy + 8 * d);
    }
}

// Standard push button. With an accent it is the primary action, without one it is secondary.
internal sealed class ActionButton : UiButton
{
    private Color? _accent;

    public Color? Accent
    {
        get => _accent;
        set
        {
            if (_accent == value) return;
            _accent = value;
            Invalidate();
        }
    }

    protected override void PaintButton(Graphics graphics)
    {
        var accent = Enabled ? _accent : null;
        var fill = accent ?? TrayTheme.Surface;
        if (Pressed)
            fill = TrayTheme.Blend(fill, TrayTheme.Background, 0.25f);
        else if (Hovered && Enabled)
            fill = accent is null ? TrayTheme.SurfaceHover : TrayTheme.Blend(fill, TrayTheme.Background, 0.12f);

        UiDraw.FillRounded(graphics, PaintBounds, S(6), fill);
        if (accent is null)
            UiDraw.StrokeRounded(graphics, PaintBounds, S(6), TrayTheme.Border, 1f);

        TextRenderer.DrawText(
            graphics, Text, Font, ClientRectangle,
            !Enabled ? TrayTheme.TextDisabled : accent is { } color ? TrayTheme.OnAccent(color) : ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            | TextFormatFlags.NoPrefix);
    }
}
