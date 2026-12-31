using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

static class PalmCut
{
    const string Gesture = "sylvaren-palm";
    const float Seconds = 2.7f, Slack = 0.15f, Blood = 2;

    public static bool Start(IPlayer player, BlockSelection at)
    {
        if (player.Entity.Api.Side == EnumAppSide.Client && player.Entity.AnimManager.IsAnimationActive(Gesture)) return false;
        if (!May(player, at)) return false;
        player.Entity.AnimManager.StartAnimation(Gesture);
        if (player.Entity.Api.Side == EnumAppSide.Client) player.Entity.Api.ModLoader.GetModSystem<Grip>().Take(BlockEntityHeart.OwnerOf(player.Entity.World, at.Position)!.Middle, Seconds + Pact.MagicFades);
        return true;
    }

    static bool May(IPlayer player, BlockSelection at)
    {
        if (player.InventoryManager.ActiveTool != EnumTool.Knife || BlockEntityHeart.OwnerOf(player.Entity.World, at.Position) is not { Foot: not null } heart || at.Face != heart.Side || IsOwn(player, heart)) return false;
        if (Refusal(player, heart) is not { } why) return player.Entity.World.Claims.TryAccess(player, heart.Pos, EnumBlockAccessFlags.BuildOrBreak);
        (player.Entity.Api as ICoreClientAPI)?.TriggerIngameError(typeof(PalmCut), "bond", Lang.Get("sylvaren:" + why));
        return false;
    }

    static bool IsOwn(IPlayer player, BlockEntityHeart heart) => !heart.Name.IsEmpty && Bonds.BondOf(player.Entity)?.Name == heart.Name;

    public static bool Step(float seconds, IPlayer player, BlockSelection at) =>
        seconds < Seconds && player.InventoryManager.ActiveTool == EnumTool.Knife && BlockEntityHeart.OwnerOf(player.Entity.World, at.Position)?.IsFacedBy(player.Entity) == true;

    public static void LetGo(IPlayer player)
    {
        player.Entity.AnimManager.StopAnimation(Gesture);
        if (player.Entity.Api.Side == EnumAppSide.Client) player.Entity.Api.ModLoader.GetModSystem<Grip>().LetGo();
    }

    public static void Stop(float seconds, IPlayer player, BlockSelection at)
    {
        if (seconds < Seconds - Slack)
        {
            LetGo(player);
            return;
        }
        if (player is not IServerPlayer server || !May(player, at)) return;
        var bonds = player.Entity.Api.ModLoader.GetModSystem<Bonds>();
        if (BlockEntityHeart.OwnerOf(player.Entity.World, at.Position) is not { } heart || !bonds.Bind(server, heart)) return;
        bonds.HoldStill(server, Pact.MagicFades);
        Wound.Hurt(server, Blood);
    }

    static string? Refusal(IPlayer player, BlockEntityHeart heart) =>
        !heart.Name.IsEmpty ? "bond-taken" : Bonds.BondOf(player.Entity) != null ? "bond-already" : !heart.IsFacedBy(player.Entity) ? "bond-aside" : null;
}
