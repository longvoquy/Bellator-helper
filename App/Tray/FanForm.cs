using BHelper.App.Power;
using BHelper.App.Utils;

namespace BHelper.App.Tray;

// Separate small window for the manual fan cap. Sizes are logical (96 DPI) and scaled with DeviceDpi.
internal sealed class FanForm : Form
{
    private const int FormWidth = 380;
    private const int Pad = 16;
    private const int Gap = 8;
    private const int HeaderH = 48;

    private readonly Label _title = new() { Text = "Fan control", TextAlign = ContentAlignment.MiddleLeft };
    private readonly CloseButton _closeButton = new();
    private readonly Label _modeLabel = new() { ForeColor = TrayTheme.TextMuted, TextAlign = ContentAlignment.MiddleRight };
    private readonly CardPanel _limitCard = new();
    private readonly ToggleSwitch _limitCheck = new() { Text = "Limit max fan speed" };
    private readonly FanBlock _cpuGpu = new("CPU / GPU fan");
    private readonly FanBlock _sys = new("System fan");
    private readonly Label _note = new() { ForeColor = TrayTheme.TextMuted };
    private readonly Label _status = new() { ForeColor = TrayTheme.TextMuted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ActionButton _applyButton = new() { Text = "Apply" };
    private readonly ActionButton _autoButton = new() { Text = "Turn off limit" };

    private PowerModeKind _mode = PowerModeKind.Balanced;
    private bool _binding;
    private bool _busy; // A command is running.
    private FanApplyRequest _applied = new(false, 0, 0); // What is in effect now.

    public sealed record FanApplyRequest(bool Enabled, int CpuGpuValue, int SysValue);

    public event EventHandler<FanApplyRequest>? ApplyRequested;

    public FanForm()
    {
        SuspendLayout();
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = TrayTheme.Background;
        ForeColor = TrayTheme.Text;
        DoubleBuffered = true;
        Icon = AppIconHelper.CreateTrayIcon();

        _note.Text = "This is a ceiling, not a fixed speed. Lower is quieter but hotter.";

        _limitCard.Controls.Add(_limitCheck);
        Controls.AddRange(
            [_limitCard, _cpuGpu.Panel, _sys.Panel, _note, _status, _applyButton, _autoButton, _title, _modeLabel, _closeButton]);

        LayoutControls();
        ResumeLayout(false);
        WireEvents();
    }

    private int S(int logical) => TrayTheme.Scale(this, logical);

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
        var width = S(FormWidth) - left * 2;
        var gap = S(Gap);
        var closeSize = S(32);
        var bodyFont = TrayTheme.UiFont(this, 13);
        var smallFont = TrayTheme.UiFont(this, 12);

        _title.Font = TrayTheme.UiFont(this, 16, semibold: true);
        _title.SetBounds(left, 0, S(150), S(HeaderH));
        _closeButton.SetBounds(left + width - closeSize + S(6), (S(HeaderH) - closeSize) / 2, closeSize, closeSize);
        _modeLabel.Font = smallFont;
        _modeLabel.SetBounds(_title.Right, 0, _closeButton.Left - _title.Right - S(4), S(HeaderH));

        var top = S(HeaderH);
        var inset = S(4);
        _limitCard.SetBounds(left, top, width, S(46));
        _limitCheck.Font = bodyFont;
        _limitCheck.SetBounds(inset, inset, width - inset * 2, S(46) - inset * 2);
        top += _limitCard.Height + gap;

        foreach (var block in new[] { _cpuGpu, _sys })
        {
            block.Layout(new Rectangle(left, top, width, S(124)), this);
            top += block.Panel.Height + gap;
        }

        _note.Font = smallFont;
        var noteHeight = TextRenderer.MeasureText(
            _note.Text, smallFont, new Size(width - S(6), int.MaxValue), TextFormatFlags.WordBreak).Height;
        _note.SetBounds(left, top + S(4), width, noteHeight + S(4));
        _status.Font = smallFont;
        _status.SetBounds(left, _note.Bottom, width, S(20));
        top = _status.Bottom + S(8);

        var half = (width - gap) / 2;
        _applyButton.Font = bodyFont;
        _applyButton.SetBounds(left, top, half, S(34));
        _autoButton.Font = bodyFont;
        _autoButton.SetBounds(left + width - half, top, half, S(34));

        ClientSize = new Size(S(FormWidth), _applyButton.Bottom + S(Pad));
        ResumeLayout(false);
        Invalidate(true);
    }

    private void WireEvents()
    {
        _closeButton.Click += (_, _) => Hide();
        WindowChrome.EnableDrag(this, this, _title, _modeLabel);

        // Keep the window alive so the next open is instant, like the dashboard.
        FormClosing += (_, e) =>
        {
            if (e.CloseReason != CloseReason.UserClosing) return;
            e.Cancel = true;
            Hide();
        };

        _limitCheck.CheckedChanged += (_, _) =>
        {
            if (!_binding)
                UpdateEnabledState();
        };

        _cpuGpu.Slider.ValueChanged += (_, _) =>
        {
            _cpuGpu.RefreshValueText(_mode, FanKind.CpuGpu);
            UpdateButtons();
        };
        _sys.Slider.ValueChanged += (_, _) =>
        {
            _sys.RefreshValueText(_mode, FanKind.Sys);
            UpdateButtons();
        };

        _applyButton.Click += (_, _) => RequestApply(_limitCheck.Checked);

        _autoButton.Click += (_, _) =>
        {
            _limitCheck.Checked = false;
            RequestApply(false);
        };
    }

    // The buttons stay off until ShowApplyResult, so commands cannot overlap.
    private void RequestApply(bool enabled)
    {
        _busy = true;
        UpdateButtons();
        SetStatus("Applying...", TrayTheme.TextMuted);
        ApplyRequested?.Invoke(this, new FanApplyRequest(enabled, _cpuGpu.Slider.Value, _sys.Slider.Value));
    }

    public void ShowApplyResult(string message, bool ok)
    {
        _busy = false;
        UpdateButtons();
        SetStatus(message, ok ? TrayTheme.Success : TrayTheme.Danger);
    }

    private void SetStatus(string text, Color color)
    {
        _status.ForeColor = color;
        _status.Text = text;
    }

    // Sets ranges for the mode and shows the saved values.
    public void Bind(PowerModeKind mode, bool enabled, int cpuGpuValue, int sysValue)
    {
        _binding = true;
        _mode = mode;
        _modeLabel.Text = $"Mode: {PerformanceProfile.GetDisplayName(mode)}";

        var cpuRange = FanControl.GetRange(mode, FanKind.CpuGpu);
        var sysRange = FanControl.GetRange(mode, FanKind.Sys);
        _cpuGpu.Slider.SetRange(cpuRange.Min, cpuRange.Max, cpuGpuValue);
        _sys.Slider.SetRange(sysRange.Min, sysRange.Max, sysValue);

        _limitCheck.Checked = enabled;
        _applied = new FanApplyRequest(enabled, _cpuGpu.Slider.Value, _sys.Slider.Value);
        UpdateEnabledState();
        SetStatus(string.Empty, TrayTheme.TextMuted);
        _binding = false;

        var accent = TrayTheme.ModeAccent(mode);
        _limitCheck.Accent = accent;
        _cpuGpu.Slider.Accent = accent;
        _sys.Slider.Accent = accent;
        _applyButton.Accent = accent;
    }

    public PowerModeKind BoundMode => _mode;

    internal void UpdateLive(HardwareSnapshot snapshot)
    {
        _cpuGpu.Now.Text = $"Running: {snapshot.CpuFanRpm} RPM";
        _sys.Now.Text = $"Running: {snapshot.SysFanRpm} RPM";
    }

    private void UpdateEnabledState()
    {
        _cpuGpu.Slider.Enabled = _limitCheck.Checked;
        _sys.Slider.Enabled = _limitCheck.Checked;
        _cpuGpu.RefreshValueText(_mode, FanKind.CpuGpu);
        _sys.RefreshValueText(_mode, FanKind.Sys);
        UpdateButtons();
    }

    // A button is on only when pressing it would change something.
    private void UpdateButtons()
    {
        var pending = new FanApplyRequest(_limitCheck.Checked, _cpuGpu.Slider.Value, _sys.Slider.Value);
        var changed = pending.Enabled ? pending != _applied : _applied.Enabled;
        _applyButton.Enabled = !_busy && changed;
        _autoButton.Enabled = !_busy && _applied.Enabled;
    }

    // One fan: title with the chosen cap, a slider, then the allowed range and the live RPM.
    private sealed class FanBlock
    {
        private readonly Label _caption;
        private readonly Label _value = new() { ForeColor = TrayTheme.Text, TextAlign = ContentAlignment.MiddleRight };
        private readonly Label _rangeMin = new() { ForeColor = TrayTheme.TextMuted, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _rangeMax = new() { ForeColor = TrayTheme.TextMuted, TextAlign = ContentAlignment.MiddleRight };

        public FanBlock(string name)
        {
            _caption = new Label { Text = name, ForeColor = TrayTheme.Text, TextAlign = ContentAlignment.MiddleLeft };
            Panel.Controls.AddRange([_caption, _value, Slider, _rangeMin, _rangeMax, Now]);
        }

        public CardPanel Panel { get; } = new();
        public DarkSlider Slider { get; } = new();
        public Label Now { get; } = new() { Text = "Running: -- RPM", ForeColor = TrayTheme.TextMuted, TextAlign = ContentAlignment.MiddleLeft };

        public void Layout(Rectangle bounds, FanForm owner)
        {
            Panel.Bounds = bounds;

            var x = owner.S(12);
            var width = bounds.Width - x * 2;
            var half = width / 2;
            var row = owner.S(20);

            _caption.Font = TrayTheme.UiFont(owner, 13, semibold: true);
            _caption.SetBounds(x, owner.S(10), half, row);
            _value.Font = TrayTheme.UiFont(owner, 13);
            _value.SetBounds(x + half, owner.S(10), width - half, row);

            Slider.SetBounds(x, owner.S(34), width, owner.S(28));

            // The allowed range sits under the two ends of the slider, so the slider is its own scale.
            _rangeMin.SetBounds(x, owner.S(62), half, row);
            _rangeMax.SetBounds(x + half, owner.S(62), width - half, row);
            Now.SetBounds(x, owner.S(92), width, row);
            foreach (var label in new[] { _rangeMin, _rangeMax, Now })
                label.Font = TrayTheme.UiFont(owner, 12);
        }

        public void RefreshValueText(PowerModeKind mode, FanKind fan)
        {
            // With the limit off the slider only remembers the last choice, so no cap is shown.
            _value.Text = Slider.Enabled ? $"Max {FanControl.ToRpm(Slider.Value)} RPM" : "Auto";

            var range = FanControl.GetRange(mode, fan);
            _rangeMin.Text = $"{FanControl.ToRpm(range.Min)}";
            _rangeMax.Text = $"{FanControl.ToRpm(range.Max)}";
        }
    }
}
