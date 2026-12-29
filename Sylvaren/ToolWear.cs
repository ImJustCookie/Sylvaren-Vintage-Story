using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace Sylvaren;

static class ToolWear
{
    public static void WearHeldTool(this IServerPlayer player, int uses)
    {
        var slot = player.InventoryManager.ActiveHotbarSlot;
        if (uses > 0 && player.WorldData.CurrentGameMode != EnumGameMode.Creative) slot.Itemstack?.Collectible.DamageItem(player.Entity.World, player.Entity, slot, uses);
    }
}
