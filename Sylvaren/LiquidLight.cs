using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Sylvaren;

// buckets, jugs and barrels shine with the liquid they hold, the way vanilla ground storage shines with its items
[HarmonyPatch]
public static class LiquidLight
{
    static readonly ConditionalWeakTable<BlockEntity, byte[]> shining = new();

    static byte[]? Of(ItemStack? content, IBlockAccessor blockAccessor) =>
        content?.Collectible.GetLightHsv(blockAccessor, null, content) is { } light && light[2] > 0 ? light : null;

    static byte[]? Of(BlockEntityLiquidContainer entity) =>
        entity.Block is BlockLiquidContainerBase container ? Of(container.GetContent(entity.Pos), entity.Api.World.BlockAccessor) : null;

    [HarmonyPostfix, HarmonyPatch(typeof(CollectibleObject), nameof(CollectibleObject.GetLightHsv))]
    static void Shine(CollectibleObject __instance, IBlockAccessor blockAccessor, BlockPos pos, ItemStack? stack, ref byte[]? __result)
    {
        if (__instance is not BlockLiquidContainerBase container) return;
        var content = stack != null ? container.GetContent(stack) : pos != null ? container.GetContent(pos) : null;
        if (Of(content, blockAccessor) is { } light && (__result == null || light[2] > __result[2])) __result = light;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(BlockEntityLiquidContainer), nameof(BlockEntityLiquidContainer.Initialize))]
    static void Watch(BlockEntityLiquidContainer __instance)
    {
        __instance.Inventory.SlotModified += _ => Relight(__instance);
        // after placing (a full bucket gets its contents later) and after loading; relighting a lit block changes nothing
        __instance.Api.Event.RegisterCallback(_ => Relight(__instance), 0);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(BlockEntityContainer), nameof(BlockEntityContainer.FromTreeAttributes))]
    static void Synced(BlockEntityContainer __instance)
    {
        if (__instance is BlockEntityLiquidContainer { Api: ICoreClientAPI } liquid) Relight(liquid);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Block), nameof(Block.OnBlockRemoved), [typeof(IWorldAccessor), typeof(BlockPos)])]
    static void Darken(IWorldAccessor world, BlockPos pos)
    {
        if (world.BlockAccessor.GetBlockEntity(pos) is BlockEntityLiquidContainer entity && shining.TryGetValue(entity, out var light))
        {
            world.BlockAccessor.RemoveBlockLight(light, pos);
            shining.Remove(entity);
        }
    }

    static void Relight(BlockEntityLiquidContainer entity)
    {
        if (entity.Api == null || entity.Api.World.BlockAccessor.GetBlockEntity(entity.Pos) != entity) return;
        var light = Of(entity);
        shining.TryGetValue(entity, out var was);
        if (was == light || (was != null && light != null && was.SequenceEqual(light))) return;
        var blocks = entity.Api.World.BlockAccessor;
        if (was != null) blocks.RemoveBlockLight(was, entity.Pos);
        if (light == null)
        {
            shining.Remove(entity);
            return;
        }
        shining.AddOrUpdate(entity, light);
        blocks.ExchangeBlock(entity.Block.Id, entity.Pos);
    }
}
