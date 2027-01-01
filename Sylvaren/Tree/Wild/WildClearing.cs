using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

static class WildClearing
{
    const int ColumnsAround = 46;
    const int Below = 14, Above = 50;

    public static void Cut(IWorldGenBlockAccessor land, BlockPos foot, int height, int seed)
    {
        var wood = new HashSet<Spot>();
        var leaves = new HashSet<Spot>();
        var vines = new HashSet<Spot>();
        var at = foot.Copy();
        for (int y = -Below; y <= Above; y++)
            for (int x = -ColumnsAround; x <= ColumnsAround; x++)
                for (int z = -ColumnsAround; z <= ColumnsAround; z++)
                {
                    var block = land.GetBlock(at.Set(foot.X + x, foot.Y + y, foot.Z + z));
                    if (block.Id == 0 || block.Code.Domain != "game") continue;
                    if (block.BlockMaterial == EnumBlockMaterial.Wood && Land.SiteOf(block) == Site.Natural) wood.Add((x, y, z));
                    else if (block.BlockMaterial == EnumBlockMaterial.Leaves && block.Variant["type"] != "placed") leaves.Add((x, y, z));
                    else if (block.FirstCodePart().StartsWith("wildvine")) vines.Add((x, y, z));
                }

        var gone = new HashSet<Spot>();
        var bearers = Room.NearestBearers(wood, leaves.Contains);
        var crowns = bearers.Where(leaf => leaf.Key != leaf.Value).ToLookup(leaf => leaf.Value, leaf => leaf.Key);
        foreach (var tree in Pieces(wood))
            if (!Glade.HasRoomFor(seed, height, tree, tree.SelectMany(log => crowns[log]))) gone.UnionWith(tree);
        gone.UnionWith(leaves.Where(leaf => bearers.TryGetValue(leaf, out var log) ? gone.Contains(log) : Glade.IsOpen(seed, height, leaf.X, leaf.Z) || Glade.IsUnderCrown(height, leaf.X, leaf.Z)).ToList());
        var loose = leaves.Where(leaf => !bearers.ContainsKey(leaf) && !gone.Contains(leaf)).ToHashSet();
        foreach (var tuft in Pieces(loose))
            if (!tuft.Any(IsHeld)) gone.UnionWith(tuft);
        foreach (var vine in vines.OrderByDescending(vine => vine.Y))
            if (!IsAtTheEdge(vine) && !Cell.Around(vine).Any(near => near.Y >= vine.Y && (near.Y > vine.Y || !vines.Contains(near)) && Stands(near))) gone.Add(vine);
        foreach (var (x, y, z) in gone)
        {
            land.SetBlock(0, At((x, y, z)));
            // a stick or a mushroom that lay there
            if (!IsForest((x, y + 1, z)) && Land.SiteOf(land.GetBlock(At((x, y + 1, z)))) == Site.Free) land.SetBlock(0, at);
        }

        BlockPos At(Spot cell) => at.Set(foot.X + cell.X, foot.Y + cell.Y, foot.Z + cell.Z);

        bool IsForest(Spot cell) => wood.Contains(cell) || leaves.Contains(cell) || vines.Contains(cell);

        bool Stands(Spot cell) => IsForest(cell) ? !gone.Contains(cell) : Land.SiteOf(land.GetBlock(At(cell))) != Site.Free;

        bool IsHeld(Spot leaf) => IsAtTheEdge(leaf)
            || Near(leaf).Any(near => (wood.Contains(near) || leaves.Contains(near)) && !loose.Contains(near) && !gone.Contains(near))
            || Cell.Around(leaf).Any(side => !IsForest(side) && Stands(side));
    }

    static bool IsAtTheEdge(Spot cell) => Math.Abs(cell.X) == ColumnsAround || Math.Abs(cell.Z) == ColumnsAround || cell.Y == Above || cell.Y == -Below;

    static IEnumerable<Spot> Near(Spot cell) => Enumerable.Range(0, 27).Select(side => (cell.X + side % 3 - 1, cell.Y + side / 3 % 3 - 1, cell.Z + side / 9 - 1));

    static IEnumerable<HashSet<Spot>> Pieces(HashSet<Spot> wood)
    {
        var left = new HashSet<Spot>(wood);
        while (left.Count > 0)
        {
            var piece = new HashSet<Spot> { left.First() };
            var next = new Queue<Spot>(piece);
            left.ExceptWith(piece);
            while (next.TryDequeue(out var log))
                foreach (var near in Near(log))
                    if (left.Remove(near) && piece.Add(near)) next.Enqueue(near);
            yield return piece;
        }
    }
}
