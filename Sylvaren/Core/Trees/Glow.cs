using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// the few leaves that light the others: a leaf left in the dark turns blue at night
public sealed class Glow
{
    public const int Level = 14, Dimmest = 3;

    readonly Wood wood;
    readonly Leaves leaves;
    readonly HashSet<(int X, int Y, int Z)> blocks = [];
    readonly Dictionary<(int X, int Y, int Z), int> light = [];

    public Glow(Wood wood, Leaves leaves)
    {
        this.wood = wood;
        this.leaves = leaves;
        foreach (var (at, grown) in wood.Tips)
            if (grown > 0.4f) UnderTuft(Cell.Of(at));
        DarkCorners();
    }

    public IReadOnlySet<(int X, int Y, int Z)> Blocks => blocks;

    public int LightAt((int X, int Y, int Z) cell) => light.GetValueOrDefault(cell);

    // low, so the light falls on the wood
    void UnderTuft((int X, int Y, int Z) tip)
    {
        for (int y = tip.Y - 4; y <= tip.Y + 2; y++)
        {
            var leaf = (tip.X, y, tip.Z);
            if (!leaves.Blocks.Contains(leaf) || blocks.Contains(leaf)) continue;
            LightUp(leaf);
            return;
        }
    }

    void DarkCorners()
    {
        foreach (var leaf in leaves.Blocks.OrderBy(leaf => (leaf.Y, leaf.X, leaf.Z)))
            if (LightAt(leaf) < Dimmest) LightUp(leaf);
    }

    void LightUp((int X, int Y, int Z) leaf)
    {
        blocks.Add(leaf);
        light[leaf] = Level;
        var next = new Queue<(int X, int Y, int Z)>([leaf]);
        while (next.TryDequeue(out var cell))
        {
            int left = light[cell] - Loss(cell);
            foreach (var near in Cell.Around(cell))
            {
                if (LightAt(near) >= left) continue;
                light[near] = left;
                next.Enqueue(near);
            }
        }
    }

    // as in the game: leaves dim it more than air, logs stop it
    int Loss((int X, int Y, int Z) cell) =>
        wood.Logs.Contains(cell) ? Level : leaves.Blocks.Contains(cell) || wood.Twigs.Contains(cell) ? 2 : 1;
}
