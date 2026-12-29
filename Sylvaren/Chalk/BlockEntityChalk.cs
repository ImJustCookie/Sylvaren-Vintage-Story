using Sylvaren.Core.Chalk;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public class BlockEntityChalk : BlockEntity
{
    readonly Scribble?[] faces = new Scribble?[6];
    int changes;
    Drawing? drawing;
    byte[]? shown;

    public byte[]? Light => shown;

    public bool IsEmpty => faces.All(f => f is null || f.IsEmpty);

    public Scribble? On(BlockFacing face) => faces[face.Index];

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        // the chunk was lit before this loaded
        RegisterDelayedCallback(_ => Relight(), 0);
    }

    public void Relight()
    {
        var glow = ChalkGlow.Of(faces.Where(f => f != null).SelectMany(f => f!.Marks().Select(m => f.InkAt(m.U, m.V))));
        ChalkLight.Relight(this, ref shown, glow is var (ink, level) ? ChalkLight.HsvOfMagicStick(Api.World, ink, level) : null);
    }

    public void Darken() => ChalkLight.Darken(this, ref shown);

    public int Mark(BlockFacing face, int fromU, int fromV, int toU, int toV, bool rubOut, int reach, ChalkInk ink = default)
    {
        var scribble = faces[face.Index] ??= new Scribble();
        int changed = rubOut ? scribble.RubOut(fromU, fromV, toU, toV, reach) : scribble.Draw(fromU, fromV, toU, toV, ink);
        if (scribble.IsEmpty) faces[face.Index] = null;
        changes++;
        if (IsEmpty && Api.Side == EnumAppSide.Server) Api.World.BlockAccessor.SetBlock(0, Pos);
        return changed;
    }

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
        else if (changed)
        {
            MarkDirty(true);
            Relight();
        }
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
        var was = (Scribble?[])faces.Clone();
        foreach (var face in BlockFacing.ALLFACES)
            faces[face.Index] = tree.GetBytes(face.Code) is { } bytes ? Scribble.FromBytes(bytes) : null;
        if (Api is not ICoreClientAPI capi) return;
        DrawChalk.DrawPendingStrokeOn(this);
        changes++;
        // the one drawing already sees it
        bool same = faces.Zip(was).All(f => f.First == null ? f.Second == null : f.Second != null && f.First.SameAs(f.Second));
        if (same) return;
        capi.World.BlockAccessor.MarkBlockDirty(Pos);
        Relight();
    }

    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
    {
        // read first: a mark made meanwhile gets its own drawing
        int change = changes;
        if (drawing?.Change != change) drawing = new(Draw(tesselator), change);
        mesher.AddMeshData(drawing.Mesh);
        return true;
    }

    MeshData Draw(ITesselatorAPI tesselator)
    {
        tesselator.TesselateShape(Block, ChalkShape.Of(faces, Pos), out var mesh);
        ChalkShape.AddGrain(mesh, Pos);
        return mesh;
    }

    sealed record Drawing(MeshData Mesh, int Change);
}
