using Sylvaren.Core.Spells;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace Sylvaren.Familiar;

public class Aura
{
    const string Calmed = "sylvaren:calm";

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
        Soothe(player, calm);
        if (breath) Breathe(player, dt);
    }

    string? KindOf(Entity entity) => entity switch
    {
        EntityPlayer carrier => Perch.Form(carrier) is { } form ? Summon.TypeOf(api.World, form)?.Attributes?["aura"].AsString() : null,
        _ when entity.Alive && Summon.IsFamiliar(entity) => entity.Properties.Attributes?["aura"].AsString(),
        _ => null,
    };

    void Soothe(EntityPlayer player, bool near)
    {
        if (player.GetBehavior<EntityBehaviorTemporalStabilityAffected>() is not { } affected) return;
        double ours = player.Attributes.GetDouble(Calmed);
        double here = stability.GetTemporalStability(player.Pos.X, player.Pos.Y, player.Pos.Z) + affected.stabilityOffset;
        double storm = 1.5 * stability.StormStrength;
        double share = near ? Calm.Share(here, ours, storm, SylvarenConfig.CalmOf(api.World)) : 0;
        affected.stabilityOffset += share - ours;
        player.Attributes.SetDouble(Calmed, share);
    }

    void Breathe(EntityPlayer player, float dt)
    {
        if (player.GetBehavior<EntityBehaviorBreathe>() is not { } lungs) return;
        lungs.Oxygen = (float)Breath.Back(lungs.Oxygen, lungs.MaxOxygen, lungs.HasAir, dt, SylvarenConfig.BreathOf(api.World));
    }
}
