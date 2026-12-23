namespace Amphetamine;

internal enum DrinkStyle
{
    Mix,
    Coffee,
    EnergyDrink,
    Tea
}

internal static class StatusMessages
{
    public static readonly string[] Coffee =
    [
        "Fully caffeinated",
        "Running on espresso",
        "Double shot active",
        "Freshly brewed & awake",
        "Wired on cold brew"
    ];

    public static readonly string[] EnergyDrink =
    [
        "Cracked a fresh can",
        "Running on pure voltage",
        "Overclocked on caffeine",
        "Energy drink mode",
        "Zero sleep, max boost"
    ];

    public static readonly string[] Tea =
    [
        "Powered by matcha",
        "Steeping & staying sharp",
        "Calmly caffeinated",
        "Sipping strong tea",
        "Zen & wide awake"
    ];

    public static readonly string[] All = [.. Coffee, .. EnergyDrink, .. Tea];

    public static readonly (DrinkStyle Style, string ShortLabel, string MenuLabel)[] Styles =
    [
        (DrinkStyle.Mix, "Mix", "Mix (all)"),
        (DrinkStyle.Coffee, "Coffee", "Coffee"),
        (DrinkStyle.EnergyDrink, "Energy", "Energy drinks"),
        (DrinkStyle.Tea, "Tea", "Tea")
    ];

    public static IReadOnlyList<string> ForStyle(DrinkStyle style) => style switch
    {
        DrinkStyle.Coffee => Coffee,
        DrinkStyle.EnergyDrink => EnergyDrink,
        DrinkStyle.Tea => Tea,
        _ => All
    };

    public static (string Message, DrinkStyle Category) PickRandomWithCategory(DrinkStyle style, string? previous = null)
    {
        if (style != DrinkStyle.Mix)
        {
            return (PickFromPool(ForStyle(style), previous), style);
        }

        (string Message, DrinkStyle Category)[] mixed =
        [
            .. Coffee.Select(m => (m, DrinkStyle.Coffee)),
            .. EnergyDrink.Select(m => (m, DrinkStyle.EnergyDrink)),
            .. Tea.Select(m => (m, DrinkStyle.Tea))
        ];

        (string Message, DrinkStyle Category) chosen;
        int attempts = 0;
        do
        {
            chosen = mixed[Random.Shared.Next(mixed.Length)];
            attempts++;
        }
        while (previous is not null && string.Equals(chosen.Message, previous, StringComparison.Ordinal) && attempts < 8);

        return chosen;
    }

    public static string PickRandom(DrinkStyle style, string? previous = null) =>
        PickRandomWithCategory(style, previous).Message;

    private static string PickFromPool(IReadOnlyList<string> pool, string? previous)
    {
        if (pool.Count == 1)
        {
            return pool[0];
        }

        string chosen;
        int attempts = 0;
        do
        {
            chosen = pool[Random.Shared.Next(pool.Count)];
            attempts++;
        }
        while (previous is not null && string.Equals(chosen, previous, StringComparison.Ordinal) && attempts < 8);

        return chosen;
    }
}
