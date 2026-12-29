namespace Sylvaren.Core.Trees;

public sealed class CrownLight
{
    public const int Level = 14, Dimmest = 3;

    readonly Wood wood;
    readonly Leaves leaves;
    readonly HashSet<Spot> blocks = [];
    readonly Dictionary<Spot, int> light = [];

    public CrownLight(Wood wood, Leaves leaves)
    {
        this.wood = wood;
        this.leaves = leaves;
        foreach (var (at, grown) in wood.Tips)
            if (grown > 0.4f) LightLowInTuft(Cell.Of(at));
        LightDarkCorners();
    }

    public IReadOnlySet<Spot> Blocks => blocks;

    public int LightAt(Spot cell) => light.GetValueOrDefault(cell);

    void LightLowInTuft(Spot tip)
    {
        for (int y = tip.Y - 4; y <= tip.Y + 2; y++)
        {
            var leaf = (tip.X, y, tip.Z);
            if (!leaves.Blocks.Contains(leaf) || blocks.Contains(leaf)) continue;
            LightUp(leaf);
            return;
        }
    }

    void LightDarkCorners()
    {
        foreach (var leaf in leaves.Blocks.OrderBy(leaf => (leaf.Y, leaf.X, leaf.Z)))
            if (LightAt(leaf) < Dimmest) LightUp(leaf);
    }

    void LightUp(Spot leaf)
    {
        blocks.Add(leaf);
        light[leaf] = Level;
        var next = new Queue<Spot>([leaf]);
        while (next.TryDequeue(out var cell))
        {
            int left = light[cell] - LostThrough(cell);
            foreach (var near in Cell.Around(cell))
            {
                if (LightAt(near) >= left) continue;
                light[near] = left;
                next.Enqueue(near);
            }
        }
    }

    int LostThrough(Spot cell) =>
        wood.Logs.Contains(cell) ? Level : leaves.Blocks.Contains(cell) || wood.Twigs.Contains(cell) ? 2 : 1;
}
