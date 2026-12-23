using System.Runtime.InteropServices;

namespace Amphetamine;

internal static class Theme
{
    public static readonly Color Window = Color.FromArgb(18, 18, 18);
    public static readonly Color Panel = Color.FromArgb(28, 28, 28);
    public static readonly Color Button = Color.FromArgb(42, 42, 42);
    public static readonly Color ButtonHover = Color.FromArgb(54, 54, 54);
    public static readonly Color Text = Color.FromArgb(236, 236, 236);
    public static readonly Color Muted = Color.FromArgb(158, 158, 158);
    public static readonly Color Green = Color.FromArgb(61, 220, 100);
    public static readonly Color Disabled = Color.FromArgb(96, 96, 96);

    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void ApplyDarkTitleBar(Form form)
    {
        void Apply(object? sender, EventArgs e)
        {
            int useDark = 1;
            if (DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkModeBefore20H1, ref useDark, sizeof(int));
            }
        }

        if (form.IsHandleCreated)
        {
            Apply(form, EventArgs.Empty);
        }
        else
        {
            form.HandleCreated += Apply;
        }
    }
}
