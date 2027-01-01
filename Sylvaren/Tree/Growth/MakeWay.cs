using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// beasts, stands and boats would stay shut in the trunk; players are waited for
static class MakeWay
{
    const int Reach = 16;

    public static void Around(IWorldAccessor world, BlockPos foot, Shape shape)
    {
        var trunk = shape.Trunk.Concat(shape.Heart).Where(step => step.Block != 0).Select(step => (foot.X + step.At.X, foot.Y + step.At.Y, foot.Z + step.At.Z)).ToHashSet();
        var at = foot.Copy();
        foreach (var entity in world.GetEntitiesAround(foot.ToVec3d(), Reach, Reach, entity => entity is not (EntityPlayer or EntityItem)))
        {
            var body = CellsOf(entity);
            if (body.Any(trunk.Contains) && Aside.NearestMove(body, cell => !trunk.Contains(cell) && !IsHard(cell), cell => IsHard(cell) || BlockAt(cell).IsLiquid()) is { } move)
                entity.TeleportTo(entity.Pos.XYZ.Add(move.X, move.Y, move.Z));
        }

        Block BlockAt(Spot cell) => world.BlockAccessor.GetBlock(at.Set(cell.X, cell.Y, cell.Z));

        bool IsHard(Spot cell) => BlockAt(cell).GetCollisionBoxes(world.BlockAccessor, at) is { Length: > 0 };
    }

    static List<Spot> CellsOf(Entity entity)
    {
        var (pos, box) = (entity.Pos, entity.CollisionBox);
        return [.. from x in Between(pos.X + box.X1, pos.X + box.X2)
                   from y in Between(pos.Y + box.Y1, pos.Y + box.Y2)
                   from z in Between(pos.Z + box.Z1, pos.Z + box.Z2)
                   select (x, y, z)];
    }

    static IEnumerable<int> Between(double low, double high)
    {
        const double Skin = 0.01;
        int first = (int)Math.Floor(low + Skin);
        return Enumerable.Range(first, Math.Max(1, (int)Math.Floor(high - Skin) - first + 1));
    }
}
