using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Amphetamine;

internal static class AppIcons
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon Create(bool sessionActive, DrinkStyle style = DrinkStyle.Coffee)
    {
        int size = Math.Max(32, SystemInformation.SmallIconSize.Width * 2);
        using Bitmap bitmap = Draw(size, sessionActive, style);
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

    public static Icon CreateMultiSize(bool sessionActive, DrinkStyle style = DrinkStyle.Coffee)
    {
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 256];
        using var stream = new MemoryStream();
        WriteIco(stream, sizes, sessionActive, appTile: false, style);
        stream.Position = 0;
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }

    public static Bitmap Draw(int size, bool sessionActive, DrinkStyle style = DrinkStyle.Coffee)
    {
        return Render(size, sessionActive, appTile: false, style);
    }

    public static Bitmap DrawAppTile(int size, DrinkStyle style = DrinkStyle.Coffee)
    {
        return Render(size, sessionActive: true, appTile: true, style);
    }

    public static void WriteAppIcon(string path)
    {
        int[] sizes = [16, 24, 32, 48, 64, 128, 256];
        using var stream = File.Create(path);
        WriteIco(stream, sizes, sessionActive: true, appTile: true, DrinkStyle.Coffee);
    }

    private static Bitmap Render(int size, bool sessionActive, bool appTile, DrinkStyle style)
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
            DrawArtwork(g, hi, sessionActive, appTile, StrokeWidth(size) * scale, style);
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

    private static readonly Color MugColor = Color.FromArgb(250, 250, 252);
    private static readonly Color TileFillColor = Color.FromArgb(28, 28, 28);

    private static void DrawArtwork(Graphics g, int size, bool sessionActive, bool appTile, float stroke, DrinkStyle style)
    {
        if (appTile)
        {
            float inset = size * 0.04f;
            float radius = size * 0.22f;
            using GraphicsPath tile = RoundedRect(inset, inset, size - inset * 2f, size - inset * 2f, radius);
            using var tileBrush = new SolidBrush(TileFillColor);
            g.FillPath(tileBrush, tile);
            using var tilePen = new Pen(Color.FromArgb(54, 54, 54), Math.Max(1f, size * 0.012f));
            g.DrawPath(tilePen, tile);
        }

        switch (style)
        {
            case DrinkStyle.EnergyDrink:
                DrawEnergyCan(g, size, sessionActive, appTile, stroke);
                break;
            case DrinkStyle.Tea:
                DrawTea(g, size, sessionActive, appTile, stroke);
                break;
            default:
                DrawCoffee(g, size, sessionActive, appTile, stroke);
                break;
        }
    }

    private static void DrawCoffee(Graphics g, int size, bool sessionActive, bool appTile, float stroke)
    {
        MugLayout layout = MeasureMug(size, appTile);
        using GraphicsPath cup = CupPath(layout);
        using GraphicsPath handle = HandlePath(layout, stroke);

        if (sessionActive)
        {
            using var fill = new SolidBrush(MugColor);
            g.FillPath(fill, cup);
            DrawSteam(g, layout, stroke);
        }

        using var pen = new Pen(MugColor, stroke)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawPath(pen, handle);
        g.DrawPath(pen, cup);
        DrawSaucer(g, layout, pen);
    }

    private static void DrawEnergyCan(Graphics g, int size, bool sessionActive, bool appTile, float stroke)
    {
        float left = appTile ? size * 0.29f : size * 0.22f;
        float width = appTile ? size * 0.42f : size * 0.56f;
        float right = left + width;
        float top = appTile ? size * 0.18f : size * 0.11f;
        float bottom = appTile ? size * 0.84f : size * 0.90f;
        float height = bottom - top;
        float neckY = top + height * 0.13f;
        float neckInset = width * 0.15f;
        float bottomR = width * 0.16f;

        using var can = new GraphicsPath();
        can.AddLine(left + neckInset, top, right - neckInset, top);
        can.AddLine(right - neckInset, top, right, neckY);
        can.AddLine(right, neckY, right, bottom - bottomR);
        can.AddArc(right - bottomR * 2f, bottom - bottomR * 2f, bottomR * 2f, bottomR * 2f, 0, 90);
        can.AddLine(right - bottomR, bottom, left + bottomR, bottom);
        can.AddArc(left, bottom - bottomR * 2f, bottomR * 2f, bottomR * 2f, 90, 90);
        can.AddLine(left, bottom - bottomR, left, neckY);
        can.AddLine(left, neckY, left + neckInset, top);
        can.CloseFigure();

        using var pen = new Pen(MugColor, stroke)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        if (sessionActive)
        {
            using var fill = new SolidBrush(MugColor);
            g.FillPath(fill, can);
            g.DrawPath(pen, can);

            // Punch a crisp lightning bolt through the filled can.
            using GraphicsPath bolt = LightningBoltPath(left, neckY, width, bottom - neckY);
            DrawCutoutPath(g, bolt, appTile);
        }
        else
        {
            g.DrawPath(pen, can);
            // Subtle top shoulder rim line on the empty can.
            g.DrawLine(pen, left + stroke * 0.4f, neckY, right - stroke * 0.4f, neckY);
        }

        // Small pull-tab accent on top rim.
        float tabLeft = left + width * 0.34f;
        float tabRight = left + width * 0.66f;
        float tabY = top - stroke * 0.75f;
        g.DrawLine(pen, tabLeft, tabY, tabRight, tabY);
    }

    private static GraphicsPath LightningBoltPath(float bodyLeft, float bodyTop, float bodyWidth, float bodyHeight)
    {
        float cx = bodyLeft + bodyWidth * 0.50f;
        float cy = bodyTop + bodyHeight * 0.50f;
        float w = bodyWidth * 0.48f;
        float h = bodyHeight * 0.68f;

        PointF[] pts =
        [
            new(cx + w * 0.14f, cy - h * 0.50f),
            new(cx - w * 0.48f, cy + h * 0.06f),
            new(cx - w * 0.04f, cy + h * 0.06f),
            new(cx - w * 0.16f, cy + h * 0.50f),
            new(cx + w * 0.48f, cy - h * 0.08f),
            new(cx + w * 0.04f, cy - h * 0.08f)
        ];

        var path = new GraphicsPath();
        path.AddPolygon(pts);
        return path;
    }

    private static void DrawTea(Graphics g, int size, bool sessionActive, bool appTile, float stroke)
    {
        MugLayout layout = MeasureTeaCup(size, appTile);
        using GraphicsPath cup = CupPath(layout);
        using GraphicsPath handle = HandlePath(layout, stroke);

        using var pen = new Pen(MugColor, stroke)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        float stringX = layout.Left + layout.Width * 0.34f;
        float stringTop = layout.Top;
        float tagSize = layout.Width * 0.30f;
        float tagX = stringX - tagSize / 2f;
        float tagY = layout.Top + layout.Height * 0.34f;

        if (sessionActive)
        {
            using var fill = new SolidBrush(MugColor);
            g.FillPath(fill, cup);
            DrawSteam(g, layout, stroke);
            g.DrawPath(pen, handle);
            g.DrawPath(pen, cup);
            DrawSaucer(g, layout, pen);

            // Cut out the tea bag string and tag so Tea stays visually distinct when filled.
            float cutStroke = Math.Max(stroke * 0.85f, size * 0.045f);
            using var tag = RoundedRect(tagX, tagY, tagSize, tagSize, tagSize * 0.22f);
            DrawCutoutLine(g, stringX, stringTop - stroke * 0.3f, stringX, tagY, cutStroke, appTile);
            DrawCutoutPath(g, tag, appTile);
        }
        else
        {
            g.DrawPath(pen, handle);
            g.DrawPath(pen, cup);
            DrawSaucer(g, layout, pen);

            using var tagPen = new Pen(MugColor, Math.Max(stroke * 0.78f, 1f))
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(tagPen, stringX, stringTop, stringX, tagY);
            using var tag = RoundedRect(tagX, tagY, tagSize, tagSize, tagSize * 0.22f);
            g.DrawPath(tagPen, tag);
        }
    }

    private static MugLayout MeasureTeaCup(int size, bool appTile)
    {
        float pad = appTile ? size * 0.19f : size * 0.05f;
        float top = appTile ? size * 0.33f : size * 0.26f;
        float width = size * (appTile ? 0.44f : 0.60f);
        float height = size * (appTile ? 0.38f : 0.48f);
        float bottomRadius = size * (size <= 24 ? 0.21f : 0.19f);
        float taper = size * (size <= 24 ? 0.075f : 0.065f);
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

    private static void DrawCutoutPath(Graphics g, GraphicsPath path, bool appTile)
    {
        CompositingMode prev = g.CompositingMode;
        try
        {
            if (appTile)
            {
                using var brush = new SolidBrush(TileFillColor);
                g.FillPath(brush, path);
            }
            else
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                using var brush = new SolidBrush(Color.Transparent);
                g.FillPath(brush, path);
            }
        }
        finally
        {
            g.CompositingMode = prev;
        }
    }

    private static void DrawCutoutLine(Graphics g, float x1, float y1, float x2, float y2, float width, bool appTile)
    {
        CompositingMode prev = g.CompositingMode;
        try
        {
            Color color = appTile ? TileFillColor : Color.Transparent;
            if (!appTile)
            {
                g.CompositingMode = CompositingMode.SourceCopy;
            }

            using var pen = new Pen(color, width)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLine(pen, x1, y1, x2, y2);
        }
        finally
        {
            g.CompositingMode = prev;
        }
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

    private static void DrawSteam(Graphics g, MugLayout mug, float stroke)
    {
        float steamStroke = mug.Canvas <= 24
            ? Math.Max(stroke * 0.95f, mug.Canvas * 0.055f)
            : Math.Max(stroke * 0.72f, mug.Canvas * 0.018f);
        using var pen = new Pen(MugColor, steamStroke)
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

    private static void WriteIco(Stream stream, int[] sizes, bool sessionActive, bool appTile, DrinkStyle style)
    {
        var images = new List<byte[]>();
        foreach (int size in sizes)
        {
            using Bitmap bitmap = appTile ? DrawAppTile(size, style) : Draw(size, sessionActive, style);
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
