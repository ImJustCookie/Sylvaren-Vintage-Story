using Vintagestory.API.Common;

namespace Sylvaren.Chalk;

public static class ChalkStick
{
    public const string ToolModeKey = "toolMode";

    public static bool IsIn(ItemSlot? slot) => slot?.Itemstack?.Collectible.Code.Path == "chalkstick";

    public static int Eraser(ItemSlot? slot) => slot?.Itemstack?.Attributes.GetInt(ToolModeKey) switch
    {
        1 => 1,
        2 => 3,
        _ => 0,
    };
}
