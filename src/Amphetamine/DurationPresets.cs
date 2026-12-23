namespace Amphetamine;

internal static class DurationPresets
{
    public static readonly (string Label, TimeSpan? Duration)[] All =
    [
        ("Indefinitely", null),
        ("2 hours", TimeSpan.FromHours(2)),
        ("1 hour", TimeSpan.FromHours(1)),
        ("45 minutes", TimeSpan.FromMinutes(45)),
        ("30 minutes", TimeSpan.FromMinutes(30)),
        ("15 minutes", TimeSpan.FromMinutes(15))
    ];

    public static string FormatRemaining(TimeSpan remaining)
    {
        if (remaining < TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
        }

        if (remaining.TotalHours >= 1)
        {
            int totalHours = (int)remaining.TotalHours;
            return $"{totalHours}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
        }

        return $"{remaining.Minutes:D2}:{remaining.Seconds:D2}";
    }
}
