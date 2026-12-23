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
        WriteIco(stream, sizes, sessionActive, appTile: false);
        stream.Position = 0;
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }

    public static Bitmap Draw(int size, bool sessionActive)
    {
        return Render(size, sessionActive, appTile: false);
    }

    public static Bitmap DrawAppTile(int size)
    {
        return Render(size, sessionActive: true, appTile: true);
    }

    public static void WriteAppIcon(string path)
    {
        int[] sizes = [16, 24, 32, 48, 64, 128, 256];
        using var stream = File.Create(path);
        WriteIco(stream, sizes, sessionActive: true, appTile: true);
    }

    private static Bitmap Render(int size, bool sessionActive, bool appTile)
    {
        int scale = size <= 32 ? 8 : 4;
        int hi = size * scale;
        using var large = new Bitmap(hi, hi, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(large))
        {
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);
            DrawArtwork(g, hi, sessionActive, appTile, StrokeWidth(size) * scale);
        }

        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using Graphics dest = Graphics.FromImage(bitmap);
        dest.SmoothingMode = SmoothingMode.HighQuality;
        dest.PixelOffsetMode = PixelOffsetMode.HighQuality;
        dest.CompositingQuality = CompositingQuality.HighQuality;
        dest.InterpolationMode = InterpolationMode.HighQualityBicubic;
        dest.Clear(Color.Transparent);
        dest.DrawImage(large, new Rectangle(0, 0, size, size));
        return bitmap;
    }

    private static void DrawArtwork(Graphics g, int size, bool sessionActive, bool appTile, float stroke)
    {
        if (appTile)
        {
            float inset = size * 0.04f;
            float radius = size * 0.22f;
            using GraphicsPath tile = RoundedRect(inset, inset, size - inset * 2f, size - inset * 2f, radius);
            using var tileBrush = new SolidBrush(Color.FromArgb(28, 28, 28));
            g.FillPath(tileBrush, tile);
            using var tilePen = new Pen(Color.FromArgb(54, 54, 54), Math.Max(1f, size * 0.012f));
            g.DrawPath(tilePen, tile);
        }

        MugLayout layout = MeasureMug(size, appTile);
        using GraphicsPath cup = CupPath(layout);
        using GraphicsPath handle = HandlePath(layout, stroke);

        if (sessionActive)
        {
            using var coffee = new SolidBrush(Theme.Green);
            g.FillPath(coffee, cup);

            using GraphicsPath liquid = LiquidPath(layout, stroke);
            using var deep = new SolidBrush(Color.FromArgb(42, 186, 86));
            g.FillPath(deep, liquid);

            DrawMeniscus(g, layout, stroke);
            DrawSteam(g, layout, stroke);
        }

        Color outline = sessionActive
            ? Color.FromArgb(232, 255, 240)
            : Color.FromArgb(250, 250, 252);
        using var pen = new Pen(outline, stroke)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawPath(pen, handle);
        g.DrawPath(pen, cup);
        DrawSaucer(g, layout, pen);
    }

    private static MugLayout MeasureMug(int size, bool appTile)
    {
        float pad = appTile ? size * 0.20f : size * 0.06f;
        float top = appTile ? size * 0.30f : size * 0.22f;
        float width = size * (appTile ? 0.42f : 0.58f);
        float height = size * (appTile ? 0.40f : 0.52f);
        float bottomRadius = size * (size <= 24 ? 0.16f : 0.14f);
        float taper = size * (size <= 24 ? 0.045f : 0.034f);
        return new MugLayout(
            pad,
            top,
            width,
            height,
            Math.Max(size * 0.012f, 1.2f),
            bottomRadius,
            taper,
            size);
    }

    private static GraphicsPath CupPath(MugLayout mug)
    {
        float left = mug.Left;
        float top = mug.Top;
        float right = mug.Left + mug.Width;
        float bottom = mug.Top + mug.Height;
        float topR = mug.TopRadius;
        float botR = mug.BottomRadius;
        float taper = mug.Taper;

        var path = new GraphicsPath();
        path.AddLine(left + topR, top, right - topR, top);
        path.AddArc(right - topR * 2f, top, topR * 2f, topR * 2f, 270, 90);
        path.AddLine(right, top + topR, right - taper, bottom - botR);
        path.AddArc(right - taper - botR * 2f, bottom - botR * 2f, botR * 2f, botR * 2f, 0, 90);
        path.AddLine(right - taper - botR, bottom, left + taper + botR, bottom);
        path.AddArc(left + taper, bottom - botR * 2f, botR * 2f, botR * 2f, 90, 90);
        path.AddLine(left + taper, bottom - botR, left, top + topR);
        path.AddArc(left, top, topR * 2f, topR * 2f, 180, 90);
        path.CloseFigure();
        return path;
    }

    private static GraphicsPath HandlePath(MugLayout mug, float stroke)
    {
        float right = mug.Left + mug.Width;
        float attachTop = mug.Top + mug.Height * 0.22f;
        float attachBottom = mug.Top + mug.Height * 0.62f;
        float overlap = stroke * 0.35f;
        float outer = right + mug.Width * (mug.Canvas <= 24 ? 0.40f : 0.34f);
        var path = new GraphicsPath();
        path.AddBezier(
            right - overlap, attachTop,
            outer, attachTop - mug.Height * 0.02f,
            outer, attachBottom + mug.Height * 0.02f,
            right - overlap, attachBottom);
        return path;
    }

    private static GraphicsPath LiquidPath(MugLayout mug, float stroke)
    {
        float inset = stroke * 1.15f;
        float left = mug.Left + mug.Taper * 0.35f + inset;
        float top = mug.Top + mug.Height * 0.22f;
        float right = mug.Left + mug.Width - mug.Taper * 0.35f - inset;
        float bottom = mug.Top + mug.Height - inset;
        float botR = Math.Max(1f, mug.BottomRadius - inset);
        var path = new GraphicsPath();
        path.AddLine(left, top, right, top);
        path.AddLine(right, top, right - mug.Taper * 0.4f, bottom - botR);
        path.AddArc(right - mug.Taper * 0.4f - botR * 2f, bottom - botR * 2f, botR * 2f, botR * 2f, 0, 90);
        path.AddLine(right - mug.Taper * 0.4f - botR, bottom, left + mug.Taper * 0.4f + botR, bottom);
        path.AddArc(left + mug.Taper * 0.4f, bottom - botR * 2f, botR * 2f, botR * 2f, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void DrawMeniscus(Graphics g, MugLayout mug, float stroke)
    {
        float inset = stroke * 1.4f;
        float x = mug.Left + inset;
        float y = mug.Top + mug.Height * 0.16f;
        float w = mug.Width - inset * 2f;
        float h = Math.Max(stroke * 1.6f, mug.Canvas * 0.035f);
        using var brush = new SolidBrush(Color.FromArgb(170, 214, 255, 220));
        g.FillEllipse(brush, x, y, w, h);
    }

    private static void DrawSteam(Graphics g, MugLayout mug, float stroke)
    {
        float steamStroke = mug.Canvas <= 24
            ? Math.Max(stroke * 0.95f, mug.Canvas * 0.055f)
            : Math.Max(stroke * 0.72f, mug.Canvas * 0.018f);
        using var pen = new Pen(Color.FromArgb(220, 236, 255, 242), steamStroke)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        float baseY = mug.Top - mug.Canvas * 0.03f;
        float topY = mug.Canvas * (mug.Canvas >= mug.Width * 2.2f ? 0.08f : 0.07f);
        float wave = mug.Canvas * 0.028f;
        float[] centers =
        [
            mug.Left + mug.Width * 0.34f,
            mug.Left + mug.Width * 0.62f
        ];

        foreach (float cx in centers)
        {
            using var path = new GraphicsPath();
            path.AddBezier(
                cx, baseY,
                cx - wave, baseY - (baseY - topY) * 0.38f,
                cx + wave, topY + (baseY - topY) * 0.42f,
                cx, topY);
            g.DrawPath(pen, path);
        }
    }

    private static void DrawSaucer(Graphics g, MugLayout mug, Pen pen)
    {
        float y = mug.Top + mug.Height + mug.Canvas * 0.038f;
        float left = mug.Left + mug.Width * 0.08f;
        float right = mug.Left + mug.Width * 0.92f;
        g.DrawLine(pen, left, y, right, y);
    }

    private static float StrokeWidth(int size)
    {
        return size switch
        {
            <= 16 => 1.35f,
            <= 20 => 1.45f,
            <= 24 => 1.55f,
            <= 32 => 1.7f,
            <= 48 => 1.75f,
            <= 64 => 2.05f,
            <= 128 => 3.1f,
            _ => Math.Max(4.2f, size * 0.018f)
        };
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

    private static void WriteIco(Stream stream, int[] sizes, bool sessionActive, bool appTile)
    {
        var images = new List<byte[]>();
        foreach (int size in sizes)
        {
            using Bitmap bitmap = appTile ? DrawAppTile(size) : Draw(size, sessionActive);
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

    private readonly record struct MugLayout(
        float Left,
        float Top,
        float Width,
        float Height,
        float TopRadius,
        float BottomRadius,
        float Taper,
        float Canvas);
}
