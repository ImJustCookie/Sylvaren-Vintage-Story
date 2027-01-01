using System.Runtime.CompilerServices;
using HarmonyLib;
using Sylvaren.Core.Spells;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace Sylvaren.Familiar;

public class Aura
{
    static readonly ConditionalWeakTable<Entity, Aura> soothed = new();

    readonly ICoreAPI api;
    readonly SystemTemporalStability stability;

    public Aura(ICoreAPI api)
    {
        this.api = api;
        stability = api.ModLoader.GetModSystem<SystemTemporalStability>();
        api.Event.RegisterGameTickListener(Tick, 1000);
    }

    void Tick(float dt)
    {
        if (api is ICoreClientAPI capi)
        {
            if (capi.World.Player?.Entity is { SidedProperties: not null } me) Touch(me, dt);
            return;
        }
        // someone still joining has no behaviors yet
        foreach (var player in api.World.AllOnlinePlayers)
            if (player.Entity is { SidedProperties: not null } entity) Touch(entity, dt);
    }

    void Touch(EntityPlayer player, float dt)
    {
        bool calm = false, breath = false;
        float range = (float)SylvarenConfig.AuraRangeOf(api.World);
        foreach (var near in api.World.GetEntitiesAround(player.Pos.XYZ, range, range))
        {
            string? kind = KindOf(near);
            calm |= kind == "calm";
            breath |= kind == "breath";
        }
        if (calm) soothed.AddOrUpdate(player, this);
        else soothed.Remove(player);
        if (breath) Breathe(player, dt);
    }

    string? KindOf(Entity entity) => entity switch
    {
        EntityPlayer carrier => Perch.Form(carrier) is { } form ? Summon.TypeOf(api.World, form)?.Attributes?["aura"].AsString() : null,
        _ when entity.Alive && Summon.IsFamiliar(entity) => entity.Properties.Attributes?["aura"].AsString(),
        _ => null,
    };

    double CalmAt(EntityPos pos, double offset) =>
        Calm.Share(stability.GetTemporalStability(pos.X, pos.Y, pos.Z) + offset, 1.5 * stability.StormStrength, SylvarenConfig.CalmOf(api.World));

    void Breathe(EntityPlayer player, float dt)
    {
        if (player.GetBehavior<EntityBehaviorBreathe>() is not { } lungs) return;
        lungs.Oxygen = (float)Breath.Back(lungs.Oxygen, lungs.MaxOxygen, lungs.HasAir, dt, SylvarenConfig.BreathOf(api.World));
    }

    // the game sets this offset again many times a second near rifts, so ours only lasts for the tick that reads it
    [HarmonyPatch(typeof(EntityBehaviorTemporalStabilityAffected), nameof(EntityBehaviorTemporalStabilityAffected.OnGameTick))]
    static class CalmWhileItCounts
    {
        static void Prefix(EntityBehaviorTemporalStabilityAffected __instance, out double __state)
        {
            __state = __instance.stabilityOffset;
            if (soothed.TryGetValue(__instance.entity, out var aura)) __instance.stabilityOffset += aura.CalmAt(__instance.entity.Pos, __state);
        }

        static void Postfix(EntityBehaviorTemporalStabilityAffected __instance, double __state) => __instance.stabilityOffset = __state;
    }
}
