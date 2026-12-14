using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Sylvaren.Chalk;

public class BlockEntityChalkMold : BlockEntity
{
    public int Filled { get; private set; }

    public int PouredThisHold { get; set; }

    public int FillSlot()
    {
        Filled++;
        MarkDirty(true);
        return Filled;
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetInt("filled", Filled);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        Filled = tree.GetInt("filled");
        if (Api is ICoreClientAPI capi) capi.World.BlockAccessor.MarkBlockDirty(Pos);
    }

    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
    {
        if (Filled == 0) return false;
        var shape = Shape.TryGet(Api, "sylvaren:shapes/block/chalkmold.json")!;
        var fill = shape.Elements.First(e => e.Name == "Fill");
        fill.Children = fill.Children!.Take(Filled).ToArray();
        shape.Elements = [fill];
        tesselator.TesselateShape(Block, shape, out var mesh);
        mesher.AddMeshData(mesh);
        return false;
    }
}
