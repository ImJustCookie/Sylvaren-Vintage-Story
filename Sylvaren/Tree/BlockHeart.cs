using System;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace Sylvaren.Tree;

// a heart, or one of the blocks around it: they go together, whatever takes one
public class BlockHeart : Block
{
    const int ChopEvery = 12;

    internal static readonly string[] Sizes = ["small", "quad", "nine", "sixteen"];

    public static float[] TintOf(IWorldAccessor world, string color) =>
        world.GetBlock(new AssetLocation("sylvaren", $"aethornheart-{color}-small-north"))?.Attributes["tints"][color].AsArray<float>() ?? [1, 1, 1];

    internal HeartPlace PlaceAt((int X, int Y, int Z) at)
    {
        var side = BlockFacing.FromCode(Variant["side"]).Normali;
        return new(at, (side.X, side.Y, side.Z), Array.IndexOf(Sizes, Variant["size"]) + 1);
    }

    // slow and loud
    public override float OnGettingBroken(IPlayer player, BlockSelection blockSel, ItemSlot itemslot, float remainingResistance, float dt, int counter)
    {
        if (counter % ChopEvery == 0) api.World.PlaySoundAt(new AssetLocation($"game:sounds/block/chop{1 + counter / ChopEvery % 3}"), blockSel.Position.X + 0.5, blockSel.Position.Y + 0.5, blockSel.Position.Z + 0.5, null, true, 48);
        return base.OnGettingBroken(player, blockSel, itemslot, remainingResistance, dt, counter);
    }

    // its bark goes on from the logs around: the trunk comes first in its shapes, six faces
    public override void OnJsonTesselation(ref MeshData sourceMesh, ref int[] lightRgbsByCorner, BlockPos pos, Block[] chunkExtBlocks, int extIndex3d)
    {
        if (Variant["size"] == null || api is not ICoreClientAPI capi || api.World.GetBlock(new AssetLocation("sylvaren", "aethornheartpart"))?.FastTextureVariants is not { } bark) return;
        var own = capi.BlockTextureAtlas.GetPosition(this, "bark");
        var mesh = sourceMesh.Clone();
        for (int face = 0; face < 6; face++)
        {
            int first = face * 4;
            // not the cracks of a heart being broken
            if (mesh.Uv[first * 2] < own.x1 || mesh.Uv[first * 2] > own.x2 || mesh.Uv[first * 2 + 1] < own.y1 || mesh.Uv[first * 2 + 1] > own.y2) return;
            int side = SideOf(mesh, first).Index;
            if (bark[side] is not { } tiles) return;
            var tile = capi.BlockTextureAtlas.Positions[tiles[GameMath.Mod(BakedCompositeTexture.GetTiledTexturesSelector(tiles, side, pos.X, pos.Y, pos.Z), tiles.Length)].TextureSubId];
            for (int i = first * 2; i < first * 2 + 8; i += 2)
            {
                mesh.Uv[i] = tile.x1 + (mesh.Uv[i] - own.x1) / (own.x2 - own.x1) * (tile.x2 - tile.x1);
                mesh.Uv[i + 1] = tile.y1 + (mesh.Uv[i + 1] - own.y1) / (own.y2 - own.y1) * (tile.y2 - tile.y1);
            }
            mesh.TextureIndices[face] = mesh.getTextureIndex(tile.atlasTextureId);
        }
        sourceMesh = mesh;
    }

    static BlockFacing SideOf(MeshData mesh, int first)
    {
        var middle = new Vec3f();
        for (int i = first; i < first + 4; i++) middle.Add(mesh.xyz[i * 3] / 4 - 0.125f, mesh.xyz[i * 3 + 1] / 4 - 0.125f, mesh.xyz[i * 3 + 2] / 4 - 0.125f);
        return BlockFacing.FromVector(middle.X, middle.Y, middle.Z);
    }

    public override void OnBlockRemoved(IWorldAccessor world, BlockPos pos)
    {
        var whole = world.Side == EnumAppSide.Server ? BlockEntityHeart.At(world, pos)?.Blocks.ToList() : null;
        base.OnBlockRemoved(world, pos);
        foreach (var part in whole ?? [])
            if (world.BlockAccessor.GetBlock(part) is BlockHeart) world.BlockAccessor.SetBlock(0, part);
    }

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel) =>
        PalmCut.Start(byPlayer, blockSel) || base.OnBlockInteractStart(world, byPlayer, blockSel);

    public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel) => PalmCut.Step(secondsUsed, byPlayer, blockSel);

    public override void OnBlockInteractStop(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel) => PalmCut.Stop(secondsUsed, byPlayer, blockSel);

    public override bool OnBlockInteractCancel(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, EnumItemUseCancelReason cancelReason)
    {
        PalmCut.LetGo(byPlayer);
        return true;
    }

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
    {
        var help = base.GetPlacedBlockInteractionHelp(world, selection, forPlayer);
        if (Bonds.Of(forPlayer.Entity) != null || BlockEntityHeart.At(world, selection.Position) is not { Name.IsEmpty: true } heart || selection.Face != heart.Side) return help;
        var knives = ObjectCacheUtil.GetOrCreate(world.Api, "sylvaren:knives", () => world.Items.Where(item => item.Tool == EnumTool.Knife).Select(item => new ItemStack(item)).ToArray());
        return help.Append(new WorldInteraction { ActionLangCode = "sylvaren:blockhelp-bond", MouseButton = EnumMouseButton.Right, Itemstacks = knives });
    }
}
