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
    private readonly Button _endButton;
    private readonly List<Button> _durationButtons = [];
    private readonly bool _startHidden;
    private bool _allowClose;
    private bool _syncingUi;

    public MainForm(bool startHidden)
    {
        _startHidden = startHidden;
        _settings = AppSettings.Load();
        _settings.StartWithWindows = StartupRegistration.IsEnabled();

        _idleIcon = AppIcons.Create(sessionActive: false);
        _activeIcon = AppIcons.Create(sessionActive: true);

        Text = "Amphetamine";
        Icon = _idleIcon;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(420, 620);
        ClientSize = new Size(420, 620);
        Font = new Font("Segoe UI", 9.75f);
        BackColor = Color.FromArgb(243, 243, 243);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        var title = new Label
        {
            Text = "Amphetamine",
            Font = new Font("Segoe UI Semibold", 20f),
            AutoSize = true,
            Left = 28,
            Top = 22
        };
        var subtitle = new Label
        {
            Text = "Keep this PC awake",
            ForeColor = Color.FromArgb(92, 92, 92),
            AutoSize = true,
            Left = 30,
            Top = 60
        };

        var statusCard = MakeCard(28, 98, 364, 108);
        var statusCaption = new Label
        {
            Text = "SESSION",
            Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
            ForeColor = Color.FromArgb(110, 110, 110),
            AutoSize = true,
            Left = 16,
            Top = 12
        };
        _statusValue = new Label
        {
            Text = "Idle",
            Font = new Font("Segoe UI Semibold", 16f),
            AutoSize = true,
            Left = 16,
            Top = 32
        };
        _remainingValue = new Label
        {
            Text = "No session running",
            ForeColor = Color.FromArgb(92, 92, 92),
            AutoSize = true,
            Left = 16,
            Top = 68
        };
        statusCard.Controls.AddRange([statusCaption, _statusValue, _remainingValue]);

        var durationCaption = MakeSectionLabel("Start a session", 28, 222);
        int buttonTop = 248;
        int index = 0;
        foreach ((string label, TimeSpan? duration) in DurationPresets.All)
        {
            int col = index % 2;
            int row = index / 2;
            var button = MakeDurationButton(label, 28 + col * 186, buttonTop + row * 44, duration);
            _durationButtons.Add(button);
            Controls.Add(button);
            index++;
        }

        var custom = MakeDurationButton("Custom…", 28, buttonTop + 3 * 44, duration: null, custom: true);
        custom.Width = 364;
        _durationButtons.Add(custom);
        Controls.Add(custom);

        var displayCaption = MakeSectionLabel("Display", 28, 430);
        _keepDisplayOn = new RadioButton
        {
            Text = "Keep the display on",
            Left = 32,
            Top = 456,
            AutoSize = true,
            Checked = _settings.KeepDisplayOn
        };
        _allowDisplayOff = new RadioButton
        {
            Text = "Allow the display to turn off",
            Left = 32,
            Top = 482,
            AutoSize = true,
            Checked = !_settings.KeepDisplayOn
        };
        _displayHint = new Label
        {
            Text = "The PC stays awake either way.",
            ForeColor = Color.FromArgb(92, 92, 92),
            AutoSize = true,
            Left = 32,
            Top = 508
        };
        _keepDisplayOn.CheckedChanged += OnDisplayChoiceChanged;
        _allowDisplayOff.CheckedChanged += OnDisplayChoiceChanged;

        _endButton = new Button
        {
            Text = "End session",
            Left = 28,
            Top = 540,
            Width = 364,
            Height = 36,
            Enabled = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(196, 92, 38),
            ForeColor = Color.White
        };
        _endButton.FlatAppearance.BorderSize = 0;
        _endButton.Click += (_, _) => _session.Stop();

        _startWithWindows = new CheckBox
        {
            Text = "Start with Windows",
            Left = 32,
            Top = 586,
            AutoSize = true,
            Checked = _settings.StartWithWindows
        };
        _startWithWindows.CheckedChanged += OnStartWithWindowsChanged;

        Controls.AddRange([
            title, subtitle, statusCard, durationCaption, displayCaption,
            _keepDisplayOn, _allowDisplayOff, _displayHint, _endButton, _startWithWindows
        ]);

        _tray = new NotifyIcon
        {
            Icon = _idleIcon,
            Text = "Amphetamine — idle",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu()
        };
        _tray.DoubleClick += (_, _) => ShowFromTray();

        _session.Changed += (_, _) => RefreshUi();
        _session.Ended += (_, e) =>
        {
            if (e.TimedOut)
            {
                _tray.ShowBalloonTip(2500, "Amphetamine", "The keep-awake session ended. Normal sleep is restored.", ToolTipIcon.Info);
            }
        };

        FormClosing += OnFormClosing;
        Shown += (_, _) =>
        {
            if (_startHidden)
            {
                Hide();
            }
        };

        RefreshUi();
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
        var menu = new ContextMenuStrip();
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

    private Button MakeDurationButton(string label, int left, int top, TimeSpan? duration, bool custom = false)
    {
        var button = new Button
        {
            Text = label,
            Left = left,
            Top = top,
            Width = 178,
            Height = 36,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            Tag = custom ? "custom" : duration
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(210, 210, 210);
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
            BackColor = Color.White
        };
    }

    private static Label MakeSectionLabel(string text, int left, int top)
    {
        return new Label
        {
            Text = text,
            Font = new Font("Segoe UI Semibold", 10.5f),
            AutoSize = true,
            Left = left,
            Top = top
        };
    }

    private void StartSession(TimeSpan? duration)
    {
        try
        {
            _session.Start(duration, _settings.KeepDisplayOn);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Amphetamine", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StartCustomSession()
    {
        using var dialog = new CustomDurationForm();
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            StartSession(dialog.Duration);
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
            MessageBox.Show(this, ex.Message, "Amphetamine", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            _statusValue.ForeColor = Color.FromArgb(196, 92, 38);
            _remainingValue.Text = _session.IsIndefinite
                ? "Until you end the session"
                : $"{DurationPresets.FormatRemaining(_session.Remaining ?? TimeSpan.Zero)} remaining";
            _endButton.Enabled = true;
            _endButton.BackColor = Color.FromArgb(196, 92, 38);
            _endButton.ForeColor = Color.White;
            Icon = _activeIcon;
            _tray.Icon = _activeIcon;
            _tray.Text = _session.IsIndefinite
                ? "Amphetamine — awake"
                : $"Amphetamine — {DurationPresets.FormatRemaining(_session.Remaining ?? TimeSpan.Zero)} left";
        }
        else
        {
            _statusValue.Text = "Idle";
            _statusValue.ForeColor = Color.FromArgb(26, 26, 26);
            _remainingValue.Text = "No session running";
            _endButton.Enabled = false;
            _endButton.BackColor = Color.FromArgb(220, 220, 220);
            _endButton.ForeColor = Color.FromArgb(120, 120, 120);
            Icon = _idleIcon;
            _tray.Icon = _idleIcon;
            _tray.Text = "Amphetamine — idle";
        }

        _displayHint.Text = _settings.KeepDisplayOn
            ? "The display stays on while a session is active."
            : "The display may turn off. The PC still stays awake.";
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApp()
    {
        _allowClose = true;
        _session.Stop();
        Close();
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_allowClose && e.CloseReason == CloseReason.UserClosing && _settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _session.Stop();
        _tray.Visible = false;
    }
}
