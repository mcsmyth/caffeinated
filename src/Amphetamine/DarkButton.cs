using System.Drawing.Drawing2D;

namespace Amphetamine;

internal sealed class DarkButton : Button
{
    private bool _hover;
    private bool _selected;

    public DarkButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = Theme.Button;
        FlatAppearance.MouseDownBackColor = Theme.ButtonHover;
        BackColor = Theme.Button;
        ForeColor = Theme.Text;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value)
            {
                return;
            }

            _selected = value;
            Invalidate();
        }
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
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Window);

        Rectangle bounds = new(0, 0, Width - 1, Height - 1);
        int radius = Math.Max(3, (int)Math.Round(5 * (DeviceDpi / 96f)));
        using GraphicsPath path = RoundedRect(bounds, radius);
        Color fill = !Enabled ? Color.FromArgb(32, 32, 32) : _hover ? Theme.ButtonHover : Theme.Button;
        using var brush = new SolidBrush(fill);
        e.Graphics.FillPath(brush, path);

        Color border = Selected ? Theme.Green : Color.FromArgb(58, 58, 58);
        using var pen = new Pen(border, Selected ? 1.8f : 1f);
        e.Graphics.DrawPath(pen, path);

        Color text = !Enabled ? Theme.Disabled : Selected ? Theme.Green : Theme.Text;
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            ClientRectangle,
            text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
