using Sylvaren.Core.Chalk;
using Vintagestory.API.Common;

namespace Sylvaren.Chalk;

public static class ChalkStick
{
    public const string ToolModeKey = "toolMode";
    public const string Stick = "chalkstick", Paste = "chalkpasteportion";

    public static bool IsIn(ItemSlot? slot) => Ink(slot) != null;

    public static ChalkInk? Ink(ItemSlot? slot) => InkOf(slot?.Itemstack?.Collectible, Stick);

    // sticks and pastes are named <item>-<kind>-<colour>
    public static ChalkInk? InkOf(CollectibleObject? item, string code) =>
        item != null && item.Code.Domain == "sylvaren" && item.Code.Path.StartsWith(code + "-")
            ? ChalkInk.FromCodes(item.Variant["kind"] ?? "", item.Variant["color"] ?? "") : null;

    public static AssetLocation Code(string item, ChalkInk ink) => new("sylvaren", $"{item}-{ink.Kind}-{ink.ColourCode}");

    public static int Eraser(ItemSlot? slot) => slot?.Itemstack?.Attributes.GetInt(ToolModeKey) switch
    {
        1 => 1,
        2 => 3,
        _ => 0,
    };
}
