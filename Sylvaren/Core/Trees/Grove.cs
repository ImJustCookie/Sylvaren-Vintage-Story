namespace Sylvaren.Core.Trees;

public enum Family
{
    Trees,
    Plants,
    Water,
    Animals,
}

public enum Life
{
    Tree,
    FruitTree,
    Flower,
    Crop,
    Berry,
    WildPlant,
    Water,
    WaterPlant,
    Animal,
}

public sealed class Grove(IReadOnlyDictionary<(Life Life, string Kind), int> living)
{
    public const int MostPoints = 100;

    const int FinePoints = 400;
    const double PaceOnBareLand = 0.35, PaceInFineGarden = 3;

    static readonly Dictionary<Life, (Family Family, int Points, int Enough, int Most)> worth = new()
    {
        [Life.Tree] = (Family.Trees, 25, 600, 100),
        [Life.FruitTree] = (Family.Trees, 25, 60, 50),
        [Life.Flower] = (Family.Plants, 10, 10, 40),
        [Life.Crop] = (Family.Plants, 10, 10, 40),
        [Life.Berry] = (Family.Plants, 10, 5, 40),
        [Life.WildPlant] = (Family.Plants, 10, 10, 40),
        [Life.Water] = (Family.Water, 50, 100, 50),
        [Life.WaterPlant] = (Family.Water, 15, 8, 50),
        [Life.Animal] = (Family.Animals, 25, 2, 100),
    };

    public int Richness => Enum.GetValues<Family>().Sum(Points);

    public double AgeingPace => PaceOnBareLand + (PaceInFineGarden - PaceOnBareLand) * Share(Richness, FinePoints);

    public int Points(Family family) => (int)Math.Min(MostPoints, worth.Where(entry => entry.Value.Family == family).Sum(entry => PointsOf(entry.Key)));

    public static int Reach(int height) => 12 + height * 3 / 5;

    double PointsOf(Life life)
    {
        var (_, points, enough, most) = worth[life];
        return Math.Min(most, living.Where(found => found.Key.Life == life).Sum(found => points * Share(found.Value, enough)));
    }

    static double Share(int count, int enough) => Math.Min(1, (double)count / enough);
}
