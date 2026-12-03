using System.Linq;
using Sylvaren.Core.Spells;
using Sylvaren.FloorCircle;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Ritual;

public static class Release
{
    public static void Cast(ICoreAPI api, BlockEntityCircle circle)
    {
        var burst = new SimpleParticleProperties(60, 80, ColorUtil.ToRgba(255, 0, 255, 255), circle.Pos.ToVec3d().Add(-1, 0, -1), circle.Pos.ToVec3d().Add(2, 0.2, 2),
            new Vec3f(-0.3f, 0.8f, -0.3f), new Vec3f(0.3f, 2f, 0.3f), 1.5f, -0.05f, 0.3f, 0.6f);
        api.World.SpawnParticles(burst);
        circle.Circle.Spend();
        if (Spell.All.FirstOrDefault(s => s.Code == circle.Circle.Spell) is { } spell && circle.Circle.Casts >= spell.Uses)
            api.World.BlockAccessor.BreakBlock(circle.Pos, null);
        else circle.MarkDirty(true);
    }
}
