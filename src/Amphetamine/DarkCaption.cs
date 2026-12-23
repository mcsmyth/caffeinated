using System.Drawing.Drawing2D;

namespace Amphetamine;

internal sealed class DarkCaption : Panel
{
    private readonly Label _title;
    private readonly DarkCloseButton _close;
    private Font? _titleFont;
    private int _dpi = 96;

    public DarkCaption(string title)
    {
        BackColor = Theme.Window;
        Dock = DockStyle.Top;
        Margin = Padding.Empty;
        Padding = Padding.Empty;

        _title = new Label
        {
            Text = title,
            AutoSize = false,
            ForeColor = Theme.Text,
            BackColor = Theme.Window,
            TextAlign = ContentAlignment.MiddleLeft,
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 0, 0, 0)
        };

        _close = new DarkCloseButton
        {
            Dock = DockStyle.Right,
            AccessibleName = "Close"
        };
        _close.Click += (_, _) => CloseClicked?.Invoke(this, EventArgs.Empty);

        Controls.Add(_title);
        Controls.Add(_close);
        ApplyDpi(96);
    }

    public event EventHandler? CloseClicked;

    public void ApplyDpi(int dpi)
    {
        int nextDpi = Math.Max(96, dpi);
        bool dpiChanged = _titleFont is null || nextDpi != _dpi;
        _dpi = nextDpi;
        Height = ScalePx(32);
        _close.Width = ScalePx(40);
        _title.Padding = new Padding(ScalePx(10), 0, 0, 0);
        if (dpiChanged)
        {
            var nextFont = new Font("Segoe UI", Math.Max(1f, 12f * (_dpi / 96f)), FontStyle.Regular, GraphicsUnit.Pixel);
            _title.Font = nextFont;
            _titleFont?.Dispose();
            _titleFont = nextFont;
        }

        _close.ApplyDpi(_dpi);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _titleFont?.Dispose();
            _titleFont = null;
        }

        base.Dispose(disposing);
    }

    private int ScalePx(int logical) => Math.Max(1, (int)Math.Round(logical * (_dpi / 96f)));
}

internal sealed class DarkCloseButton : Control
{
    private bool _hover;
    private bool _pressed;
    private int _dpi = 96;

    public DarkCloseButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Theme.Window;
        ForeColor = Theme.Text;
        Cursor = Cursors.Hand;
        TabStop = false;
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleName = "Close";
    }

    public void ApplyDpi(int dpi)
    {
        _dpi = Math.Max(96, dpi);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color fill = _pressed ? Color.FromArgb(48, 48, 48) : _hover ? Color.FromArgb(42, 42, 42) : Theme.Window;
        using var brush = new SolidBrush(fill);
        e.Graphics.FillRectangle(brush, ClientRectangle);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = _dpi / 96f;
        float arm = 4.2f * scale;
        float cx = Width / 2f;
        float cy = Height / 2f;
        using var pen = new Pen(Color.FromArgb(230, 230, 230), Math.Max(1.2f, 1.4f * scale))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        e.Graphics.DrawLine(pen, cx - arm, cy - arm, cx + arm, cy + arm);
        e.Graphics.DrawLine(pen, cx + arm, cy - arm, cx - arm, cy + arm);
    }
}
