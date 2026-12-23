using Microsoft.Win32;

namespace Amphetamine;

internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Caffeinated";
    private const string LegacyValueName = "Amphetamine";

    public static bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        object? value = key?.GetValue(ValueName) ?? key?.GetValue(LegacyValueName);
        return value is string path && path.Length > 0;
    }

    public static void SetEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("Could not open the Windows startup registry key.");

        if (enabled)
        {
            string exe = Environment.ProcessPath
                ?? throw new InvalidOperationException("Could not resolve the Caffeinated executable path.");
            key.SetValue(ValueName, $"\"{exe}\" --tray");
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        }
    }
}
