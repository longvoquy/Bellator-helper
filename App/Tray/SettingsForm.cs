using BHelper.App.Power;
using BHelper.App.Utils;

namespace BHelper.App.Tray;

// Dashboard. Sizes are logical (96 DPI) and scaled with DeviceDpi in LayoutControls.
public sealed class SettingsForm : Form
{
    private const int FormW = 400;
    private const int Pad = 16;
    private const int Gap = 8;
    private const int HeaderH = 48;
    private const int ModeButtonH = 72;
    private const int TempCardH = 92;
    private const int UsageCardH = 54;
    private const int RowH = 38;
    private const int CardInset = 4;
    private const int ScreenMargin = 12;

    private readonly Label titleLabel = new();
    private readonly Label versionLabel = new() { ForeColor = TrayTheme.TextMuted };
    private readonly CloseButton closeButton = new();
    private readonly PinButton? pinButton = AppBranding.IsDevBuild ? new() : null;
    private readonly TempCard cpuCard = new("CPU");
    private readonly TempCard gpuCard = new("GPU");
    private readonly UsageCard ramCard = new("RAM");
    private readonly UsageCard batteryCard = new("Battery");
    private readonly CardPanel settingsCard = new();
    private readonly RowButton fanRow = new() { Text = "Fan" };
    private readonly RowButton hotkeyRow = new() { Text = "Mode key" };
    private readonly ToggleSwitch startupCheckBox = new() { Text = "Run at startup" };
    private readonly Settings _settings;
    private readonly ToolTip _toolTip = new() { AutoPopDelay = 20000, InitialDelay = 300, ReshowDelay = 100 };
    private readonly List<ModeButton> _modeButtons = [];

    private bool _hasBattery;
    private bool _startupCheckUpdating;
    private bool _capturingHotkey;

    public sealed record HotkeyRequest(int Modifiers, int Key);

    public event EventHandler<PowerModeKind>? ModeChangeRequested;
    public event EventHandler? FanControlRequested;
    public event EventHandler<HotkeyRequest>? HotkeyChangeRequested;

    private int S(int logical) => TrayTheme.Scale(this, logical);

    public SettingsForm(Settings settings)
    {
        _settings = settings;

        SuspendLayout();
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = TrayTheme.Background;
        ForeColor = TrayTheme.Text;
        DoubleBuffered = true;
        Icon = AppIconHelper.CreateTrayIcon();

        titleLabel.Text = AppBranding.ShortName;
        titleLabel.TextAlign = ContentAlignment.MiddleLeft;
        versionLabel.Text = $"v{UpdateChecker.CurrentVersion}";
        versionLabel.TextAlign = ContentAlignment.MiddleLeft;
        if (pinButton is not null)
            SetUpDevControls(pinButton);

        BuildModeButtons();
        settingsCard.Controls.AddRange([fanRow, hotkeyRow, startupCheckBox]);
        batteryCard.Panel.Visible = false;
        Controls.AddRange(
            [cpuCard.Panel, gpuCard.Panel, ramCard.Panel, batteryCard.Panel, settingsCard, titleLabel, versionLabel, closeButton]);

        LayoutControls();
        ResumeLayout(false);

        ConfigureStartupCheck();
        WireEvents();
        RefreshSettingsView();
        HighlightModeButton(PowerMode.Current);
    }

    public void PositionBottomRight()
    {
        var screen = Screen.FromPoint(Cursor.Position)
                     ?? Screen.PrimaryScreen
                     ?? Screen.AllScreens[0];
        var area = screen.WorkingArea;

        // Enter the target screen first: its DPI decides the window size used below.
        if (!Visible)
        {
            _ = Handle;
            Location = area.Location;
        }

        Left = area.Right - Width - S(ScreenMargin);
        Top = area.Bottom - Height - S(ScreenMargin);
    }

    public void ShowAll()
    {
        if (IsDisposed) return;
        Show();
        WindowState = FormWindowState.Normal;
        BringToFront();
        Activate();
        Focus();
        TopMost = true;
        TopMost = pinButton?.Pinned == true;
    }

    public void HideAll() => Hide();

    // Dev builds only. "Run at startup" stores the exe path, so a dev build must not change it.
    private void SetUpDevControls(PinButton pin)
    {
        versionLabel.Text += " DEV";
        pin.Click += (_, _) =>
        {
            pin.Pinned = !pin.Pinned;
            TopMost = pin.Pinned;
        };
        _toolTip.SetToolTip(pin, "Keep on top");
        Controls.Add(pin);
        startupCheckBox.Text = "Run at startup (locked in dev build)";
        startupCheckBox.Enabled = false;
    }

    internal void ApplySnapshot(HardwareSnapshot snapshot, PowerModeKind mode)
    {
        var needsAdmin = snapshot.CpuTemp <= 0f && !AdminHelper.IsRunningAsAdministrator();
        var cpuDetail = needsAdmin ? "Run as admin" : $"Fan {snapshot.CpuFanRpm} RPM";
        // Dev builds also show the latest single reading, to compare the average with other tools.
        if (AppBranding.IsDevBuild && snapshot.CpuTempNow > 0f)
            cpuDetail += $"  \u00B7  now {snapshot.CpuTempNow:0}°";
        cpuCard.Update(snapshot.CpuTemp, cpuDetail);
        gpuCard.Update(snapshot.GpuTemp, $"Fan {snapshot.GpuFanRpm} RPM");
        ramCard.Update(FormatRam(snapshot), snapshot.RamUsagePercent);
        batteryCard.Update(FormatBattery(snapshot), snapshot.BatteryPercent);

        fanRow.Value = _settings.FanLimitEnabled ? "Limited  \u203A" : "Auto  \u203A";

        SetBatteryVisible(snapshot.HasBattery);

        // Child controls do not inherit tooltips, so set it on every part of the card.
        foreach (var part in batteryCard.Parts)
            _toolTip.SetToolTip(part, snapshot.BatteryTooltip);

        HighlightModeButton(mode);
    }

    // The card can appear while the dashboard is already open. Keep the bottom edge fixed so the
    // taller form grows upward instead of sliding off the bottom of the screen.
    private void SetBatteryVisible(bool visible)
    {
        if (_hasBattery == visible)
            return;

        var bottom = Bottom;
        _hasBattery = visible;
        batteryCard.Panel.Visible = visible;
        LayoutControls();

        if (Visible)
            Top = bottom - Height;
    }

    private static string FormatBattery(HardwareSnapshot snapshot)
    {
        if (!snapshot.HasBattery)
            return "--";

        var health = snapshot.BatteryHealthPercent > 0 ? $"{snapshot.BatteryHealthPercent}%" : "--";
        return $"{snapshot.BatteryPercent}%  \u00B7  {snapshot.BatteryStateText}  \u00B7  Health {health}  \u00B7  {snapshot.BatteryCycles} cycles";
    }

    private static string FormatRam(HardwareSnapshot snapshot) =>
        snapshot.RamTotalGb > 0f
            ? $"{snapshot.RamUsagePercent:0}%  \u00B7  {snapshot.RamUsedGb:0.0} / {snapshot.RamTotalGb:0} GB"
            : "--";

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        WindowChrome.ApplyRoundedCorners(this);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);

        if (IsHandleCreated && ClientSize.Width > 0 && ClientSize.Height > 0)
            WindowChrome.ApplyRoundedCorners(this);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        LayoutControls();
    }

    private void LayoutControls()
    {
        SuspendLayout();

        var left = S(Pad);
        var width = S(FormW) - left * 2;
        var gap = S(Gap);
        var closeSize = S(32);

        titleLabel.Font = TrayTheme.UiFont(this, 16, semibold: true);
        titleLabel.SetBounds(left, 0, TextRenderer.MeasureText(titleLabel.Text, titleLabel.Font).Width, S(HeaderH));
        versionLabel.Font = TrayTheme.UiFont(this, 12);
        closeButton.SetBounds(left + width - closeSize + S(6), (S(HeaderH) - closeSize) / 2, closeSize, closeSize);
        pinButton?.SetBounds(closeButton.Left - closeSize, closeButton.Top, closeSize, closeSize);
        var headerButtonsLeft = pinButton?.Left ?? closeButton.Left;
        versionLabel.SetBounds(titleLabel.Right, S(2), headerButtonsLeft - titleLabel.Right, S(HeaderH) - S(2));

        var top = S(HeaderH);
        var modeWidth = (width - gap * (_modeButtons.Count - 1)) / _modeButtons.Count;
        for (var i = 0; i < _modeButtons.Count; i++)
        {
            _modeButtons[i].Font = TrayTheme.UiFont(this, 12);
            _modeButtons[i].SetBounds(left + i * (modeWidth + gap), top, modeWidth, S(ModeButtonH));
        }

        top += S(ModeButtonH) + gap;
        var half = (width - gap) / 2;
        cpuCard.Layout(new Rectangle(left, top, half, S(TempCardH)));
        gpuCard.Layout(new Rectangle(left + width - half, top, half, S(TempCardH)));

        top += S(TempCardH) + gap;
        ramCard.Layout(new Rectangle(left, top, width, S(UsageCardH)));
        top += S(UsageCardH) + gap;

        if (_hasBattery)
        {
            batteryCard.Layout(new Rectangle(left, top, width, S(UsageCardH)));
            top += S(UsageCardH) + gap;
        }

        var inset = S(CardInset);
        var rowTop = inset;
        foreach (var row in new Control[] { fanRow, hotkeyRow, startupCheckBox })
        {
            row.Font = TrayTheme.UiFont(this, 13);
            row.SetBounds(inset, rowTop, width - inset * 2, S(RowH));
            rowTop += S(RowH);
        }

        settingsCard.SetBounds(left, top, width, rowTop + inset);
        top += settingsCard.Height;

        ClientSize = new Size(S(FormW), top + S(Pad));
        ResumeLayout(false);
        Invalidate(true);
    }

    private void BuildModeButtons()
    {
        foreach (var profile in PerformanceProfile.All)
        {
            var button = new ModeButton(profile.Kind, profile.Name, LoadModeButtonIcon(profile.Kind));
            button.Click += (_, _) =>
            {
                HighlightModeButton(profile.Kind);
                ModeChangeRequested?.Invoke(this, profile.Kind);
            };

            _modeButtons.Add(button);
            Controls.Add(button);
        }
    }

    private async void ConfigureStartupCheck()
    {
        startupCheckBox.CheckedChanged += OnStartupCheckChanged;

        // schtasks.exe query is slow; run it off the UI thread and update the checkbox afterwards.
        var enabled = await Task.Run(StartupHelper.IsEnabled);
        if (IsDisposed)
            return;

        _startupCheckUpdating = true;
        startupCheckBox.Checked = enabled;
        _startupCheckUpdating = false;
    }

    private void WireEvents()
    {
        closeButton.Click += (_, _) => HideAll();
        fanRow.Click += (_, _) => FanControlRequested?.Invoke(this, EventArgs.Empty);
        hotkeyRow.Click += (_, _) => BeginHotkeyCapture();
        WindowChrome.EnableDrag(this, this, titleLabel, versionLabel);

        _toolTip.OwnerDraw = true;
        _toolTip.Popup += OnToolTipPopup;
        _toolTip.Draw += OnToolTipDraw;

        KeyPreview = true;
        KeyDown += OnFormKeyDown;
        FormClosing += OnFormClosing;
    }

    // Keep the hotkey row in sync with Settings.
    public void RefreshSettingsView()
    {
        RefreshHotkeyText();
    }

    private void BeginHotkeyCapture()
    {
        _capturingHotkey = true;
        RefreshHotkeyText();
    }

    // Win32 MOD_ALT = 0x0001, MOD_CONTROL = 0x0002, MOD_SHIFT = 0x0004.
    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_capturingHotkey) return;

        e.SuppressKeyPress = true;

        if (e.KeyCode == Keys.Escape)
        {
            _capturingHotkey = false;
            RefreshHotkeyText();
            return;
        }

        if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
            return;

        var modifiers = 0;
        if (e.Alt) modifiers |= 0x0001;
        if (e.Control) modifiers |= 0x0002;
        if (e.Shift) modifiers |= 0x0004;

        // Require a modifier so a bare key (like P) is not captured system-wide.
        if (modifiers == 0) return;

        _capturingHotkey = false;
        HotkeyChangeRequested?.Invoke(this, new HotkeyRequest(modifiers, (int)e.KeyCode));
    }

    private void RefreshHotkeyText()
    {
        hotkeyRow.Value = _capturingHotkey
            ? "Press keys... (Esc to cancel)"
            : FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
    }

    // Fn+F10 always works; a custom hotkey is an addition to it.
    private static string FormatHotkey(int modifiers, int key)
    {
        if (key == 0xFF) return "Fn+F10";

        var parts = new List<string>();
        if ((modifiers & 0x0002) != 0) parts.Add("Ctrl");
        if ((modifiers & 0x0001) != 0) parts.Add("Alt");
        if ((modifiers & 0x0004) != 0) parts.Add("Shift");
        parts.Add(((Keys)key).ToString());
        return $"Fn+F10 or {string.Join(" + ", parts)}";
    }

    private async void OnStartupCheckChanged(object? sender, EventArgs e)
    {
        if (_startupCheckUpdating) return;

        // schtasks.exe is slow; run it off the UI thread and ignore clicks until it answers.
        // Not Enabled = false: the greyed-out text would blink on every toggle.
        var enable = startupCheckBox.Checked;
        bool ok;
        startupCheckBox.AutoCheck = false;
        try
        {
            ok = await Task.Run(() => enable ? StartupHelper.Enable() : StartupHelper.Disable());
        }
        finally
        {
            startupCheckBox.AutoCheck = true;
        }

        if (ok || IsDisposed) return;

        _startupCheckUpdating = true;
        startupCheckBox.Checked = !startupCheckBox.Checked;
        _startupCheckUpdating = false;

        MessageBox.Show(
            "Could not update startup settings.",
            AppBranding.FullName,
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }

    private Image? LoadModeButtonIcon(PowerModeKind kind)
    {
        var file = kind switch
        {
            PowerModeKind.Silent => "gauge_left_32.png",
            PowerModeKind.Balanced => "gauge_balanced_32.png",
            PowerModeKind.Beast => "gauge_up_32.png",
            PowerModeKind.Battle => "gauge_right_32.png",
            _ => null
        };
        if (file is null) return null;

        return ResourceImageHelper.Load(file);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _toolTip.Dispose();

        base.Dispose(disposing);
    }

    // Dark tooltip drawn by hand so it matches the dashboard. Width is capped so long text wraps.
    private const int ToolTipMaxWidth = 240;
    private const int ToolTipPadX = 10;
    private const int ToolTipPadY = 8;
    private const int ToolTipLineGap = 4;
    private const TextFormatFlags ToolTipTextFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    private static void SplitToolTip(string? text, out string title, out string body)
    {
        var parts = (text ?? string.Empty).Split('\n', 2);
        title = parts[0];
        body = parts.Length > 1 ? parts[1] : string.Empty;
    }

    private void OnToolTipPopup(object? sender, PopupEventArgs e)
    {
        if (sender is not ToolTip tip || e.AssociatedControl is null)
            return;

        SplitToolTip(tip.GetToolTip(e.AssociatedControl), out var title, out var body);

        var padX = S(ToolTipPadX);
        var padY = S(ToolTipPadY);
        var textLimit = new Size(S(ToolTipMaxWidth) - padX * 2, int.MaxValue);

        var titleSize = TextRenderer.MeasureText(title, TrayTheme.SectionLabel, textLimit, ToolTipTextFlags);
        var bodySize = body.Length == 0
            ? Size.Empty
            : TextRenderer.MeasureText(body, TrayTheme.Body, textLimit, ToolTipTextFlags);
        var gap = body.Length == 0 ? 0 : S(ToolTipLineGap);

        e.ToolTipSize = new Size(
            Math.Max(titleSize.Width, bodySize.Width) + padX * 2,
            titleSize.Height + gap + bodySize.Height + padY * 2);
    }

    private void OnToolTipDraw(object? sender, DrawToolTipEventArgs e)
    {
        SplitToolTip(e.ToolTipText, out var title, out var body);

        using (var background = new SolidBrush(TrayTheme.Surface))
            e.Graphics.FillRectangle(background, e.Bounds);

        using (var border = new Pen(TrayTheme.Border))
            e.Graphics.DrawRectangle(border, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);

        var padX = S(ToolTipPadX);
        var padY = S(ToolTipPadY);
        var contentWidth = e.Bounds.Width - padX * 2;
        var textLimit = new Size(contentWidth, int.MaxValue);

        var titleHeight = TextRenderer.MeasureText(title, TrayTheme.SectionLabel, textLimit, ToolTipTextFlags).Height;
        TextRenderer.DrawText(
            e.Graphics, title, TrayTheme.SectionLabel,
            new Rectangle(e.Bounds.X + padX, e.Bounds.Y + padY, contentWidth, titleHeight),
            TrayTheme.TextMuted, ToolTipTextFlags);

        if (body.Length == 0)
            return;

        var bodyTop = e.Bounds.Y + padY + titleHeight + S(ToolTipLineGap);
        TextRenderer.DrawText(
            e.Graphics, body, TrayTheme.Body,
            new Rectangle(e.Bounds.X + padX, bodyTop, contentWidth, e.Bounds.Bottom - padY - bodyTop),
            TrayTheme.Text, ToolTipTextFlags);
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason != CloseReason.UserClosing) return;
        e.Cancel = true;
        HideAll();
    }

    private void HighlightModeButton(PowerModeKind mode)
    {
        foreach (var button in _modeButtons)
            button.Selected = button.Kind == mode;

        var accent = TrayTheme.ModeAccent(mode);
        ramCard.Bar.Accent = accent;
        batteryCard.Bar.Accent = accent;
        startupCheckBox.Accent = accent;
    }

    private static Label CardLabel(string text, Color color, ContentAlignment align) => new()
    {
        Text = text,
        ForeColor = color,
        TextAlign = align,
        AutoSize = false,
        UseMnemonic = false
    };

    // Name, large temperature colored by heat, then the fan speed.
    private sealed class TempCard
    {
        private readonly Label _name;
        private readonly Label _temp = CardLabel("--", TrayTheme.TextMuted, ContentAlignment.MiddleLeft);
        private readonly Label _detail = CardLabel("", TrayTheme.TextMuted, ContentAlignment.MiddleLeft);

        public TempCard(string name)
        {
            _name = CardLabel(name, TrayTheme.Text, ContentAlignment.MiddleLeft);
            Panel.Controls.AddRange([_name, _temp, _detail]);
        }

        public CardPanel Panel { get; } = new();

        public void Update(float celsius, string detail)
        {
            _temp.Text = celsius > 0f ? $"{celsius:0}\u00B0C" : "--";
            _temp.ForeColor = TrayTheme.TempColor(celsius);
            _detail.Text = detail;
        }

        public void Layout(Rectangle bounds)
        {
            Panel.Bounds = bounds;
            var owner = Panel.Parent ?? Panel;
            int S(int logical) => TrayTheme.Scale(owner, logical);

            var width = bounds.Width - S(12) * 2;
            _name.Font = TrayTheme.UiFont(owner, 13, semibold: true);
            _name.SetBounds(S(12), S(8), width, S(20));
            _temp.Font = TrayTheme.UiFont(owner, 26, semibold: true);
            _temp.SetBounds(S(10), S(28), width, S(36));
            _detail.Font = TrayTheme.UiFont(owner, 12);
            _detail.SetBounds(S(12), S(65), width, S(18));
        }
    }

    // Name and value on one line, a thin percentage bar below.
    private sealed class UsageCard
    {
        private readonly Label _name;
        private readonly Label _value = CardLabel("--", TrayTheme.TextMuted, ContentAlignment.MiddleRight);

        public UsageCard(string name)
        {
            _name = CardLabel(name, TrayTheme.Text, ContentAlignment.MiddleLeft);
            Panel.Controls.AddRange([_name, _value, Bar]);
        }

        public CardPanel Panel { get; } = new();
        public ThinProgressBar Bar { get; } = new();
        public IEnumerable<Control> Parts => [Panel, _name, _value, Bar];

        public void Update(string value, float percent)
        {
            _value.Text = value;
            Bar.Percent = percent;
        }

        public void Layout(Rectangle bounds)
        {
            Panel.Bounds = bounds;
            var owner = Panel.Parent ?? Panel;
            int S(int logical) => TrayTheme.Scale(owner, logical);

            var width = bounds.Width - S(12) * 2;
            var nameWidth = S(60);
            _name.Font = TrayTheme.UiFont(owner, 13, semibold: true);
            _name.SetBounds(S(12), S(9), nameWidth, S(20));
            _value.Font = TrayTheme.UiFont(owner, 12);
            _value.SetBounds(S(12) + nameWidth, S(9), width - nameWidth, S(20));
            Bar.SetBounds(S(12), S(37), width, S(5));
        }
    }
}
