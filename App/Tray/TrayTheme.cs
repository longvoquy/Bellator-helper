using BHelper.App.Power;

namespace BHelper.App.Tray;

internal static class TrayTheme
{
    public const string FontFamily = "Segoe UI";
    private const string SemiboldFamily = "Segoe UI Semibold";

    // Point fonts for the tray menu and tooltips, which Windows scales itself.
    public static readonly Font SectionLabel = new(FontFamily, 9f, FontStyle.Bold);
    public static readonly Font Body = new(FontFamily, 9f);

    public static readonly Color Background = Color.FromArgb(31, 31, 33);
    public static readonly Color Surface = Color.FromArgb(43, 43, 46);
    public static readonly Color SurfaceHover = Color.FromArgb(54, 54, 58);
    public static readonly Color Border = Color.FromArgb(58, 58, 62);
    public static readonly Color Track = Color.FromArgb(78, 78, 84);
    public static readonly Color Text = Color.FromArgb(243, 243, 243);
    public static readonly Color TextMuted = Color.FromArgb(170, 170, 177);
    public static readonly Color TextDisabled = Color.FromArgb(118, 118, 124);

    public static readonly Color Success = Color.FromArgb(108, 203, 120);
    private static readonly Color TempWarm = Color.FromArgb(255, 200, 61);
    public static readonly Color Danger = Color.FromArgb(255, 107, 107);

    private static readonly Dictionary<(int Pixels, bool Semibold), Font> Fonts = [];

    // Accent color of a performance mode: selected mode button, switches, sliders and bars.
    public static Color ModeAccent(PowerModeKind kind) => kind switch
    {
        PowerModeKind.Silent => Color.FromArgb(150, 128, 255),
        PowerModeKind.Balanced => Color.FromArgb(240, 240, 240),
        PowerModeKind.Beast => Color.FromArgb(226, 170, 66),
        PowerModeKind.Battle => Color.FromArgb(240, 80, 68),
        _ => Text
    };

    // Text or thumb color that stays readable on top of an accent fill.
    public static Color OnAccent(Color accent) =>
        accent.R * 0.299 + accent.G * 0.587 + accent.B * 0.114 > 128 ? Background : Text;

    public static Color TempColor(float celsius) => celsius switch
    {
        <= 0f => TextMuted,
        < 70f => Success,
        <= 85f => TempWarm,
        _ => Danger
    };

    public static Color Blend(Color back, Color front, float amount) => Color.FromArgb(
        (int)(back.R + (front.R - back.R) * amount),
        (int)(back.G + (front.G - back.G) * amount),
        (int)(back.B + (front.B - back.B) * amount));

    // Logical (96 DPI) size to device pixels.
    public static int Scale(Control control, int logical) =>
        (int)Math.Round(logical * control.DeviceDpi / 96.0);

    // Pixel font for the DPI of the control's monitor. Cached for the app lifetime; UI thread only.
    public static Font UiFont(Control control, int logicalPixels, bool semibold = false)
    {
        var key = (Scale(control, logicalPixels), semibold);
        if (!Fonts.TryGetValue(key, out var font))
        {
            font = new Font(semibold ? SemiboldFamily : FontFamily, key.Item1, FontStyle.Regular, GraphicsUnit.Pixel);
            Fonts[key] = font;
        }

        return font;
    }
}
