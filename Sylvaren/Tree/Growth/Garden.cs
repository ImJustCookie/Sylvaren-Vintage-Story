using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Sylvaren.Tree;

static class Garden
{
    const int Below = 8, Above = 24;
    const string TrailKey = "sylvaren:trail";

    public static Grove Around(IWorldAccessor world, BlockPos foot, int height)
    {
        int reach = Grove.Reach(height);
        var living = new Dictionary<(Life, string), int>();
        var known = new Dictionary<int, (Life, string)?>();
        var pond = new HashSet<(int, int)>();
        world.BlockAccessor.WalkBlocks(foot.AddCopy(-reach, -Below, -reach), foot.AddCopy(reach, Above, reach), (block, x, y, z) =>
        {
            if (block.Id == 0 || !IsNear(foot, reach, x, z)) return;
            if (block.LiquidCode == "water" || block.Code.Path == "lakeice") pond.Add((x, z));
            else if (block is BlockFruitTreeFoliage) Add(FruitTree(world, new BlockPos(x, y, z, foot.dimension)));
            else
            {
                if (!known.TryGetValue(block.Id, out var life)) known[block.Id] = life = LifeOf(block);
                Add(life);
            }
        });
        if (pond.Count > 0) living[(Life.Water, "water")] = pond.Count;
        double day = world.Calendar.TotalDays;
        foreach (var animal in Animals(world, foot, reach))
            if (TrailOf(animal).IsFree(day)) Add((Life.Animal, animal.Code.FirstCodePart()));
        return new(living);

        void Add((Life, string)? life)
        {
            if (life is { } some) living[some] = living.GetValueOrDefault(some) + 1;
        }
    }

    public static void Watch(IWorldAccessor world, BlockPos foot, int height)
    {
        foreach (var animal in Animals(world, foot, Grove.Reach(height)))
        {
            var trail = TrailOf(animal).MovedTo(animal.Pos.X, animal.Pos.Z, world.Calendar.TotalDays);
            var kept = animal.Attributes.GetOrAddTreeAttribute(TrailKey);
            kept.SetDouble("x", trail.X);
            kept.SetDouble("z", trail.Z);
            kept.SetDouble("roamed", trail.Roamed);
        }
    }

    static Trail TrailOf(Entity animal) => animal.Attributes.GetTreeAttribute(TrailKey) is { } kept
        ? new(kept.GetDouble("x"), kept.GetDouble("z"), kept.GetDouble("roamed"))
        : new(animal.Pos.X, animal.Pos.Z);

    static Entity[] Animals(IWorldAccessor world, BlockPos foot, int reach)
    {
        world.Api.EntityTagRegistry.TryCreateTagSet(out var animals, "animal");
        return world.GetEntitiesAround(foot.ToVec3d(), reach, Above,
            entity => entity.Alive && entity.Tags.Overlaps(animals) && IsNear(foot, reach, (int)entity.Pos.X, (int)entity.Pos.Z));
    }

    static bool IsNear(BlockPos foot, int reach, int x, int z) => (x - foot.X) * (x - foot.X) + (z - foot.Z) * (z - foot.Z) <= reach * reach;

    public static (Life, string)? LifeOf(Block block)
    {
        if (block.Code.Domain == "sylvaren") return null;
        string first = block.FirstCodePart(), second = block.FirstCodePart(1) ?? first;
        if (block.BlockMaterial == EnumBlockMaterial.Leaves)
            return block.Variant["type"]?.StartsWith("grown") == true ? (Life.Tree, block.Variant["wood"] ?? block.Variant["color"] ?? first) : null;
        if (block is BlockCrop) return (Life.Crop, second);
        return first switch
        {
            "fruitingbush" => (Life.Berry, block.Variant["type"]),
            "mushroom" or "fern" or "tallfern" or "herb" => (Life.WildPlant, second),
            "tallplant" or "aquatic" or "aquaticplant" or "waterlily" => (Life.WaterPlant, second),
            "seaweed" => (Life.WaterPlant, first),
            _ when block.BlockMaterial is EnumBlockMaterial.Plant or EnumBlockMaterial.Snow && block.Attributes?.IsTrue("beeFeed") == true => (Life.Flower, first == "flower" ? second : first),
            _ => null,
        };
    }

    // cacti and pumpkin vines feed bees too
    public static bool IsFlower(Block block) => block.BlockMaterial is EnumBlockMaterial.Plant or EnumBlockMaterial.Snow && block.EntityClass == null
        && LifeOf(block) is (Life.Flower, _) && (block is BlockPlant || block.FirstCodePart().EndsWith("flower", StringComparison.Ordinal));

    static (Life, string)? FruitTree(IWorldAccessor world, BlockPos at) =>
        world.BlockAccessor.GetBlockEntity(at) is BlockEntityFruitTreePart { TreeType: { } type, FoliageState: not EnumFoliageState.Dead } ? (Life.FruitTree, type) : null;
}
