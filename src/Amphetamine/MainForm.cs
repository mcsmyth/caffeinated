namespace Amphetamine;

internal sealed class MainForm : Form
{
    private readonly KeepAwakeSession _session = new();
    private readonly AppSettings _settings;
    private readonly NotifyIcon _tray;
    private readonly Dictionary<(DrinkStyle Style, bool Active), Icon> _icons = [];
    private readonly DarkCaption _caption;
    private readonly TableLayoutPanel _root;
    private readonly Panel _statusCard;
    private readonly TableLayoutPanel _durationGrid;
    private readonly TableLayoutPanel _drinkGrid;
    private readonly PictureBox _statusIcon;
    private readonly Label _statusValue;
    private readonly Label _remainingValue;
    private readonly Label _displayHint;
    private readonly RadioButton _keepDisplayOn;
    private readonly RadioButton _allowDisplayOff;
    private readonly CheckBox _startWithWindows;
    private readonly DarkButton _endButton;
    private readonly DarkButton _customButton;
    private readonly List<DarkButton> _durationButtons = [];
    private readonly List<DarkButton> _drinkButtons = [];
    private readonly bool _enableTray;
    private bool _allowClose;
    private bool _allowVisible;
    private bool _syncingUi;
    private bool _dialogOpen;
    private bool _applyingLayout;
    private DateTime _hiddenAtUtc;
    private TimeSpan? _activeDuration;
    private bool _activeCustom;
    private string? _activeStatusMessage;
    private DrinkStyle _activeIconStyle = DrinkStyle.Coffee;
    private Bitmap? _statusIconBitmap;
    private DrinkStyle _statusIconStyle = DrinkStyle.Coffee;
    private bool _statusIconActive;
    private int _statusIconSize;
    private Font? _bodyFont;
    private Font? _statusFont;
    private int _fontDpi;
    private bool _fontsSimulated;
    private int _layoutDpi = 96;

    public MainForm() : this(enableTray: true)
    {
    }

    internal MainForm(bool enableTray)
    {
        _enableTray = enableTray;
        _settings = AppSettings.Load();
        _settings.StartWithWindows = StartupRegistration.IsEnabled();

        foreach (DrinkStyle style in new[] { DrinkStyle.Coffee, DrinkStyle.EnergyDrink, DrinkStyle.Tea })
        {
            _icons[(style, false)] = AppIcons.CreateMultiSize(sessionActive: false, style);
            _icons[(style, true)] = AppIcons.CreateMultiSize(sessionActive: true, style);
        }

        Text = "Caffeinated";
        Icon = GetIcon(_settings.DrinkStyle, active: false);
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Window;
        ForeColor = Theme.Text;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        MaximizeBox = false;
        MinimizeBox = false;
        TopMost = true;
        KeyPreview = true;
        Theme.ApplyDarkTitleBar(this);
        Paint += (_, e) => DrawWindowBorder(e.Graphics);
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                HideToTray();
            }
        };

        _caption = new DarkCaption("Caffeinated");
        _caption.CloseClicked += (_, _) => Close();

        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 9,
            BackColor = Theme.Window,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (int i = 0; i < _root.RowCount; i++)
        {
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));
        }

        _statusCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Panel,
            Margin = Padding.Empty
        };
        _statusIcon = new PictureBox
        {
            BackColor = Theme.Panel,
            SizeMode = PictureBoxSizeMode.StretchImage,
            Margin = Padding.Empty
        };
        _statusValue = new Label
        {
            Text = "Idle",
            ForeColor = Theme.Text,
            BackColor = Theme.Panel,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _remainingValue = new Label
        {
            Text = "No session running",
            ForeColor = Theme.Muted,
            BackColor = Theme.Panel,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter
        };
        _statusCard.Controls.AddRange([_statusIcon, _statusValue, _remainingValue]);

        _durationGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Theme.Window,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _durationGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _durationGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        for (int i = 0; i < 3; i++)
        {
            _durationGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));
        }

        int index = 0;
        foreach ((string label, TimeSpan? duration) in DurationPresets.All)
        {
            var button = MakeDurationButton(label, duration, custom: false);
            _durationButtons.Add(button);
            _durationGrid.Controls.Add(button, index % 2, index / 2);
            index++;
        }

        _customButton = MakeDurationButton("Custom…", duration: null, custom: true);
        _durationButtons.Add(_customButton);

        _keepDisplayOn = MakeRadio("Keep the display on", _settings.KeepDisplayOn);
        _allowDisplayOff = MakeRadio("Allow the display to turn off", !_settings.KeepDisplayOn);
        _keepDisplayOn.CheckedChanged += OnDisplayChoiceChanged;
        _allowDisplayOff.CheckedChanged += OnDisplayChoiceChanged;

        _displayHint = new Label
        {
            Text = "The PC stays awake either way.",
            ForeColor = Theme.Muted,
            BackColor = Theme.Window,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };

        _drinkGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = StatusMessages.Styles.Length,
            RowCount = 1,
            BackColor = Theme.Window,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        float drinkColumnWidth = 100f / StatusMessages.Styles.Length;
        for (int i = 0; i < StatusMessages.Styles.Length; i++)
        {
            _drinkGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, drinkColumnWidth));
        }

        _drinkGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));
        for (int i = 0; i < StatusMessages.Styles.Length; i++)
        {
            (DrinkStyle style, string shortLabel, _) = StatusMessages.Styles[i];
            var button = new DarkButton
            {
                Text = shortLabel,
                Dock = DockStyle.Fill,
                Tag = style
            };
            button.Click += (_, _) => SetDrinkStyle(style);
            _drinkButtons.Add(button);
            _drinkGrid.Controls.Add(button, i, 0);
        }

        _endButton = new DarkButton
        {
            Text = "End session",
            Dock = DockStyle.Fill,
            Enabled = false,
            Margin = Padding.Empty
        };
        _endButton.Click += (_, _) => _session.Stop();

        _startWithWindows = new CheckBox
        {
            Text = "Run on Startup",
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = Theme.Text,
            BackColor = Theme.Window,
            Checked = _settings.StartWithWindows,
            Margin = Padding.Empty
        };
        _startWithWindows.CheckedChanged += OnStartWithWindowsChanged;

        _root.Controls.Add(_statusCard, 0, 0);
        _root.Controls.Add(_durationGrid, 0, 1);
        _root.Controls.Add(_customButton, 0, 2);
        _root.Controls.Add(_keepDisplayOn, 0, 3);
        _root.Controls.Add(_allowDisplayOff, 0, 4);
        _root.Controls.Add(_displayHint, 0, 5);
        _root.Controls.Add(_drinkGrid, 0, 6);
        _root.Controls.Add(_endButton, 0, 7);
        _root.Controls.Add(_startWithWindows, 0, 8);
        Controls.Add(_root);
        Controls.Add(_caption);

        _tray = new NotifyIcon
        {
            Icon = GetIcon(_settings.DrinkStyle, active: false),
            Text = "Caffeinated — idle",
            Visible = _enableTray,
            ContextMenuStrip = BuildTrayMenu()
        };
        _tray.MouseClick += OnTrayClick;

        _session.Changed += (_, _) => RefreshUi();
        _session.Ended += (_, e) =>
        {
            if (e.TimedOut && _enableTray)
            {
                _tray.ShowBalloonTip(2500, "Caffeinated", "The keep-awake session ended. Normal sleep is restored.", ToolTipIcon.Info);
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
        DpiChanged += (_, e) =>
        {
            ApplyLayout(e.DeviceDpiNew, simulateFonts: false);
            if (Visible)
            {
                AnchorToTrayCorner();
            }
        };

        if (!IsHandleCreated)
        {
            CreateHandle();
        }

        RefreshUi();
        ApplyLayout(DeviceDpi, simulateFonts: false);
        AnchorToTrayCorner();
    }

    internal Panel StatusCard => _statusCard;
    internal PictureBox StatusIcon => _statusIcon;
    internal TableLayoutPanel DurationGrid => _durationGrid;
    internal TableLayoutPanel DrinkGrid => _drinkGrid;
    internal DarkButton CustomButton => _customButton;
    internal DarkButton EndButton => _endButton;
    internal Label StatusValue => _statusValue;
    internal Label RemainingValue => _remainingValue;
    internal Label DisplayHint => _displayHint;
    internal RadioButton KeepDisplayOn => _keepDisplayOn;
    internal RadioButton AllowDisplayOff => _allowDisplayOff;
    internal CheckBox StartWithWindowsBox => _startWithWindows;
    internal IReadOnlyList<DarkButton> DurationButtons => _durationButtons;
    internal IReadOnlyList<DarkButton> DrinkButtons => _drinkButtons;

    internal void ApplyLayoutForDpi(int dpi)
    {
        ApplyLayout(dpi, simulateFonts: dpi != DeviceDpi);
    }

    internal void ShowForLayoutTest()
    {
        _allowVisible = true;
        Show();
        WindowState = FormWindowState.Normal;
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

    private void DrawWindowBorder(Graphics graphics)
    {
        using var pen = new Pen(Color.FromArgb(48, 48, 48));
        graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _session.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            foreach (Icon icon in _icons.Values)
            {
                icon.Dispose();
            }

            _icons.Clear();
            _statusIcon.Image = null;
            _statusIconBitmap?.Dispose();
            _statusIconBitmap = null;
            _bodyFont?.Dispose();
            _bodyFont = null;
            _statusFont?.Dispose();
            _statusFont = null;
        }

        base.Dispose(disposing);
    }

    private void ApplyLayout(int dpi, bool simulateFonts)
    {
        if (_applyingLayout)
        {
            return;
        }

        _applyingLayout = true;
        try
        {
            _layoutDpi = Math.Max(96, dpi);
            ApplyFonts(simulateFonts);

            int pad = ScalePx(10);
            int gap = ScalePx(6);
            int innerPad = ScalePx(10);
            int innerGap = ScalePx(4);
            int buttonGap = ScalePx(4);

            int statusHeight = MeasureStatusMessages(_statusValue).Height;
            int iconSize = GetStatusIconSize(statusHeight);
            int statusRowHeight = Math.Max(statusHeight, iconSize);
            int remainingHeight = MeasureLabel(_remainingValue, LongestRemainingText()).Height;
            int cardHeight = innerPad + statusRowHeight + innerGap + remainingHeight + innerPad;

            int buttonHeight = Math.Max(ScalePx(30), MeasureText("Indefinitely", Font).Height + ScalePx(12));
            int drinkHeight = Math.Max(ScalePx(26), MeasureText("Coffee", Font).Height + ScalePx(10));
            int radioHeight = Math.Max(
                ScalePx(22),
                Math.Max(MeasureRadio(_keepDisplayOn).Height, MeasureRadio(_allowDisplayOff).Height));
            int hintHeight = Math.Max(
                ScalePx(18),
                Math.Max(
                    MeasureLabel(_displayHint, "Display stays on during a session.").Height,
                    MeasureLabel(_displayHint, "Display may turn off. The PC stays awake.").Height));
            int checkHeight = Math.Max(ScalePx(22), MeasureCheck(_startWithWindows).Height);

            int contentWidth = MeasureContentWidth(buttonGap, iconSize);
            int gridHeight = (buttonHeight * 3) + (buttonGap * 2);

            _durationGrid.Margin = new Padding(0, 0, 0, gap);
            _customButton.Margin = new Padding(0, 0, 0, gap);
            _keepDisplayOn.Margin = new Padding(0, 0, 0, ScalePx(2));
            _allowDisplayOff.Margin = new Padding(0, 0, 0, gap);
            _displayHint.Margin = new Padding(0, 0, 0, gap);
            _drinkGrid.Margin = new Padding(0, 0, 0, gap);
            _endButton.Margin = new Padding(0, 0, 0, gap);
            _startWithWindows.Margin = Padding.Empty;
            _statusCard.Margin = new Padding(0, 0, 0, gap);

            SetRow(0, cardHeight + gap);
            SetRow(1, gridHeight + gap);
            SetRow(2, buttonHeight + gap);
            SetRow(3, radioHeight + ScalePx(2));
            SetRow(4, radioHeight + gap);
            SetRow(5, hintHeight + gap);
            SetRow(6, drinkHeight + gap);
            SetRow(7, buttonHeight + gap);
            SetRow(8, checkHeight);

            ApplyDurationButtonMargins(buttonGap, buttonHeight);
            ApplyDrinkButtonMargins(buttonGap, drinkHeight);

            int clientWidth = contentWidth + (pad * 2);
            int clientHeight = pad
                + cardHeight + gap
                + gridHeight + gap
                + buttonHeight + gap
                + radioHeight + ScalePx(2)
                + radioHeight + gap
                + hintHeight + gap
                + drinkHeight + gap
                + buttonHeight + gap
                + checkHeight
                + pad;

            _caption.ApplyDpi(_layoutDpi);
            _root.Padding = new Padding(pad);
            ClientSize = new Size(clientWidth, clientHeight + _caption.Height);
            MinimumSize = Size;
            MaximumSize = Size;

            PerformLayout();
            _root.PerformLayout();
            _durationGrid.PerformLayout();
            _drinkGrid.PerformLayout();
            LayoutStatusCard(contentWidth);
        }
        finally
        {
            _applyingLayout = false;
        }
    }

    private void ApplyFonts(bool simulateFonts)
    {
        if (_bodyFont is not null && _statusFont is not null && _fontDpi == _layoutDpi && _fontsSimulated == simulateFonts)
        {
            return;
        }

        Font nextBody;
        Font nextStatus;
        if (!simulateFonts)
        {
            nextBody = new Font("Segoe UI", 9f);
            nextStatus = new Font("Segoe UI Semibold", 10f);
        }
        else
        {
            float scale = _layoutDpi / 96f;
            nextBody = PixelFont("Segoe UI", 12f * scale, FontStyle.Regular);
            nextStatus = PixelFont("Segoe UI Semibold", 13.333f * scale, FontStyle.Regular);
        }

        Font = nextBody;
        _statusValue.Font = nextStatus;
        _remainingValue.Font = nextBody;
        _displayHint.Font = nextBody;
        _keepDisplayOn.Font = nextBody;
        _allowDisplayOff.Font = nextBody;
        _startWithWindows.Font = nextBody;
        _endButton.Font = nextBody;
        _customButton.Font = nextBody;
        foreach (DarkButton button in _durationButtons)
        {
            button.Font = nextBody;
        }

        foreach (DarkButton button in _drinkButtons)
        {
            button.Font = nextBody;
        }

        _bodyFont?.Dispose();
        _statusFont?.Dispose();
        _bodyFont = nextBody;
        _statusFont = nextStatus;
        _fontDpi = _layoutDpi;
        _fontsSimulated = simulateFonts;
    }

    private int MeasureContentWidth(int buttonGap, int iconSize)
    {
        int buttonText = 0;
        foreach (DarkButton button in _durationButtons)
        {
            buttonText = Math.Max(buttonText, MeasureText(button.Text, button.Font).Width);
        }

        int column = buttonText + ScalePx(24);
        int grid = (column * 2) + buttonGap;

        int drinkText = 0;
        foreach (DarkButton button in _drinkButtons)
        {
            drinkText = Math.Max(drinkText, MeasureText(button.Text, button.Font).Width);
        }

        int drinkColumn = drinkText + ScalePx(18);
        int drinkGrid = (drinkColumn * _drinkButtons.Count) + (buttonGap * (_drinkButtons.Count - 1));

        int radio = Math.Max(MeasureRadio(_keepDisplayOn).Width, MeasureRadio(_allowDisplayOff).Width);
        int check = MeasureCheck(_startWithWindows).Width;
        int hint = Math.Max(
            MeasureLabel(_displayHint, "Display stays on during a session.").Width,
            MeasureLabel(_displayHint, "Display may turn off. The PC stays awake.").Width);
        int iconGap = ScalePx(6);
        int status = Math.Max(
            iconSize + iconGap + MeasureStatusMessages(_statusValue).Width,
            MeasureLabel(_remainingValue, LongestRemainingText()).Width) + ScalePx(20);

        return Math.Max(
            ScalePx(292),
            Math.Max(grid, Math.Max(drinkGrid, Math.Max(radio, Math.Max(check, Math.Max(hint, status))))));
    }

    private int GetStatusIconSize(int statusHeight) => Math.Max(ScalePx(18), statusHeight);

    private void LayoutStatusCard(int? knownCardWidth = null)
    {
        int cardWidth = knownCardWidth ?? _statusCard.ClientSize.Width;
        if (cardWidth <= 0)
        {
            return;
        }

        int innerPad = ScalePx(10);
        int innerGap = ScalePx(4);
        int iconGap = ScalePx(4);
        int innerWidth = Math.Max(1, cardWidth - (innerPad * 2));

        int statusHeight = MeasureStatusMessages(_statusValue).Height;
        int iconSize = GetStatusIconSize(statusHeight);
        int statusRowHeight = Math.Max(statusHeight, iconSize);
        int remainingHeight = MeasureLabel(_remainingValue, LongestRemainingText()).Height;

        int textWidth = Math.Min(
            Math.Max(1, innerWidth - iconSize - iconGap),
            MeasureLabel(_statusValue, _statusValue.Text).Width + ScalePx(2));
        int totalRowWidth = iconSize + iconGap + textWidth;
        int startX = innerPad + Math.Max(0, (innerWidth - totalRowWidth) / 2);

        _statusIcon.SetBounds(
            startX,
            innerPad + Math.Max(0, (statusRowHeight - iconSize) / 2),
            iconSize,
            iconSize);
        _statusValue.SetBounds(
            startX + iconSize + iconGap,
            innerPad + Math.Max(0, (statusRowHeight - statusHeight) / 2),
            textWidth,
            statusHeight);
        _remainingValue.SetBounds(
            innerPad,
            innerPad + statusRowHeight + innerGap,
            innerWidth,
            remainingHeight);

        DrinkStyle style = _session.IsActive ? _activeIconStyle : _settings.DrinkStyle;
        UpdateStatusIcon(_session.IsActive, style, iconSize);
    }

    private void UpdateStatusIcon(bool active, DrinkStyle style, int iconSize)
    {
        DrinkStyle resolved = style == DrinkStyle.Mix ? DrinkStyle.Coffee : style;
        int clampedSize = Math.Max(16, iconSize);
        if (_statusIconBitmap is not null
            && _statusIconStyle == resolved
            && _statusIconActive == active
            && _statusIconSize == clampedSize)
        {
            return;
        }

        Bitmap next = AppIcons.Draw(clampedSize, active, resolved);
        _statusIcon.Image = next;
        _statusIconBitmap?.Dispose();
        _statusIconBitmap = next;
        _statusIconStyle = resolved;
        _statusIconActive = active;
        _statusIconSize = clampedSize;
    }

    private void ApplyDurationButtonMargins(int buttonGap, int buttonHeight)
    {
        int half = buttonGap / 2;
        int rest = buttonGap - half;
        for (int i = 0; i < 6; i++)
        {
            int col = i % 2;
            int row = i / 2;
            int bottom = row == 2 ? 0 : buttonGap;
            _durationButtons[i].Margin = col == 0
                ? new Padding(0, 0, half, bottom)
                : new Padding(rest, 0, 0, bottom);
            _durationButtons[i].Dock = DockStyle.Fill;
            _durationGrid.RowStyles[row] = new RowStyle(SizeType.Absolute, buttonHeight + bottom);
        }
    }

    private void ApplyDrinkButtonMargins(int buttonGap, int drinkHeight)
    {
        int half = buttonGap / 2;
        int rest = buttonGap - half;
        int last = _drinkButtons.Count - 1;
        for (int i = 0; i < _drinkButtons.Count; i++)
        {
            int left = i == 0 ? 0 : rest;
            int right = i == last ? 0 : half;
            _drinkButtons[i].Margin = new Padding(left, 0, right, 0);
            _drinkButtons[i].Dock = DockStyle.Fill;
        }

        _drinkGrid.RowStyles[0] = new RowStyle(SizeType.Absolute, drinkHeight);
    }

    private static Size MeasureStatusMessages(Label label)
    {
        Size max = MeasureLabel(label, "Idle");
        foreach (string message in StatusMessages.All)
        {
            Size measured = MeasureLabel(label, message);
            max = new Size(Math.Max(max.Width, measured.Width), Math.Max(max.Height, measured.Height));
        }

        return max;
    }

    private void SetRow(int index, int height)
    {
        _root.RowStyles[index] = new RowStyle(SizeType.Absolute, height);
    }

    private int ScalePx(int logical) => Math.Max(1, (int)Math.Round(logical * (_layoutDpi / 96f)));

    private static Size MeasureText(string text, Font font)
    {
        return TextRenderer.MeasureText(
            text,
            font,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    private static Size MeasureLabel(Label label, string text)
    {
        Size size = TextRenderer.MeasureText(
            text,
            label.Font,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        return new Size(size.Width + 2, size.Height + 2);
    }

    private static Size MeasureRadio(RadioButton radio)
    {
        Size text = MeasureText(radio.Text, radio.Font);
        int glyph = Math.Max(16, text.Height);
        return new Size(text.Width + glyph + 8, Math.Max(text.Height, glyph) + 4);
    }

    private static Size MeasureCheck(CheckBox check)
    {
        Size text = MeasureText(check.Text, check.Font);
        int glyph = Math.Max(16, text.Height);
        return new Size(text.Width + glyph + 8, Math.Max(text.Height, glyph) + 4);
    }

    private static string LongestRemainingText() => "Until you end the session";

    private static Font PixelFont(string family, float pixels, FontStyle style)
    {
        return new Font(family, Math.Max(1f, pixels), style, GraphicsUnit.Pixel);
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
        menu.Items.Add("Open Caffeinated", null, (_, _) => ShowFromTray());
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

        var drinkStyleMenu = new ToolStripMenuItem("Drink style");
        drinkStyleMenu.DropDown.BackColor = Theme.Panel;
        drinkStyleMenu.DropDown.ForeColor = Theme.Text;
        var drinkStyleItems = new List<(DrinkStyle Style, ToolStripMenuItem Item)>();
        foreach ((DrinkStyle style, _, string menuLabel) in StatusMessages.Styles)
        {
            DrinkStyle captured = style;
            var item = new ToolStripMenuItem(menuLabel)
            {
                Checked = _settings.DrinkStyle == style
            };
            item.Click += (_, _) => SetDrinkStyle(captured);
            drinkStyleMenu.DropDownItems.Add(item);
            drinkStyleItems.Add((style, item));
        }

        menu.Items.Add(drinkStyleMenu);
        menu.Items.Add(new ToolStripSeparator());
        var endSessionItem = new ToolStripMenuItem("End session", null, (_, _) => _session.Stop())
        {
            Enabled = _session.IsActive
        };
        menu.Items.Add(endSessionItem);
        menu.Items.Add("Exit", null, (_, _) => ExitApp());
        menu.Opening += (_, _) =>
        {
            _syncingUi = true;
            keepDisplay.Checked = _settings.KeepDisplayOn;
            endSessionItem.Enabled = _session.IsActive;
            foreach ((DrinkStyle style, ToolStripMenuItem item) in drinkStyleItems)
            {
                item.Checked = _settings.DrinkStyle == style;
            }

            _syncingUi = false;
        };
        return menu;
    }

    private DarkButton MakeDurationButton(string label, TimeSpan? duration, bool custom)
    {
        var button = new DarkButton
        {
            Text = label,
            Dock = DockStyle.Fill,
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

    private static RadioButton MakeRadio(string text, bool isChecked)
    {
        return new RadioButton
        {
            Text = text,
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = Theme.Text,
            BackColor = Theme.Window,
            Checked = isChecked
        };
    }

    private void StartSession(TimeSpan? duration, bool custom = false)
    {
        try
        {
            _activeDuration = duration;
            _activeCustom = custom;
            (_activeStatusMessage, _activeIconStyle) = StatusMessages.PickRandomWithCategory(_settings.DrinkStyle, _activeStatusMessage);
            _session.Start(duration, _settings.KeepDisplayOn);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void SetDrinkStyle(DrinkStyle style)
    {
        _settings.DrinkStyle = style;
        _settings.Save();
        if (_session.IsActive)
        {
            (_activeStatusMessage, _activeIconStyle) = StatusMessages.PickRandomWithCategory(style, _activeStatusMessage);
        }

        RefreshUi();
    }

    private void StartCustomSession()
    {
        _dialogOpen = true;
        bool wasTopMost = TopMost;
        TopMost = false;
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
            TopMost = wasTopMost;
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
        if (_syncingUi)
        {
            return;
        }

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
        bool wasTopMost = TopMost;
        TopMost = false;
        try
        {
            MessageBox.Show(this, message, "Caffeinated", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            TopMost = wasTopMost;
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
            if (_activeStatusMessage is null)
            {
                (_activeStatusMessage, _activeIconStyle) = StatusMessages.PickRandomWithCategory(_settings.DrinkStyle);
            }

            Icon activeIcon = GetIcon(_activeIconStyle, active: true);
            _statusValue.Text = _activeStatusMessage;
            _statusValue.ForeColor = Theme.Green;
            _remainingValue.Text = _session.IsIndefinite
                ? "Until you end the session"
                : $"{DurationPresets.FormatRemaining(_session.Remaining ?? TimeSpan.Zero)} remaining";
            _endButton.Enabled = true;
            Icon = activeIcon;
            _tray.Icon = activeIcon;
            _tray.Text = _session.IsIndefinite
                ? "Caffeinated — awake"
                : $"Caffeinated — {DurationPresets.FormatRemaining(_session.Remaining ?? TimeSpan.Zero)} left";
        }
        else
        {
            Icon idleIcon = GetIcon(_settings.DrinkStyle, active: false);
            _activeDuration = null;
            _activeCustom = false;
            _statusValue.Text = "Idle";
            _statusValue.ForeColor = Theme.Text;
            _remainingValue.Text = "No session running";
            _endButton.Enabled = false;
            Icon = idleIcon;
            _tray.Icon = idleIcon;
            _tray.Text = "Caffeinated — idle";
        }

        HighlightActiveDuration();
        HighlightDrinkStyle();
        LayoutStatusCard();

        _displayHint.Text = _settings.KeepDisplayOn
            ? "Display stays on during a session."
            : "Display may turn off. The PC stays awake.";
    }

    private Icon GetIcon(DrinkStyle style, bool active)
    {
        DrinkStyle resolved = style == DrinkStyle.Mix ? DrinkStyle.Coffee : style;
        return _icons[(resolved, active)];
    }

    private void HighlightDrinkStyle()
    {
        foreach (DarkButton button in _drinkButtons)
        {
            button.Selected = button.Tag is DrinkStyle style && style == _settings.DrinkStyle;
        }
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
        ApplyLayout(DeviceDpi, simulateFonts: false);
        AnchorToTrayCorner();
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        ApplyLayout(DeviceDpi, simulateFonts: false);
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

    private void AnchorToTrayCorner()
    {
        Screen screen = Screen.FromPoint(Cursor.Position);
        Rectangle work = screen.WorkingArea;
        int margin = Math.Max(1, (int)Math.Round(8 * (DeviceDpi / 96f)));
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
