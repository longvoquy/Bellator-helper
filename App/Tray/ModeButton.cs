using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using BHelper.App.Power;

namespace BHelper.App.Tray;

internal sealed class ModeButton : UiButton
{
    private readonly Color _accent;
    private readonly Image? _icon;
    private bool _selected;

    public ModeButton(PowerModeKind kind, string label, Image? icon)
    {
        Kind = kind;
        _accent = TrayTheme.ModeAccent(kind);
        _icon = icon;
        Text = label;
        TabStop = false;
    }

    public PowerModeKind Kind { get; }

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _icon?.Dispose();

        base.Dispose(disposing);
    }

    protected override void PaintButton(Graphics graphics)
    {
        var fill = Hovered ? TrayTheme.SurfaceHover : TrayTheme.Surface;
        if (_selected)
            fill = TrayTheme.Blend(fill, _accent, 0.16f);

        var stroke = _selected ? 1.5f * DeviceDpi / 96f : 1f;
        var rect = RectangleF.Inflate(PaintBounds, -stroke / 2f, -stroke / 2f);
        var radius = S(CardPanel.Radius);
        UiDraw.FillRounded(graphics, rect, radius, fill);
        UiDraw.StrokeRounded(graphics, rect, radius, _selected ? _accent : TrayTheme.Border, stroke);

        var iconSize = S(22);
        var gap = S(5);
        var textHeight = TextRenderer.MeasureText(graphics, Text, Font, Size, TextFormatFlags.NoPadding).Height;
        var top = (Height - iconSize - gap - textHeight) / 2;

        if (_icon is not null)
            DrawIcon(graphics, new Rectangle((Width - iconSize) / 2, top, iconSize, iconSize), _selected ? _accent : ForeColor);

        TextRenderer.DrawText(
            graphics, Text, Font,
            new Rectangle(0, top + iconSize + gap, Width, textHeight),
            ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix
            | TextFormatFlags.NoPadding);
    }

    // The source icons are single-color: keep their alpha and replace the color.
    private void DrawIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix
        {
            Matrix00 = 0f,
            Matrix11 = 0f,
            Matrix22 = 0f,
            Matrix40 = color.R / 255f,
            Matrix41 = color.G / 255f,
            Matrix42 = color.B / 255f
        });

        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(_icon!, bounds, 0, 0, _icon!.Width, _icon.Height, GraphicsUnit.Pixel, attributes);
    }
}
