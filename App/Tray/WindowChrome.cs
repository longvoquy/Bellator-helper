using System.Runtime.InteropServices;

namespace BHelper.App.Tray;

// Rounded corners and dragging for the borderless windows.
internal static class WindowChrome
{
    private const int CornerRadius = 10;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    // Windows 11 rounds the window itself (smooth edge and shadow). Windows 10 needs a clipped region.
    public static void ApplyRoundedCorners(Form form)
    {
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            var corner = DwmwcpRound;
            _ = DwmSetWindowAttribute(form.Handle, DwmwaWindowCornerPreference, ref corner, sizeof(int));
            var border = ColorTranslator.ToWin32(TrayTheme.Border);
            _ = DwmSetWindowAttribute(form.Handle, DwmwaBorderColor, ref border, sizeof(int));
            return;
        }

        using var path = UiDraw.RoundedPath(
            new RectangleF(0, 0, form.Width, form.Height), TrayTheme.Scale(form, CornerRadius));
        var old = form.Region;
        form.Region = new Region(path);
        old?.Dispose();
    }

    public static void EnableDrag(Form form, params Control[] handles)
    {
        var dragging = false;
        var start = Point.Empty;

        foreach (var handle in handles)
        {
            handle.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                dragging = true;
                start = e.Location;
            };
            handle.MouseMove += (_, e) =>
            {
                if (!dragging) return;
                form.Location = new Point(form.Left + e.X - start.X, form.Top + e.Y - start.Y);
            };
            handle.MouseUp += (_, _) => dragging = false;
        }
    }
}
