namespace Amphetamine;

internal sealed class CustomDurationForm : Form
{
    private readonly DarkCaption _caption;
    private readonly TableLayoutPanel _root;
    private readonly Label _hoursLabel;
    private readonly Label _minutesLabel;
    private readonly NumericUpDown _hours;
    private readonly NumericUpDown _minutes;
    private readonly DarkButton _start;
    private readonly DarkButton _cancel;
    private Font? _bodyFont;
    private int _fontDpi;
    private bool _fontsSimulated;
    private int _layoutDpi = 96;

    public TimeSpan Duration { get; private set; }

    public CustomDurationForm()
    {
        Text = "Custom duration";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Window;
        ForeColor = Theme.Text;
        Theme.ApplyDarkTitleBar(this);
        Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(48, 48, 48));
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        };

        _caption = new DarkCaption("Custom duration");
        _caption.CloseClicked += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        _root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Theme.Window,
            Margin = Padding.Empty
        };
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 1f));

        _hoursLabel = new Label
        {
            Text = "Hours",
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _minutesLabel = new Label
        {
            Text = "Minutes",
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = Theme.Muted,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _hours = MakeNumeric(0, 72, 0);
        _minutes = MakeNumeric(0, 59, 30);

        _start = new DarkButton
        {
            Text = "Start",
            Dock = DockStyle.Fill,
            Selected = true
        };
        _cancel = new DarkButton
        {
            Text = "Cancel",
            Dock = DockStyle.Fill,
            DialogResult = DialogResult.Cancel
        };

        _start.Click += (_, _) =>
        {
            var duration = TimeSpan.FromHours((double)_hours.Value) + TimeSpan.FromMinutes((double)_minutes.Value);
            if (duration <= TimeSpan.Zero)
            {
                MessageBox.Show(this, "Choose a duration of at least 1 minute.", "Caffeinated",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Duration = duration;
            DialogResult = DialogResult.OK;
            Close();
        };

        AcceptButton = _start;
        base.CancelButton = _cancel;
        _root.Controls.Add(_hoursLabel, 0, 0);
        _root.Controls.Add(_minutesLabel, 1, 0);
        _root.Controls.Add(_hours, 0, 1);
        _root.Controls.Add(_minutes, 1, 1);
        _root.Controls.Add(_start, 0, 2);
        _root.Controls.Add(_cancel, 1, 2);
        Controls.Add(_root);
        Controls.Add(_caption);

        DpiChanged += (_, e) => ApplyLayout(e.DeviceDpiNew, simulateFonts: false);
        if (!IsHandleCreated)
        {
            CreateHandle();
        }

        ApplyLayout(DeviceDpi, simulateFonts: false);
    }

    internal DarkButton StartButton => _start;
    internal DarkButton CancelActionButton => _cancel;
    internal NumericUpDown HoursBox => _hours;
    internal NumericUpDown MinutesBox => _minutes;

    internal void ApplyLayoutForDpi(int dpi)
    {
        ApplyLayout(dpi, simulateFonts: dpi != DeviceDpi);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bodyFont?.Dispose();
            _bodyFont = null;
        }

        base.Dispose(disposing);
    }

    private void ApplyLayout(int dpi, bool simulateFonts)
    {
        _layoutDpi = Math.Max(96, dpi);
        if (_bodyFont is null || _fontDpi != _layoutDpi || _fontsSimulated != simulateFonts)
        {
            Font nextFont = simulateFonts
                ? new Font("Segoe UI", Math.Max(1f, 12f * (_layoutDpi / 96f)), FontStyle.Regular, GraphicsUnit.Pixel)
                : new Font("Segoe UI", 9f);
            Font = nextFont;
            _bodyFont?.Dispose();
            _bodyFont = nextFont;
            _fontDpi = _layoutDpi;
            _fontsSimulated = simulateFonts;
        }

        int pad = ScalePx(10);
        int gap = ScalePx(6);
        int labelHeight = Measure("Hours").Height + ScalePx(4);
        int fieldHeight = Math.Max(ScalePx(24), _hours.PreferredHeight + ScalePx(4));
        int buttonHeight = Math.Max(ScalePx(30), Measure("Start").Height + ScalePx(12));
        int column = Math.Max(ScalePx(110), Measure("Minutes").Width + ScalePx(24));

        _hoursLabel.Margin = new Padding(0, 0, gap / 2, ScalePx(2));
        _minutesLabel.Margin = new Padding(gap - (gap / 2), 0, 0, ScalePx(2));
        _hours.Margin = new Padding(0, 0, gap / 2, gap);
        _minutes.Margin = new Padding(gap - (gap / 2), 0, 0, gap);
        _start.Margin = new Padding(0, 0, gap / 2, 0);
        _cancel.Margin = new Padding(gap - (gap / 2), 0, 0, 0);

        _root.Padding = new Padding(pad);
        _root.RowStyles[0] = new RowStyle(SizeType.Absolute, labelHeight + ScalePx(2));
        _root.RowStyles[1] = new RowStyle(SizeType.Absolute, fieldHeight + gap);
        _root.RowStyles[2] = new RowStyle(SizeType.Absolute, buttonHeight);

        _caption.ApplyDpi(_layoutDpi);
        ClientSize = new Size(
            (pad * 2) + (column * 2) + gap,
            _caption.Height + pad + labelHeight + ScalePx(2) + fieldHeight + gap + buttonHeight + pad);
        MinimumSize = Size;
        MaximumSize = Size;
        PerformLayout();
        _root.PerformLayout();
    }

    private NumericUpDown MakeNumeric(decimal minimum, decimal maximum, decimal value)
    {
        return new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = minimum,
            Maximum = maximum,
            Value = value,
            BackColor = Theme.Button,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    private int ScalePx(int logical) => Math.Max(1, (int)Math.Round(logical * (_layoutDpi / 96f)));

    private Size Measure(string text)
    {
        return TextRenderer.MeasureText(
            text,
            Font,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }
}
