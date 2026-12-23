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
