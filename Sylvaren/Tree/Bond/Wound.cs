using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

static class Wound
{
    public static void Hurt(IServerPlayer player, float much)
    {
        float health = player.Entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("currenthealth") ?? 0;
        player.Entity.ReceiveDamage(new DamageSource { Source = EnumDamageSource.Internal, Type = EnumDamageType.SlashingAttack, KnockbackStrength = 0 }, Pain.Bearable(health, much));
    }
}
