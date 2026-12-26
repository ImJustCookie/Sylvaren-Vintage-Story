using ProtoBuf;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public sealed record DeadTree
{
    public int Seed { get; init; }
    public int Height { get; init; }
    public string Color { get; init; } = "";
    public int X { get; init; }
    public int Y { get; init; }
    public int Z { get; init; }

    [ProtoIgnore]
    public BlockPos Foot => new(X, Y, Z);
}
