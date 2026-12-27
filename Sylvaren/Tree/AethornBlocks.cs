using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// the blocks one colour of aethorn is made of
sealed class AethornBlocks
{
    readonly IWorldAccessor world;
    readonly string color;
    readonly int[] trunk;

    public AethornBlocks(IWorldAccessor world, string color)
    {
        (this.world, this.color) = (world, color);
        Plain = Id($"aethornleaves-plain-{color}");
        Branchy = Id($"aethornleaves-branchy-{color}");
        Lit = Id($"aethornleaves-lit-{color}");
        trunk = [.. Enumerable.Range(0, 64).Select(inside => Id("aethornwood-" + string.Join('-', BlockFacing.ALLFACES.Select(face => (inside & face.Flag) != 0 ? "wood" : "bark"))))];
        HeartPart = Id("aethornheartpart");
    }

    public int Plain { get; }

    public int Branchy { get; }

    public int Lit { get; }

    // what a big heart covers, all but the block that bears it
    public int HeartPart { get; }

    public static bool Knows(IWorldAccessor world, string color) => world.GetBlock(new AssetLocation("sylvaren", $"aethornleaves-plain-{color}")) != null;

    public bool IsWood(Block block) => trunk.Contains(block.Id) || block is BlockHeart;

    public bool Owns(Block block) => block.Id == HeartPart || trunk.Contains(block.Id) || block.Code?.Domain == "sylvaren" && block.FirstCodePart() is "aethornleaves" or "aethornheart" && block.Variant["color"] == color;

    // bare wood on the faces that touch more wood
    public int Trunk(IReadOnlySet<(int X, int Y, int Z)> logs, (int X, int Y, int Z) at) =>
        trunk[BlockFacing.ALLFACES.Where(face => logs.Contains(Cell.Beside(at, (face.Normali.X, face.Normali.Y, face.Normali.Z)))).Sum(face => face.Flag)];

    public int Heart(HeartPlace place) => Id($"aethornheart-{color}-{BlockHeart.Sizes[place.Width - 1]}-{BlockFacing.FromNormal(new Vec3i(place.Side.X, place.Side.Y, place.Side.Z)).Code}");

    int Id(string code) => world.GetBlock(new AssetLocation("sylvaren", code))!.Id;
}
