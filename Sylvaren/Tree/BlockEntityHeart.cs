using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// knows the tree it lives in
public class BlockEntityHeart : BlockEntity
{
    public int Seed { get; private set; }

    public int Height { get; private set; }

    public BlockPos? Foot { get; private set; }

    public BlockFacing Side { get; private set; } = BlockFacing.NORTH;

    public int Width { get; private set; } = 1;

    public float[] Tint { get; private set; } = [1, 1, 1];

    public IEnumerable<BlockPos> Blocks => ((BlockHeart)Block).PlaceAt((0, 0, 0)).Blocks.Select(part => Pos.AddCopy(part.X, part.Y, part.Z));

    // the heart any of its blocks belongs to
    public static BlockEntityHeart? At(IWorldAccessor world, BlockPos pos)
    {
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                    if (world.BlockAccessor.GetBlockEntity(pos.AddCopy(x, y, z)) is BlockEntityHeart heart && heart.Blocks.Contains(pos)) return heart;
        return null;
    }

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api.Side != EnumAppSide.Client) return;
        Side = BlockFacing.FromCode(Block.Variant["side"]);
        Width = ((BlockHeart)Block).PlaceAt((0, 0, 0)).Width;
        Tint = Block.Attributes["tints"][Block.Variant["color"]].AsArray<float>(Tint);
        Renderer?.Add(this);
    }

    public override void OnBlockUnloaded()
    {
        base.OnBlockUnloaded();
        Renderer?.Remove(this);
    }

    public override void OnBlockRemoved()
    {
        base.OnBlockRemoved();
        Renderer?.Remove(this);
    }

    HeartRenderer? Renderer => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<HeartRenderer>() : null;

    public void Begin(int seed, int height, BlockPos foot)
    {
        (Seed, Height, Foot) = (seed, height, foot.Copy());
        MarkDirty();
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetInt("seed", Seed);
        tree.SetInt("height", Height);
        if (Foot != null) tree.SetBlockPos("foot", Foot);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
    {
        base.FromTreeAttributes(tree, worldAccessForResolve);
        Seed = tree.GetInt("seed");
        Height = tree.GetInt("height");
        Foot = tree.GetBlockPos("foot");
    }
}
