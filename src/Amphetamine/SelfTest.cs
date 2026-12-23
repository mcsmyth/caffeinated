using System.Text;

namespace Amphetamine;

internal static class SelfTest
{
    public static int Run()
    {
        var log = new StringBuilder();
        int failures = 0;

        void Check(string name, bool condition, string detail)
        {
            string line = condition ? $"PASS  {name}" : $"FAIL  {name}: {detail}";
            log.AppendLine(line);
            Console.WriteLine(line);
            if (!condition)
            {
                failures++;
            }
        }

        using var session = new KeepAwakeSession();
        using var pump = new Form { ShowInTaskbar = false, Opacity = 0, WindowState = FormWindowState.Minimized };
        pump.Show();

        try
        {
            PowerApi.AllowSleep();
            Pump(200);

            session.Start(null, keepDisplayOn: true);
            Pump(300);
            Check("indefinite session is active", session.IsActive && session.IsIndefinite, "session did not start");
            AssertPower(Check, "indefinite + display on", expectSystem: true, expectDisplay: true);

            session.SetKeepDisplayOn(false);
            Pump(300);
            Check("display-may-sleep keeps the session active", session.IsActive && !session.KeepDisplayOn, "display flag did not update");
            AssertPower(Check, "indefinite + display may sleep", expectSystem: true, expectDisplay: false);

            session.Stop();
            Pump(300);
            Check("stop ends the indefinite session", !session.IsActive, "session still active");
            AssertPower(Check, "after stop", expectSystem: false, expectDisplay: false);

            bool ended = false;
            session.Ended += (_, _) => ended = true;
            session.Start(TimeSpan.FromSeconds(2), keepDisplayOn: true);
            Pump(300);
            Check("timed session is active", session.IsActive && !session.IsIndefinite, "timed session did not start");
            Check("timed session reports remaining time", session.Remaining is { } left && left > TimeSpan.Zero, "remaining time missing");
            AssertPower(Check, "timed + display on", expectSystem: true, expectDisplay: true);

            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (!ended && DateTime.UtcNow < deadline)
            {
                Pump(100);
            }

            Check("timed session ends on its own", ended && !session.IsActive, "session did not expire");
            AssertPower(Check, "after timed session", expectSystem: false, expectDisplay: false);

            session.Start(TimeSpan.FromMinutes(15), keepDisplayOn: false);
            Pump(200);
            session.Stop();
            Pump(200);
            Check("early stop ends a timed session", !session.IsActive, "session still active after early stop");
            AssertPower(Check, "after early stop", expectSystem: false, expectDisplay: false);

            bool originalStartup = StartupRegistration.IsEnabled();
            try
            {
                StartupRegistration.SetEnabled(true);
                Check("start with Windows can be enabled", StartupRegistration.IsEnabled(), "Run key missing after enable");
                StartupRegistration.SetEnabled(false);
                Check("start with Windows can be disabled", !StartupRegistration.IsEnabled(), "Run key still present after disable");
            }
            finally
            {
                StartupRegistration.SetEnabled(originalStartup);
            }
        }
        catch (Exception ex)
        {
            failures++;
            string line = $"FAIL  unexpected error: {ex}";
            log.AppendLine(line);
            Console.WriteLine(line);
        }
        finally
        {
            session.Stop();
            pump.Close();
        }

        string summary = failures == 0 ? "SELF-TEST PASSED" : $"SELF-TEST FAILED ({failures})";
        log.AppendLine(summary);
        Console.WriteLine(summary);

        try
        {
            string dir = Path.Combine(Path.GetTempPath(), "Amphetamine");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "self-test.log"), log.ToString());
        }
        catch
        {
            // Logging is best-effort.
        }

        return failures == 0 ? 0 : 1;
    }

    private static void AssertPower(
        Action<string, bool, string> check,
        string label,
        bool expectSystem,
        bool expectDisplay)
    {
        uint? state = PowerApi.TryGetSystemExecutionState();
        if (state is null)
        {
            check($"{label}: read system execution state", false, "CallNtPowerInformation failed");
            return;
        }

        bool system = PowerApi.SystemPreventsSleep(state.Value);
        bool display = PowerApi.SystemKeepsDisplayOn(state.Value);
        check(
            $"{label}: system sleep blocked = {expectSystem}",
            system == expectSystem,
            $"execution state 0x{state.Value:X8}");
        check(
            $"{label}: display kept on = {expectDisplay}",
            display == expectDisplay,
            $"execution state 0x{state.Value:X8}");
    }

    private static void Pump(int milliseconds)
    {
        DateTime until = DateTime.UtcNow.AddMilliseconds(milliseconds);
        while (DateTime.UtcNow < until)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
    }
}
