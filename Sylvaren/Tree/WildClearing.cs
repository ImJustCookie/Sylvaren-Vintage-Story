using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// the game's own trees keep away from a wild aethorn
static class WildClearing
{
    // the columns around, no further
    const int Widest = 46;
    const int Margin = 6, Below = 14, Above = 50;

    public static void Cut(IWorldGenBlockAccessor land, BlockPos foot, int height)
    {
        int radius = Math.Min(Widest, height * 3 / 5 + Margin);
        var wood = new HashSet<Spot>();
        var leaves = new HashSet<Spot>();
        var at = foot.Copy();
        for (int y = -Below; y <= Above; y++)
            for (int x = -Widest; x <= Widest; x++)
                for (int z = -Widest; z <= Widest; z++)
                {
                    var block = land.GetBlock(at.Set(foot.X + x, foot.Y + y, foot.Z + z));
                    if (block.Id == 0 || block.Code.Domain != "game") continue;
                    if (block.BlockMaterial == EnumBlockMaterial.Wood && Land.SiteOf(block) == Site.Natural) wood.Add((x, y, z));
                    else if (block.BlockMaterial == EnumBlockMaterial.Leaves && block.Variant["type"] != "placed" || block.FirstCodePart().StartsWith("wildvine")) leaves.Add((x, y, z));
                }

        var gone = new HashSet<Spot>();
        foreach (var tree in Pieces(wood))
            if (tree.Any(log => IsNear(log, radius))) gone.UnionWith(tree);
        // its leaves go with it, those of the trees left stay
        var bearers = Room.NearestBearers(wood, leaves.Contains);
        gone.UnionWith(leaves.Where(leaf => bearers.TryGetValue(leaf, out var log) ? gone.Contains(log) : IsNear(leaf, radius)).ToList());
        foreach (var (x, y, z) in gone) land.SetBlock(0, at.Set(foot.X + x, foot.Y + y, foot.Z + z));
    }

    static bool IsNear(Spot at, int radius) => at.X * at.X + at.Z * at.Z <= radius * radius;

    static IEnumerable<HashSet<Spot>> Pieces(HashSet<Spot> wood)
    {
        var left = new HashSet<Spot>(wood);
        while (left.Count > 0)
        {
            var piece = new HashSet<Spot> { left.First() };
            var next = new Queue<Spot>(piece);
            left.ExceptWith(piece);
            while (next.TryDequeue(out var log))
                for (int side = 0; side < 27; side++)
                {
                    var near = (log.X + side % 3 - 1, log.Y + side / 3 % 3 - 1, log.Z + side / 9 - 1);
                    if (left.Remove(near) && piece.Add(near)) next.Enqueue(near);
                }
            yield return piece;
        }
    }
}
