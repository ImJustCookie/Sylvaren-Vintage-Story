using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace Sylvaren.Tree;

// leads to the wild aethorn nearest to where it was bought, or first read
public class ItemTreeMap : Item, ITradeableCollectible
{
    const string From = "from", Leads = "leads";

    static readonly int ink = ColorUtil.ColorFromRgba(110, 70, 120, 255);

    readonly HashSet<string> reading = [];

    public EnumTransactionResult OnTryTrade(EntityTradingHumanoid eTrader, ItemSlot tradeSlot, EnumTradeDirection tradeDir) => EnumTransactionResult.Success;

    public bool ShouldTrade(EntityTradingHumanoid trader, TradeItem tradeIdem, EnumTradeDirection tradeDir) => true;

    public bool OnDidTrade(EntityTradingHumanoid trader, ItemStack stack, EnumTradeDirection tradeDir)
    {
        stack.Attributes.SetBlockPos(From, trader.Pos.AsBlockPos);
        return true;
    }

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling)
    {
        handling = EnumHandHandling.PreventDefault;
        if (!firstEvent || api is not ICoreServerAPI sapi || (byEntity as EntityPlayer)?.Player is not IServerPlayer player || slot.Itemstack is not { } map) return;
        if (map.Attributes.GetBlockPos(Leads) is { } known)
        {
            Mark(player, known);
            return;
        }
        // one search at a time, it makes land
        if (!reading.Add(player.PlayerUID)) return;
        Say(player, "treemap-reading");
        sapi.ModLoader.GetModSystem<WildTrees>().FindNearest(map.Attributes.GetBlockPos(From) ?? player.Entity.Pos.AsBlockPos, found =>
        {
            reading.Remove(player.PlayerUID);
            if (player.ConnectionState != EnumClientState.Playing) return;
            if (found is not var (x, z))
            {
                Say(player, "treemap-none");
                return;
            }
            var tree = new BlockPos(x, sapi.World.BlockAccessor.GetTerrainMapheightAt(new BlockPos(x, 0, z, 0)) + 1, z, 0);
            map.Attributes.SetBlockPos(Leads, tree);
            if (slot.Itemstack == map) slot.MarkDirty();
            Mark(player, tree);
        });
    }

    void Mark(IServerPlayer player, BlockPos tree)
    {
        var at = tree.ToVec3d().Add(0.5, 0, 0.5);
        if (!api.World.Config.GetBool("allowMap", true) || api.ModLoader.GetModSystem<WorldMapManager>().MapLayers.OfType<WaypointMapLayer>().FirstOrDefault() is not { } layer)
        {
            var (dx, dz) = (at.X - player.Entity.Pos.X, at.Z - player.Entity.Pos.Z);
            var way = BlockFacing.FromVector(dx, 0, dz);
            Say(player, "treemap-away", (int)GameMath.Sqrt(dx * dx + dz * dz), Lang.GetL(player.LanguageCode, way.Code));
            return;
        }
        if (layer.Waypoints.Any(point => point.OwningPlayerUid == player.PlayerUID && point.Position.Equals(at)))
        {
            Say(player, "treemap-known");
            return;
        }
        layer.AddWaypoint(new Waypoint { Color = ink, Icon = "x", Pinned = true, Position = at, OwningPlayerUid = player.PlayerUID, Title = Lang.GetL(player.LanguageCode, "sylvaren:treemap-waypoint") }, player);
        Say(player, "treemap-marked");
    }

    static void Say(IServerPlayer player, string key, params object[] with) =>
        player.SendMessage(GlobalConstants.GeneralChatGroup, Lang.GetL(player.LanguageCode, "sylvaren:" + key, with), EnumChatType.Notification);
}
