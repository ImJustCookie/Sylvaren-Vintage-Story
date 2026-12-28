using ProtoBuf;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// told to everyone at once, so that all they see starts together
[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public sealed record HeartBroken
{
    public int X { get; init; }
    public int Y { get; init; }
    public int Z { get; init; }
    public int Height { get; init; }

    // the middle of the heart
    public double AtX { get; init; }
    public double AtY { get; init; }
    public double AtZ { get; init; }
    public int Side { get; init; }
    public int Width { get; init; }
    public string Color { get; init; } = "";

    [ProtoIgnore]
    public BlockPos Foot => new(X, Y, Z);
}
