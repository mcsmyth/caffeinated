namespace Amphetamine;

internal sealed class MainForm : Form
{
    private readonly KeepAwakeSession _session = new();
    private readonly AppSettings _settings;
    private readonly NotifyIcon _tray;
    private readonly Icon _idleIcon;
    private readonly Icon _activeIcon;
    private readonly Label _statusValue;
    private readonly Label _remainingValue;
    private readonly Label _displayHint;
    private readonly RadioButton _keepDisplayOn;
    private readonly RadioButton _allowDisplayOff;
    private readonly CheckBox _startWithWindows;
    private readonly DarkButton _endButton;
    private readonly List<DarkButton> _durationButtons = [];
    private bool _allowClose;
    private bool _allowVisible;
    private bool _syncingUi;
    private bool _dialogOpen;
    private DateTime _hiddenAtUtc;
    private TimeSpan? _activeDuration;
    private bool _activeCustom;

    public MainForm()
    {
        _settings = AppSettings.Load();
        _settings.StartWithWindows = StartupRegistration.IsEnabled();

        _idleIcon = AppIcons.CreateMultiSize(sessionActive: false);
        _activeIcon = AppIcons.CreateMultiSize(sessionActive: true);

        Text = "Amphetamine";
        Icon = _idleIcon;
        StartPosition = FormStartPosition.Manual;
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9f);
        BackColor = Theme.Window;
        ForeColor = Theme.Text;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        ShowInTaskbar = false;
        MaximizeBox = false;
        MinimizeBox = false;
        TopMost = true;
        Theme.ApplyDarkTitleBar(this);

        const int pad = 10;
        const int contentWidth = 292;
        const int buttonWidth = 144;
        const int buttonHeight = 28;
        const int buttonGap = 4;

        var statusCard = MakeCard(pad, pad, contentWidth, 54);
        _statusValue = new Label
        {
            Text = "Idle",
            Font = new Font("Segoe UI Semibold", 10f),
            ForeColor = Theme.Text,
            BackColor = Theme.Panel,
            AutoSize = true,
            Left = 10,
            Top = 6
        };
        _remainingValue = new Label
        {
            Text = "No session running",
            ForeColor = Theme.Muted,
            BackColor = Theme.Panel,
            AutoSize = true,
            Left = 10,
            Top = 28
        };
        statusCard.Controls.AddRange([_statusValue, _remainingValue]);

        int buttonTop = 72;
        int index = 0;
        foreach ((string label, TimeSpan? duration) in DurationPresets.All)
        {
            int col = index % 2;
            int row = index / 2;
            var button = MakeDurationButton(
                label,
                pad + col * (buttonWidth + buttonGap),
                buttonTop + row * (buttonHeight + buttonGap),
                buttonWidth,
                buttonHeight,
                duration);
            _durationButtons.Add(button);
            Controls.Add(button);
            index++;
        }

        var custom = MakeDurationButton(
            "Custom…",
            pad,
            buttonTop + 3 * (buttonHeight + buttonGap),
            contentWidth,
            buttonHeight,
            duration: null,
            custom: true);
        _durationButtons.Add(custom);
        Controls.Add(custom);

        _keepDisplayOn = new RadioButton
        {
            Text = "Keep the display on",
            Left = pad,
            Top = 196,
            AutoSize = true,
            ForeColor = Theme.Text,
            BackColor = Theme.Window,
            Checked = _settings.KeepDisplayOn
        };
        _allowDisplayOff = new RadioButton
        {
            Text = "Allow the display to turn off",
            Left = pad,
            Top = 218,
            AutoSize = true,
            ForeColor = Theme.Text,
            BackColor = Theme.Window,
            Checked = !_settings.KeepDisplayOn
        };
        _displayHint = new Label
        {
            Text = "The PC stays awake either way.",
            ForeColor = Theme.Muted,
            BackColor = Theme.Window,
            AutoSize = true,
            Left = pad,
            Top = 242
        };
        _keepDisplayOn.CheckedChanged += OnDisplayChoiceChanged;
        _allowDisplayOff.CheckedChanged += OnDisplayChoiceChanged;

        _endButton = new DarkButton
        {
            Text = "End session",
            Left = pad,
            Top = 266,
            Width = contentWidth,
            Height = 30,
            Enabled = false
        };
        _endButton.Click += (_, _) => _session.Stop();

        _startWithWindows = new CheckBox
        {
            Text = "Start with Windows",
            Left = pad,
            Top = 304,
            AutoSize = true,
            ForeColor = Theme.Text,
            BackColor = Theme.Window,
            Checked = _settings.StartWithWindows
        };
        _startWithWindows.CheckedChanged += OnStartWithWindowsChanged;

        Controls.AddRange([
            statusCard, _keepDisplayOn, _allowDisplayOff, _displayHint, _endButton, _startWithWindows
        ]);
        FitToContents();

        _tray = new NotifyIcon
        {
            Icon = _idleIcon,
            Text = "Amphetamine — idle",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu()
        };
        _tray.MouseClick += OnTrayClick;

        _session.Changed += (_, _) => RefreshUi();
        _session.Ended += (_, e) =>
        {
            if (e.TimedOut)
            {
                _tray.ShowBalloonTip(2500, "Amphetamine", "The keep-awake session ended. Normal sleep is restored.", ToolTipIcon.Info);
            }
        };

        FormClosing += OnFormClosing;
        Deactivate += OnDeactivate;
        LocationChanged += (_, _) =>
        {
            if (Visible)
            {
                AnchorToTrayCorner();
            }
        };
        DpiChanged += (_, _) =>
        {
            FitToContents();
            if (Visible)
            {
                AnchorToTrayCorner();
            }
        };

        RefreshUi();
        FitToContents();
        AnchorToTrayCorner();
    }

    protected override void SetVisibleCore(bool value)
    {
        if (!_allowVisible)
        {
            if (!IsHandleCreated)
            {
                CreateHandle();
            }

            value = false;
        }

        base.SetVisibleCore(value);
    }

    protected override void WndProc(ref Message m)
    {
        const int wmNcLButtonDown = 0xA1;
        const int wmSysCommand = 0x0112;
        const int htCaption = 2;
        const int scMove = 0xF010;

        if (m.Msg == wmSysCommand && (m.WParam.ToInt32() & 0xFFF0) == scMove)
        {
            return;
        }

        if (m.Msg == wmNcLButtonDown && m.WParam.ToInt32() == htCaption)
        {
            return;
        }

        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _session.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _idleIcon.Dispose();
            _activeIcon.Dispose();
        }

        base.Dispose(disposing);
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            BackColor = Theme.Panel,
            ForeColor = Theme.Text,
            ShowImageMargin = true
        };
        menu.Items.Add("Open Amphetamine", null, (_, _) => ShowFromTray());
        menu.Items.Add(new ToolStripSeparator());

        foreach ((string label, TimeSpan? duration) in DurationPresets.All)
        {
            TimeSpan? captured = duration;
            menu.Items.Add(label, null, (_, _) => StartSession(captured));
        }

        menu.Items.Add("Custom…", null, (_, _) => StartCustomSession());
        menu.Items.Add(new ToolStripSeparator());

        var keepDisplay = new ToolStripMenuItem("Keep the display on")
        {
            Checked = _settings.KeepDisplayOn,
            CheckOnClick = true
        };
        keepDisplay.CheckedChanged += (_, _) =>
        {
            if (_syncingUi)
            {
                return;
            }

            SetKeepDisplayOn(keepDisplay.Checked);
        };
        menu.Items.Add(keepDisplay);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("End session", null, (_, _) => _session.Stop());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());
        menu.Opening += (_, _) =>
        {
            _syncingUi = true;
            keepDisplay.Checked = _settings.KeepDisplayOn;
            _syncingUi = false;
        };
        return menu;
    }

    private DarkButton MakeDurationButton(
        string label,
        int left,
        int top,
        int width,
        int height,
        TimeSpan? duration,
        bool custom = false)
    {
        var button = new DarkButton
        {
            Text = label,
            Left = left,
            Top = top,
            Width = width,
            Height = height,
            Tag = custom ? "custom" : duration
        };
        button.Click += (_, _) =>
        {
            if (custom)
            {
                StartCustomSession();
            }
            else
            {
                StartSession(duration);
            }
        };
        return button;
    }

    private static Panel MakeCard(int left, int top, int width, int height)
    {
        return new Panel
        {
            Left = left,
            Top = top,
            Width = width,
            Height = height,
            BackColor = Theme.Panel
        };
    }

    private void StartSession(TimeSpan? duration, bool custom = false)
    {
        try
        {
            _activeDuration = duration;
            _activeCustom = custom;
            _session.Start(duration, _settings.KeepDisplayOn);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void StartCustomSession()
    {
        _dialogOpen = true;
        try
        {
            using var dialog = new CustomDurationForm();
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                StartSession(dialog.Duration, custom: true);
            }
        }
        finally
        {
            _dialogOpen = false;
            if (Visible)
            {
                Activate();
            }
        }
    }

    private void OnDisplayChoiceChanged(object? sender, EventArgs e)
    {
        if (_syncingUi || sender is not RadioButton radio || !radio.Checked)
        {
            return;
        }

        SetKeepDisplayOn(_keepDisplayOn.Checked);
    }

    private void SetKeepDisplayOn(bool keepDisplayOn)
    {
        _settings.KeepDisplayOn = keepDisplayOn;
        _settings.Save();
        _session.SetKeepDisplayOn(keepDisplayOn);
        RefreshUi();
    }

    private void OnStartWithWindowsChanged(object? sender, EventArgs e)
    {
        try
        {
            StartupRegistration.SetEnabled(_startWithWindows.Checked);
            _settings.StartWithWindows = _startWithWindows.Checked;
            _settings.Save();
        }
        catch (Exception ex)
        {
            _syncingUi = true;
            _startWithWindows.Checked = StartupRegistration.IsEnabled();
            _syncingUi = false;
            ShowError(ex.Message);
        }
    }

    private void ShowError(string message)
    {
        _dialogOpen = true;
        try
        {
            MessageBox.Show(this, message, "Amphetamine", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private void RefreshUi()
    {
        _syncingUi = true;
        _keepDisplayOn.Checked = _settings.KeepDisplayOn;
        _allowDisplayOff.Checked = !_settings.KeepDisplayOn;
        _syncingUi = false;

        if (_session.IsActive)
        {
            _statusValue.Text = "Keeping this PC awake";
            _statusValue.ForeColor = Theme.Green;
            _remainingValue.Text = _session.IsIndefinite
                ? "Until you end the session"
                : $"{DurationPresets.FormatRemaining(_session.Remaining ?? TimeSpan.Zero)} remaining";
            _endButton.Enabled = true;
            Icon = _activeIcon;
            _tray.Icon = _activeIcon;
            _tray.Text = _session.IsIndefinite
                ? "Amphetamine — awake"
                : $"Amphetamine — {DurationPresets.FormatRemaining(_session.Remaining ?? TimeSpan.Zero)} left";
        }
        else
        {
            _activeDuration = null;
            _activeCustom = false;
            _statusValue.Text = "Idle";
            _statusValue.ForeColor = Theme.Text;
            _remainingValue.Text = "No session running";
            _endButton.Enabled = false;
            Icon = _idleIcon;
            _tray.Icon = _idleIcon;
            _tray.Text = "Amphetamine — idle";
        }

        HighlightActiveDuration();

        _displayHint.Text = _settings.KeepDisplayOn
            ? "Display stays on during a session."
            : "Display may turn off. The PC stays awake.";
    }

    private void HighlightActiveDuration()
    {
        foreach (DarkButton button in _durationButtons)
        {
            bool selected = false;
            if (_session.IsActive)
            {
                if (_activeCustom)
                {
                    selected = Equals(button.Tag, "custom");
                }
                else if (_activeDuration is null)
                {
                    selected = button.Tag is null;
                }
                else
                {
                    selected = button.Tag is TimeSpan duration && duration == _activeDuration;
                }
            }

            button.Selected = selected;
        }
    }

    private void OnTrayClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (Visible)
        {
            HideToTray();
            return;
        }

        if ((DateTime.UtcNow - _hiddenAtUtc).TotalMilliseconds < 350)
        {
            return;
        }

        ShowFromTray();
    }

    private void ShowFromTray()
    {
        _allowVisible = true;
        FitToContents();
        AnchorToTrayCorner();
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        FitToContents();
        AnchorToTrayCorner();
    }

    private void HideToTray()
    {
        if (!Visible)
        {
            return;
        }

        Hide();
        _hiddenAtUtc = DateTime.UtcNow;
    }

    private void FitToContents()
    {
        int right = 0;
        int bottom = 0;
        foreach (Control control in Controls)
        {
            right = Math.Max(right, control.Right);
            bottom = Math.Max(bottom, control.Bottom);
        }

        int pad = LogicalToDeviceUnits(10);
        ClientSize = new Size(right + pad, bottom + pad);
    }

    private void AnchorToTrayCorner()
    {
        Screen screen = Screen.FromPoint(Cursor.Position);
        Rectangle work = screen.WorkingArea;
        int margin = LogicalToDeviceUnits(8);
        int left = work.Right - Width - margin;
        int top = work.Bottom - Height - margin;
        if (Left != left || Top != top)
        {
            Location = new Point(left, top);
        }
    }

    private void OnDeactivate(object? sender, EventArgs e)
    {
        if (_allowClose || _dialogOpen || !Visible)
        {
            return;
        }

        HideToTray();
    }

    private void ExitApp()
    {
        _allowClose = true;
        _session.Stop();
        Close();
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        _session.Stop();
        _tray.Visible = false;
    }
}
