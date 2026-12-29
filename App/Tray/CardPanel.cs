namespace BHelper.App.Tray;

// Rounded surface that groups related controls. Children inherit the card color as their background.
internal sealed class CardPanel : Panel
{
    public const int Radius = 8;

    public CardPanel()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        BackColor = TrayTheme.Surface;
        ForeColor = TrayTheme.Text;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? TrayTheme.Background);

        var rect = new RectangleF(0, 0, Width - 1, Height - 1);
        var radius = TrayTheme.Scale(this, Radius);
        UiDraw.FillRounded(e.Graphics, rect, radius, BackColor);
        UiDraw.StrokeRounded(e.Graphics, rect, radius, TrayTheme.Border, 1f);
    }
}
