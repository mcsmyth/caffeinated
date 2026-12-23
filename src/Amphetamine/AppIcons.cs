using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Amphetamine;

internal static class AppIcons
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon Create(bool sessionActive)
    {
        using Bitmap bitmap = Draw(32, sessionActive);
        IntPtr handle = bitmap.GetHicon();
        try
        {
            using Icon temp = Icon.FromHandle(handle);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    public static Bitmap Draw(int size, bool sessionActive)
    {
        var bitmap = new Bitmap(size, size);
        using Graphics g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        Color fill = sessionActive ? Color.FromArgb(196, 92, 38) : Color.FromArgb(90, 90, 96);
        using var brush = new SolidBrush(fill);
        float pad = size * 0.08f;
        g.FillEllipse(brush, pad, pad, size - pad * 2, size - pad * 2);

        using var capsule = new SolidBrush(Color.White);
        float w = size * 0.46f;
        float h = size * 0.22f;
        float x = (size - w) / 2f;
        float y = (size - h) / 2f;
        using var path = Capsule(x, y, w, h);
        g.FillPath(capsule, path);

        using var split = new Pen(fill, Math.Max(1.4f, size / 18f));
        g.DrawLine(split, size / 2f, y + 1, size / 2f, y + h - 1);
        return bitmap;
    }

    private static GraphicsPath Capsule(float x, float y, float w, float h)
    {
        var path = new GraphicsPath();
        float r = h;
        path.AddArc(x, y, r, h, 90, 180);
        path.AddArc(x + w - r, y, r, h, 270, 180);
        path.CloseFigure();
        return path;
    }
}
