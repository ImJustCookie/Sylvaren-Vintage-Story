namespace Sylvaren.Core.Trees;

public static class Reserve
{
    const double DaysToFillAllLit = 10, DaysToFillUnlit = 108;

    const double TreeHealedByFullReserve = 0.25;

    const int DaysToHealWhole = 50, LeastHealedInADay = 40;

    public const double ShareWhenPlanted = 0.25;

    static readonly (int Height, double Most, int Enough)[] sizes = [(10, 100, 15), (18, 200, 15), (28, 400, 40), (40, 800, 70), (54, 1500, 100), (70, 2500, 100)];

    static readonly Dictionary<string, Family> families = new() { ["silva"] = Family.Trees, ["daelen"] = Family.Plants, ["avaen"] = Family.Water, ["eli"] = Family.Animals };

    public static double Most(int height) => SizeOf(height).Most;

    public static Family? FamilyOf(string? rune) => rune != null && families.TryGetValue(rune, out var family) ? family : null;

    public static double Level(int points, int height) => Math.Min(1, (double)points / SizeOf(height).Enough);

    public static double LitShare(IEnumerable<Family> lit, Func<Family, int> points, int height) =>
        lit.Distinct().Sum(family => Level(points(family), height)) / families.Count;

    public static double MagicAfter(double now, double days, double share, int height) =>
        Math.Clamp(now + days * PerDay(share, height), 0, Most(height));

    public static double PerDay(double share, int height) => Most(height) * (1 / DaysToFillUnlit + share * (1 / DaysToFillAllLit - 1 / DaysToFillUnlit));

    public static double CostPerBlock(int height, int size) => Most(height) / Math.Max(1, size * TreeHealedByFullReserve);

    public static int HealableIn(double days, int size) => Math.Max(LeastHealedInADay, size / DaysToHealWhole) * (int)Math.Clamp(days, 1, DaysToHealWhole);

    public static (int Healed, double MagicLeft) Heal(double magic, int blocks, int height, int size)
    {
        double cost = CostPerBlock(height, size);
        int healed = Math.Min(blocks, (int)(magic / cost));
        return (healed, magic - healed * cost);
    }

    static (int Height, double Most, int Enough) SizeOf(int height) => sizes.LastOrDefault(size => size.Height <= height, sizes[0]);
}
