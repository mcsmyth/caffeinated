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
        int[] sizes = [16, 20, 24, 32, 40, 48, 64];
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
        g.Clear(Color.Transparent);

        Color fill = sessionActive ? Theme.Green : Color.FromArgb(210, 210, 214);
        using var brush = new SolidBrush(fill);
        float pad = Math.Max(1f, size * 0.04f);
        g.FillEllipse(brush, pad, pad, size - pad * 2, size - pad * 2);

        using var capsule = new SolidBrush(sessionActive ? Color.White : Color.FromArgb(28, 28, 28));
        float w = size * 0.58f;
        float h = size * 0.28f;
        float x = (size - w) / 2f;
        float y = (size - h) / 2f;
        using var path = Capsule(x, y, w, h);
        g.FillPath(capsule, path);

        using var split = new Pen(fill, Math.Max(1.6f, size / 14f));
        g.DrawLine(split, size / 2f, y + 1, size / 2f, y + h - 1);
        return bitmap;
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
