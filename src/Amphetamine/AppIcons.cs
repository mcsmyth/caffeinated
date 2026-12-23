using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Amphetamine;

internal static class AppIcons
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon Create(bool sessionActive)
    {
        int size = Math.Max(32, SystemInformation.SmallIconSize.Width * 2);
        using Bitmap bitmap = Draw(size, sessionActive);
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

    public static Icon CreateMultiSize(bool sessionActive)
    {
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 256];
        using var stream = new MemoryStream();
        WriteIco(stream, sizes, sessionActive);
        stream.Position = 0;
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }

    public static Bitmap Draw(int size, bool sessionActive)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.Clear(Color.Transparent);

        float stroke = StrokeWidth(size);
        float steamTop = sessionActive ? size * 0.04f : size * 0.16f;
        float bodyLeft = size * 0.10f;
        float bodyTop = sessionActive ? size * 0.30f : size * 0.22f;
        float bodyWidth = size * 0.56f;
        float bodyHeight = size * 0.58f;
        float radius = Math.Max(1.5f, size * 0.10f);

        using GraphicsPath body = RoundedRect(bodyLeft, bodyTop, bodyWidth, bodyHeight, radius);
        using GraphicsPath handle = MugHandle(bodyLeft, bodyTop, bodyWidth, bodyHeight, size);

        if (sessionActive)
        {
            using var fill = new SolidBrush(Theme.Green);
            g.FillPath(fill, body);

            float inset = Math.Max(stroke * 0.85f, size * 0.08f);
            using GraphicsPath coffee = RoundedRect(
                bodyLeft + inset,
                bodyTop + inset * 0.7f,
                bodyWidth - inset * 2f,
                bodyHeight - inset * 1.7f,
                Math.Max(1f, radius - inset * 0.4f));
            using var coffeeBrush = new SolidBrush(Color.FromArgb(34, 168, 72));
            g.FillPath(coffeeBrush, coffee);

            using var rim = new SolidBrush(Color.FromArgb(180, 255, 196));
            float rimHeight = Math.Max(1.4f, size * 0.08f);
            g.FillEllipse(rim, bodyLeft + inset, bodyTop + stroke * 0.4f, bodyWidth - inset * 2f, rimHeight);

            DrawSteam(g, size, steamTop, bodyLeft, bodyWidth, stroke);
        }

        Color outline = sessionActive ? Color.FromArgb(236, 255, 240) : Color.FromArgb(245, 245, 247);
        using var pen = new Pen(outline, stroke)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawPath(pen, body);
        g.DrawPath(pen, handle);

        float rimY = bodyTop + stroke * 0.15f;
        g.DrawLine(pen, bodyLeft + stroke, rimY, bodyLeft + bodyWidth - stroke, rimY);
        return bitmap;
    }

    public static void WriteAppIcon(string path)
    {
        int[] sizes = [16, 24, 32, 48, 64, 128, 256];
        using var stream = File.Create(path);
        WriteIco(stream, sizes, sessionActive: true);
    }

    private static float StrokeWidth(int size)
    {
        if (size <= 16)
        {
            return 1.8f;
        }

        if (size <= 24)
        {
            return 2.1f;
        }

        return Math.Max(2.2f, size * 0.075f);
    }

    private static void DrawSteam(Graphics g, int size, float steamTop, float bodyLeft, float bodyWidth, float stroke)
    {
        using var pen = new Pen(Color.FromArgb(230, 255, 236), Math.Max(1.6f, stroke * 0.85f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        float baseY = steamTop + size * 0.20f;
        float topY = steamTop;
        float[] centers = [bodyLeft + bodyWidth * 0.32f, bodyLeft + bodyWidth * 0.62f];
        float wave = Math.Max(1.2f, size * 0.045f);

        foreach (float cx in centers)
        {
            using var path = new GraphicsPath();
            path.AddBezier(
                cx, baseY,
                cx - wave, baseY - (baseY - topY) * 0.35f,
                cx + wave, topY + (baseY - topY) * 0.35f,
                cx, topY);
            g.DrawPath(pen, path);
        }
    }

    private static GraphicsPath MugHandle(float bodyLeft, float bodyTop, float bodyWidth, float bodyHeight, int size)
    {
        var path = new GraphicsPath();
        float handleLeft = bodyLeft + bodyWidth - size * 0.02f;
        float handleTop = bodyTop + bodyHeight * 0.22f;
        float handleWidth = size * 0.26f;
        float handleHeight = bodyHeight * 0.48f;
        path.AddArc(handleLeft, handleTop, handleWidth, handleHeight, 280, 200);
        return path;
    }

    private static GraphicsPath RoundedRect(float x, float y, float w, float h, float radius)
    {
        float d = Math.Min(radius * 2f, Math.Min(w, h));
        var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void WriteIco(Stream stream, int[] sizes, bool sessionActive)
    {
        var images = new List<byte[]>();
        foreach (int size in sizes)
        {
            using Bitmap bitmap = Draw(size, sessionActive);
            using var png = new MemoryStream();
            bitmap.Save(png, ImageFormat.Png);
            images.Add(png.ToArray());
        }

        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)images.Count);

        int offset = 6 + (16 * images.Count);
        for (int i = 0; i < images.Count; i++)
        {
            int size = sizes[i];
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)(size >= 256 ? 0 : size));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(images[i].Length);
            writer.Write(offset);
            offset += images[i].Length;
        }

        foreach (byte[] image in images)
        {
            writer.Write(image);
        }
    }
}
