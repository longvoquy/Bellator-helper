using System.Drawing.Drawing2D;

namespace BHelper.App.Tray;

internal static class UiDraw
{
    public static GraphicsPath RoundedPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (d <= 0f)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(Graphics graphics, RectangleF rect, float radius, Color fill)
    {
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = RoundedPath(rect, radius);
        using var brush = new SolidBrush(fill);
        graphics.FillPath(brush, path);
    }

    public static void StrokeRounded(Graphics graphics, RectangleF rect, float radius, Color color, float width)
    {
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = RoundedPath(rect, radius);
        using var pen = new Pen(color, width);
        graphics.DrawPath(pen, path);
    }
}
