using Sylvaren.Core.Spells;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace Sylvaren.Familiar;

public class Aura
{
    const string Key = "sylvaren:calm";

    readonly ICoreAPI api;
    readonly SystemTemporalStability stability;

    public Aura(ICoreAPI api)
    {
        this.api = api;
        stability = api.ModLoader.GetModSystem<SystemTemporalStability>();
        api.Event.RegisterGameTickListener(_ => Tick(), 1000);
    }

    void Tick()
    {
        if (api is ICoreClientAPI capi)
        {
            if (capi.World.Player?.Entity is { } me) Soothe(me);
            return;
        }
        foreach (var player in api.World.AllOnlinePlayers)
            if (player.Entity is { } entity) Soothe(entity);
    }

    void Soothe(EntityPlayer player)
    {
        if (player.GetBehavior<EntityBehaviorTemporalStabilityAffected>() is not { } affected) return;
        double ours = player.Attributes.GetDouble(Key);
        double here = stability.GetTemporalStability(player.Pos.X, player.Pos.Y, player.Pos.Z) + affected.stabilityOffset;
        double storm = 1.5 * stability.StormStrength;
        double share = Near(player) ? Calm.Share(here, ours, storm) : 0;
        affected.stabilityOffset += share - ours;
        player.Attributes.SetDouble(Key, share);
    }

    bool Near(EntityPlayer player) =>
        api.World.GetEntitiesAround(player.Pos.XYZ, (float)Calm.Range, (float)Calm.Range,
            e => e is EntityPlayer carrier ? Perch.Form(carrier) != null : e.Alive && e.Code.Domain == "sylvaren" && e.Code.Path.StartsWith("familiar-")).Length > 0;
}
