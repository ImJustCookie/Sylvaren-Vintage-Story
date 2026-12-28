using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// the magic a tree holds: runes in its bark let its garden fill it
public static class Reserve
{
    // counted as places, however many more there are
    const int Useful = 4;

    // to fill it with every rune lit, and with none
    const double Days = 10, BareDays = 108;

    // what of a tree a full reserve grows back
    const double Healed = 0.25;

    public const double Planted = 0.25;

    // Enough: the points a family needs to do all it can for a tree of that size
    static readonly (int Height, double Most, int Places, int Enough)[] sizes = [(10, 100, 1, 15), (18, 200, 2, 15), (28, 400, 3, 40), (40, 800, 4, 70), (54, 1500, 4, 100), (70, 2500, 5, 100)];

    static readonly Dictionary<string, Family> families = new() { ["silva"] = Family.Trees, ["daelen"] = Family.Plants, ["avaen"] = Family.Water, ["eli"] = Family.Animals };

    public static double Most(int height) => SizeOf(height).Most;

    public static int Places(int height) => SizeOf(height).Places;

    // null when that rune does nothing for a tree
    public static Family? FamilyOf(string? rune) => rune != null && families.TryGetValue(rune, out var family) ? family : null;

    public static string RuneOf(Family family) => families.First(rune => rune.Value == family).Key;

    // 0 when the family is missing, 1 when it could not do more for a tree of that size
    public static double Level(int points, int height) => Math.Min(1, (double)points / SizeOf(height).Enough);

    // the same rune twice is worth one
    public static double Share(IEnumerable<Family> lit, Func<Family, int> points, int height) =>
        Math.Min(1, lit.Distinct().Sum(family => Level(points(family), height)) / Math.Min(Useful, Places(height)));

    public static double After(double now, double days, double share, int height) =>
        Math.Clamp(now + days * PerDay(share, height), 0, Most(height));

    public static double PerDay(double share, int height) => Most(height) * (1 / BareDays + share * (1 / Days - 1 / BareDays));

    // of a tree of that many blocks
    public static double CostOf(int height, int size) => Most(height) / Math.Max(1, size * Healed);

    static (int Height, double Most, int Places, int Enough) SizeOf(int height) => sizes.LastOrDefault(size => size.Height <= height, sizes[0]);
}
