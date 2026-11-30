using Sylvaren.Core.Circles;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Sylvaren.FloorCircle;

public class BlockEntityCircle : BlockEntity
{
    public Circle Circle { get; private set; } = new();

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetBytes("circle", Circle.ToBytes());
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        Circle = Circle.FromBytes(tree.GetBytes("circle") ?? []);
    }
}
