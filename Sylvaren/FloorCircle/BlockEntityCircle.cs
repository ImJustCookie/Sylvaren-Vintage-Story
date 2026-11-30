using System;
using Sylvaren.Core.Circles;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Sylvaren.FloorCircle;

public class BlockEntityCircle : BlockEntity
{
    byte[]? relief;
    CircleOutline? outline;

    public Circle Circle { get; private set; } = new();

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api is not ICoreClientAPI capi) return;
        relief = Relief(capi);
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
        tesselator.TesselateShape(Block, CircleShape.Of(Circle, relief), out var mesh);
        if (!Circle.IsClosed) Array.Fill(mesh.RenderPassesAndExtraBits, (short)EnumChunkRenderPass.Opaque, 0, mesh.RenderPassCount);
        mesher.AddMeshData(mesh);
        return true;
    }

    // opacity of the finished circle's texture, one value per voxel
    static byte[]? Relief(ICoreClientAPI capi)
    {
        if (capi.Assets.TryGet("sylvaren:textures/block/circle.png") is not { } asset) return null;
        var image = capi.Render.BitmapCreateFromPng(asset.Data);
        var pixels = image.GetPixelsTransformed();
        int scale = image.Width / Layout.Size;
        var relief = new byte[Layout.Size * Layout.Size];
        for (int px = 0; px < image.Width; px++)
            for (int pz = 0; pz < image.Height; pz++)
            {
                int voxel = Math.Min(px / scale, Layout.Size - 1) * Layout.Size + Math.Min(pz / scale, Layout.Size - 1);
                relief[voxel] = Math.Max(relief[voxel], (byte)((pixels[pz * image.Width + px] >> 24) & 0xFF));
            }
        return relief;
    }
}
