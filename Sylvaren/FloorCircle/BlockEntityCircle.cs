using System;
using Sylvaren.Core.Circles;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Sylvaren.FloorCircle;

public class BlockEntityCircle : BlockEntity
{
    CircleOutline? outline;

    public Circle Circle { get; private set; } = new();

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api is not ICoreClientAPI capi) return;
        outline = new CircleOutline(capi, Pos);
        outline.Update(Circle);
    }

    public bool Sketch(double x, double z, bool paint)
    {
        int vx = (int)Math.Floor((x - Pos.X + 1) * 16), vz = (int)Math.Floor((z - Pos.Z + 1) * 16);
        if (!(paint ? Circle.Paint(vx, vz) : Circle.RubOut(vx, vz))) return false;
        MarkDirty(true);
        return true;
    }

    public override void OnBlockRemoved()
    {
        base.OnBlockRemoved();
        outline?.Dispose();
    }

    public override void OnBlockUnloaded()
    {
        base.OnBlockUnloaded();
        outline?.Dispose();
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetBytes("circle", Circle.ToBytes());
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        Circle = Circle.FromBytes(tree.GetBytes("circle") ?? []);
        outline?.Update(Circle);
        if (Api is ICoreClientAPI capi) capi.World.BlockAccessor.MarkBlockDirty(Pos);
    }

    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
    {
        tesselator.TesselateShape(Block, CircleShape.Of(Circle), out var mesh);
        if (!Circle.IsClosed) Array.Fill(mesh.RenderPassesAndExtraBits, (short)EnumChunkRenderPass.Opaque, 0, mesh.RenderPassCount);
        mesher.AddMeshData(mesh);
        return true;
    }
}
