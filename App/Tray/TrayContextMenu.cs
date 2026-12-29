using System.Runtime.InteropServices;

namespace BHelper.App.Tray;

// The tray menu is a top-level window without an owner. Unless it is a tool window,
// Windows gives it a button on the taskbar while it is open.
internal sealed class TrayContextMenu : ContextMenuStrip
{
    private const int WsExToolWindow = 0x00000080;
    private const int WsExAppWindow = 0x00040000;

    // The app must take the foreground first. Otherwise a click outside or Esc never reaches the
    // menu and it stays open. NotifyIcon does this itself only for an assigned ContextMenuStrip.
    public void ShowAtCursor()
    {
        SetForegroundWindow(Handle);
        Show(Cursor.Position);
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WsExToolWindow;
            cp.ExStyle &= ~WsExAppWindow;
            return cp;
        }
    }
}
