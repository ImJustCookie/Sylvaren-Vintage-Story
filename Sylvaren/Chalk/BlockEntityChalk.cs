using System.Linq;
using Sylvaren.Core.Chalk;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public class BlockEntityChalk : BlockEntity
{
    readonly Scribble?[] faces = new Scribble?[6];

    public bool IsEmpty => faces.All(f => f is null || f.IsEmpty);

    public Cuboidf[] Boxes() => [.. BlockFacing.ALLFACES.Where(f => faces[f.Index] is { IsEmpty: false }).Select(ChalkShape.Box)];

    public void DropUnsupported()
    {
        bool changed = false;
        foreach (var face in BlockFacing.ALLFACES)
        {
            if (faces[face.Index] is null || Supported(face)) continue;
            faces[face.Index] = null;
            changed = true;
        }
        if (IsEmpty) Api.World.BlockAccessor.SetBlock(0, Pos);
        else if (changed) MarkDirty(true);
    }

    bool Supported(BlockFacing face) => Api.World.BlockAccessor.GetBlock(Pos.AddCopy(face)).SideSolid[face.Opposite.Index];

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        foreach (var face in BlockFacing.ALLFACES)
            if (faces[face.Index] is { IsEmpty: false } scribble) tree.SetBytes(face.Code, scribble.ToBytes());
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        foreach (var face in BlockFacing.ALLFACES)
            faces[face.Index] = tree.GetBytes(face.Code) is { } bytes ? Scribble.FromBytes(bytes) : null;
        if (Api is ICoreClientAPI capi) capi.World.BlockAccessor.MarkBlockDirty(Pos);
    }

    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
    {
        tesselator.TesselateShape(Block, ChalkShape.Of(faces, Pos), out var mesh);
        mesher.AddMeshData(mesh);
        return true;
    }
}
