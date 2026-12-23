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
                Check("Run on Startup can be enabled", StartupRegistration.IsEnabled(), "Run key missing after enable");
                StartupRegistration.SetEnabled(false);
                Check("Run on Startup can be disabled", !StartupRegistration.IsEnabled(), "Run key still present after disable");
            }
            finally
            {
                StartupRegistration.SetEnabled(originalStartup);
            }

            Check(
                "format remaining handles sub-hour durations",
                DurationPresets.FormatRemaining(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(9)) == "05:09",
                DurationPresets.FormatRemaining(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(9)));
            Check(
                "format remaining handles 24+ hour durations without wrapping",
                DurationPresets.FormatRemaining(new TimeSpan(25, 3, 4)) == "25:03:04",
                DurationPresets.FormatRemaining(new TimeSpan(25, 3, 4)));
            Check(
                "format remaining handles max custom duration",
                DurationPresets.FormatRemaining(new TimeSpan(72, 59, 0)) == "72:59:00",
                DurationPresets.FormatRemaining(new TimeSpan(72, 59, 0)));

            foreach ((DrinkStyle style, _, _) in StatusMessages.Styles)
            {
                (string picked, DrinkStyle category) = StatusMessages.PickRandomWithCategory(style);
                Check(
                    $"status message pool for {style} returns a valid line",
                    StatusMessages.ForStyle(style).Contains(picked) && category != DrinkStyle.Mix,
                    $"unexpected value: {picked} ({category})");
            }

            foreach (DrinkStyle style in new[] { DrinkStyle.Coffee, DrinkStyle.EnergyDrink, DrinkStyle.Tea })
            {
                using Icon idle = AppIcons.CreateMultiSize(sessionActive: false, style);
                using Icon active = AppIcons.CreateMultiSize(sessionActive: true, style);
                Check(
                    $"tray icons render for {style}",
                    idle.Width > 0 && active.Width > 0,
                    $"idle={idle.Width} active={active.Width}");
            }

            CheckPopupLayout(Check);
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
            string dir = Path.Combine(Path.GetTempPath(), "Caffeinated");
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

    private static void CheckPopupLayout(Action<string, bool, string> check)
    {
        using var form = new MainForm(enableTray: false);
        form.ShowForLayoutTest();
        Pump(100);

        foreach (int dpi in new[] { 96, 144, 168, 192 })
        {
            form.ApplyLayoutForDpi(dpi);
            form.PerformLayout();
            Pump(50);
            CheckMainLayout(check, form, dpi);
        }

        form.Hide();

        using var dialog = new CustomDurationForm();
        dialog.Show();
        Pump(50);
        foreach (int dpi in new[] { 96, 144, 168, 192 })
        {
            dialog.ApplyLayoutForDpi(dpi);
            dialog.PerformLayout();
            Pump(30);
            CheckCustomLayout(check, dialog, dpi);
        }

        dialog.Close();
    }

    private static void CheckMainLayout(Action<string, bool, string> check, MainForm form, int dpi)
    {
        string prefix = $"{dpi} DPI popup";
        Rectangle status = BoundsOn(form, form.StatusCard);
        Rectangle grid = BoundsOn(form, form.DurationGrid);
        Rectangle drinkGrid = BoundsOn(form, form.DrinkGrid);
        Rectangle custom = BoundsOn(form, form.CustomButton);
        Rectangle end = BoundsOn(form, form.EndButton);
        Rectangle keep = BoundsOn(form, form.KeepDisplayOn);
        Rectangle allow = BoundsOn(form, form.AllowDisplayOff);
        Rectangle hint = BoundsOn(form, form.DisplayHint);
        Rectangle start = BoundsOn(form, form.StartWithWindowsBox);
        Rectangle statusIcon = BoundsOn(form, form.StatusIcon);
        Rectangle statusValue = BoundsOn(form, form.StatusValue);
        Rectangle remaining = BoundsOn(form, form.RemainingValue);

        CheckMargins(check, $"{prefix}: status card", form.ClientSize.Width, status);
        CheckMargins(check, $"{prefix}: duration grid", form.ClientSize.Width, grid);
        CheckMargins(check, $"{prefix}: drink style grid", form.ClientSize.Width, drinkGrid);
        CheckMargins(check, $"{prefix}: Custom", form.ClientSize.Width, custom);
        CheckMargins(check, $"{prefix}: End session", form.ClientSize.Width, end);

        check(
            $"{prefix}: status, grid, drink style, Custom, and End session share the same left edge",
            Nearly(status.Left, grid.Left) && Nearly(status.Left, drinkGrid.Left) && Nearly(status.Left, custom.Left) && Nearly(status.Left, end.Left),
            $"status={status.Left} grid={grid.Left} drink={drinkGrid.Left} custom={custom.Left} end={end.Left}");
        check(
            $"{prefix}: status, grid, drink style, Custom, and End session share the same right edge",
            Nearly(status.Right, grid.Right) && Nearly(status.Right, drinkGrid.Right) && Nearly(status.Right, custom.Right) && Nearly(status.Right, end.Right),
            $"status={status.Right} grid={grid.Right} drink={drinkGrid.Right} custom={custom.Right} end={end.Right}");

        var presetButtons = form.DurationButtons.Take(6).Select(button => BoundsOn(form, button)).ToArray();
        int firstWidth = presetButtons[0].Width;
        int firstHeight = presetButtons[0].Height;
        bool sameSize = presetButtons.All(bounds => Nearly(bounds.Width, firstWidth, 1) && Nearly(bounds.Height, firstHeight, 1));
        check(
            $"{prefix}: duration buttons have identical width and height",
            sameSize,
            string.Join(", ", presetButtons.Select(bounds => $"{bounds.Width}x{bounds.Height}")));
        check(
            $"{prefix}: duration columns align with the status card",
            Nearly(presetButtons[0].Left, status.Left) && Nearly(presetButtons[1].Right, status.Right),
            $"left={presetButtons[0].Left}/{status.Left} right={presetButtons[1].Right}/{status.Right}");
        check(
            $"{prefix}: Custom and End session match duration button height",
            Nearly(custom.Height, firstHeight, 1) && Nearly(end.Height, firstHeight, 1),
            $"button={firstHeight} custom={custom.Height} end={end.Height}");

        Rectangle[] siblings = [status, grid, custom, keep, allow, hint, drinkGrid, end, start];
        check(
            $"{prefix}: sibling controls do not overlap",
            !HasOverlap(siblings),
            DescribeOverlap(siblings));

        Rectangle[] cardItems = [statusIcon, statusValue, remaining];
        check(
            $"{prefix}: status icon and labels do not overlap",
            !HasOverlap(cardItems),
            DescribeOverlap(cardItems));
        check(
            $"{prefix}: status icon and labels stay inside the status card",
            status.Contains(statusIcon) && status.Contains(statusValue) && status.Contains(remaining),
            $"card={status} icon={statusIcon} status={statusValue} remaining={remaining}");
        check(
            $"{prefix}: status icon sits in front of status text and is centered",
            statusIcon.Right <= statusValue.Left
                && Nearly(statusIcon.Left - status.Left, status.Right - statusValue.Right, 3),
            $"card={status} icon={statusIcon} status={statusValue}");

        check(
            $"{prefix}: status label disables mnemonics so ampersands render literally",
            !form.StatusValue.UseMnemonic && !form.RemainingValue.UseMnemonic,
            $"statusUseMnemonic={form.StatusValue.UseMnemonic} remainingUseMnemonic={form.RemainingValue.UseMnemonic}");

        CheckFits(check, $"{prefix}: Idle/status text", form.StatusValue, form.StatusValue.Text);
        int availableMessageWidth = status.Width - statusIcon.Width - (statusValue.Left - statusIcon.Right) - 20;
        foreach (string message in StatusMessages.All)
        {
            Size measured = MeasureRenderedLabel(message, form.StatusValue.Font);
            check(
                $"{prefix}: status card fits icon + '{message}'",
                availableMessageWidth >= measured.Width && form.StatusValue.Height >= measured.Height + 2,
                $"availW={availableMessageWidth} textW={measured.Width} h={form.StatusValue.Height} textH={measured.Height}");
        }

        CheckFits(check, $"{prefix}: remaining text", form.RemainingValue, "No session running");
        CheckFits(check, $"{prefix}: remaining session text", form.RemainingValue, "Until you end the session");
        CheckFits(check, $"{prefix}: display hint", form.DisplayHint, form.DisplayHint.Text);
        CheckControlHeight(check, $"{prefix}: Keep the display on", form.KeepDisplayOn, MeasureRadio(form.KeepDisplayOn));
        CheckControlHeight(check, $"{prefix}: Allow the display to turn off", form.AllowDisplayOff, MeasureRadio(form.AllowDisplayOff));
        CheckControlHeight(check, $"{prefix}: Run on Startup", form.StartWithWindowsBox, MeasureCheck(form.StartWithWindowsBox));
        CheckControlHeight(check, $"{prefix}: End session", form.EndButton, MeasureText(form.EndButton.Text, form.EndButton.Font).Height + 8);
        CheckControlHeight(check, $"{prefix}: Custom", form.CustomButton, MeasureText(form.CustomButton.Text, form.CustomButton.Font).Height + 8);

        foreach (DarkButton button in form.DurationButtons.Take(6))
        {
            CheckControlHeight(check, $"{prefix}: {button.Text}", button, MeasureText(button.Text, button.Font).Height + 8);
            check(
                $"{prefix}: {button.Text} text fits the button width",
                button.Width >= MeasureText(button.Text, button.Font).Width + 8,
                $"width={button.Width} text={MeasureText(button.Text, button.Font).Width}");
        }

        foreach (DarkButton button in form.DrinkButtons)
        {
            CheckControlHeight(check, $"{prefix}: drink {button.Text}", button, MeasureText(button.Text, button.Font).Height + 6);
            check(
                $"{prefix}: drink {button.Text} text fits the button width",
                button.Width >= MeasureText(button.Text, button.Font).Width + 6,
                $"width={button.Width} text={MeasureText(button.Text, button.Font).Width}");
        }

        check(
            $"{prefix}: remaining label is tall enough for descenders",
            form.RemainingValue.Height >= MeasureText("No session running", form.RemainingValue.Font).Height + 2,
            $"height={form.RemainingValue.Height} text={MeasureText("No session running", form.RemainingValue.Font).Height}");
    }

    private static void CheckCustomLayout(Action<string, bool, string> check, CustomDurationForm dialog, int dpi)
    {
        string prefix = $"{dpi} DPI custom dialog";
        Rectangle hours = BoundsOn(dialog, dialog.HoursBox);
        Rectangle minutes = BoundsOn(dialog, dialog.MinutesBox);
        Rectangle start = BoundsOn(dialog, dialog.StartButton);
        Rectangle cancel = BoundsOn(dialog, dialog.CancelActionButton);

        check(
            $"{prefix}: hour and minute fields have the same size",
            Nearly(hours.Width, minutes.Width, 1) && Nearly(hours.Height, minutes.Height, 1),
            $"hours={hours.Width}x{hours.Height} minutes={minutes.Width}x{minutes.Height}");
        check(
            $"{prefix}: Start and Cancel have the same size",
            Nearly(start.Width, cancel.Width, 1) && Nearly(start.Height, cancel.Height, 1),
            $"start={start.Width}x{start.Height} cancel={cancel.Width}x{cancel.Height}");
        check(
            $"{prefix}: fields and buttons share the same outer edges",
            Nearly(hours.Left, start.Left) && Nearly(minutes.Right, cancel.Right),
            $"hoursLeft={hours.Left} startLeft={start.Left} minutesRight={minutes.Right} cancelRight={cancel.Right}");
        check(
            $"{prefix}: left and right margins match",
            Nearly(hours.Left, dialog.ClientSize.Width - minutes.Right, 2),
            $"left={hours.Left} right={dialog.ClientSize.Width - minutes.Right}");
        check(
            $"{prefix}: custom dialog controls do not overlap",
            !HasOverlap([hours, minutes, start, cancel]),
            DescribeOverlap([hours, minutes, start, cancel]));
        CheckControlHeight(check, $"{prefix}: Start", dialog.StartButton, MeasureText("Start", dialog.StartButton.Font).Height + 8);
        CheckControlHeight(check, $"{prefix}: Cancel", dialog.CancelActionButton, MeasureText("Cancel", dialog.CancelActionButton.Font).Height + 8);
    }

    private static void CheckMargins(Action<string, bool, string> check, string name, int clientWidth, Rectangle bounds)
    {
        int left = bounds.Left;
        int right = clientWidth - bounds.Right;
        check(
            $"{name} has equal left and right margins",
            Nearly(left, right, 2) && left >= 0 && right >= 0,
            $"left={left} right={right} bounds={bounds} clientWidth={clientWidth}");
    }

    private static void CheckFits(Action<string, bool, string> check, string name, Control control, string text)
    {
        Size measured = control is Label
            ? MeasureRenderedLabel(text, control.Font)
            : MeasureText(text, control.Font);
        check(
            $"{name} is tall enough for its text",
            control.Height >= measured.Height + 2,
            $"height={control.Height} text={measured.Height}");
        check(
            $"{name} is wide enough for its text",
            control.Width >= measured.Width,
            $"width={control.Width} text={measured.Width}");
    }

    private static void CheckControlHeight(Action<string, bool, string> check, string name, Control control, int needed)
    {
        check(
            $"{name} is tall enough",
            control.Height >= needed,
            $"height={control.Height} needed={needed}");
    }

    private static Rectangle BoundsOn(Control root, Control control)
    {
        return root.RectangleToClient(control.Parent!.RectangleToScreen(control.Bounds));
    }

    private static bool HasOverlap(IReadOnlyList<Rectangle> bounds)
    {
        for (int i = 0; i < bounds.Count; i++)
        {
            for (int j = i + 1; j < bounds.Count; j++)
            {
                if (bounds[i].IntersectsWith(bounds[j]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string DescribeOverlap(IReadOnlyList<Rectangle> bounds)
    {
        for (int i = 0; i < bounds.Count; i++)
        {
            for (int j = i + 1; j < bounds.Count; j++)
            {
                if (bounds[i].IntersectsWith(bounds[j]))
                {
                    return $"{bounds[i]} overlaps {bounds[j]}";
                }
            }
        }

        return "no overlap";
    }

    private static bool Nearly(int left, int right, int tolerance = 2) => Math.Abs(left - right) <= tolerance;

    private static Size MeasureText(string text, Font font)
    {
        return TextRenderer.MeasureText(
            text,
            font,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    private static Size MeasureRenderedLabel(string text, Font font)
    {
        return TextRenderer.MeasureText(
            text,
            font,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    private static int MeasureRadio(RadioButton radio)
    {
        Size text = MeasureText(radio.Text, radio.Font);
        int glyph = Math.Max(16, text.Height);
        return Math.Max(text.Height, glyph) + 4;
    }

    private static int MeasureCheck(CheckBox check)
    {
        Size text = MeasureText(check.Text, check.Font);
        int glyph = Math.Max(16, text.Height);
        return Math.Max(text.Height, glyph) + 4;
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
