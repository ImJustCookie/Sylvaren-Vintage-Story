using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// a knife held on the heart of a free tree: nothing before it bleeds, no way back after
static class PalmCut
{
    const string Gesture = "sylvaren-palm";
    const float Seconds = 2.3f, Slack = 0.15f, Blood = 2;

    public static bool Start(IPlayer player, BlockSelection at)
    {
        if (!May(player, at)) return false;
        player.Entity.AnimManager.StartAnimation(Gesture);
        return true;
    }

    static bool May(IPlayer player, BlockSelection at)
    {
        if (player.InventoryManager.ActiveTool != EnumTool.Knife || BlockEntityHeart.At(player.Entity.World, at.Position) is not { Foot: not null } heart || at.Face != heart.Side) return false;
        if (Refusal(player, heart) is not { } why) return player.Entity.World.Claims.TryAccess(player, heart.Pos, EnumBlockAccessFlags.BuildOrBreak);
        (player.Entity.Api as ICoreClientAPI)?.TriggerIngameError(typeof(PalmCut), "bond", Lang.Get("sylvaren:" + why));
        return false;
    }

    public static bool Step(float seconds, IPlayer player) => seconds < Seconds && player.InventoryManager.ActiveTool == EnumTool.Knife;

    public static void LetGo(IPlayer player) => player.Entity.AnimManager.StopAnimation(Gesture);

    public static void Stop(float seconds, IPlayer player, BlockSelection at)
    {
        if (seconds < Seconds - Slack)
        {
            LetGo(player);
            return;
        }
        // the hand goes to the heart by itself
        if (player is not IServerPlayer server || !May(player, at)) return;
        if (BlockEntityHeart.At(player.Entity.World, at.Position) is not { } heart || !player.Entity.Api.ModLoader.GetModSystem<Bonds>().Bind(server, heart)) return;
        // it hurts, it never kills
        float left = player.Entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("currenthealth") ?? 0;
        player.Entity.ReceiveDamage(new DamageSource { Source = EnumDamageSource.Internal, Type = EnumDamageType.SlashingAttack, KnockbackStrength = 0 }, Math.Clamp(left - 1, 0, Blood));
    }

    static string? Refusal(IPlayer player, BlockEntityHeart heart) =>
        !heart.Name.IsEmpty ? "bond-taken" : Bonds.Of(player.Entity) != null ? "bond-already" : null;
}
