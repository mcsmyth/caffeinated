using System.Runtime.InteropServices;

namespace Amphetamine;

internal static class Program
{
    [DllImport("kernel32.dll")]
    private static extern bool AllocConsole();

    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        int writeIconIndex = Array.FindIndex(args, arg => string.Equals(arg, "--write-icon", StringComparison.OrdinalIgnoreCase));
        if (writeIconIndex >= 0 && writeIconIndex + 1 < args.Length)
        {
            AppIcons.WriteAppIcon(args[writeIconIndex + 1]);
            return 0;
        }

        if (args.Any(arg => string.Equals(arg, "--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            AllocConsole();
            return SelfTest.Run();
        }

        using var mutex = new Mutex(true, @"Local\CaffeinatedKeepAwake", out bool created);
        if (!created)
        {
            return 0;
        }

        Application.Run(new MainForm());
        return 0;
    }
}
