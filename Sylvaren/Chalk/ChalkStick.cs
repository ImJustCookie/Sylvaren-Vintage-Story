using Sylvaren.Core.Chalk;
using Vintagestory.API.Common;

namespace Sylvaren.Chalk;

public static class ChalkStick
{
    public const string ToolModeKey = "toolMode";

    public static bool IsIn(ItemSlot? slot) => Ink(slot) != null;

    public static ChalkInk? Ink(ItemSlot? slot) =>
        slot?.Itemstack?.Collectible is { Code.Path: var path } stick && path.StartsWith("chalkstick-")
            ? ChalkInk.FromCodes(stick.Variant["kind"], stick.Variant["color"]) : null;

    public static int Eraser(ItemSlot? slot) => slot?.Itemstack?.Attributes.GetInt(ToolModeKey) switch
    {
        1 => 1,
        2 => 3,
        _ => 0,
    };
}
