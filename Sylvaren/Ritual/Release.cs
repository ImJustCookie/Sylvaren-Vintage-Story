using System.Linq;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Sylvaren.FloorCircle;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Ritual;

public static class Release
{
    public static void Cast(ICoreAPI api, BlockEntityCircle circle, IPlayer caster)
    {
        var burst = new SimpleParticleProperties(60, 80, ColorUtil.ToRgba(255, 0, 255, 255), circle.Pos.ToVec3d().Add(-1, 0, -1), circle.Pos.ToVec3d().Add(2, 0.2, 2),
            new Vec3f(-0.3f, 0.8f, -0.3f), new Vec3f(0.3f, 2f, 0.3f), 1.5f, -0.05f, 0.3f, 0.6f);
        api.World.SpawnParticles(burst);
        if (api is ICoreServerAPI sapi && circle.Circle.Spell == "kindledspirit" && api.ModLoader.GetModSystem<SylvarenModSystem>().Script is { } script
            && FamiliarForm.Of(Enumerable.Range(0, Layout.Places).Select(p => script.Read(circle.Circle.FigureAt(p))?.Code)) is { } form)
            Familiar.Summon.Call(sapi, caster, form, circle.Pos.ToVec3d().Add(0.5, 0.1, 0.5));
        circle.Circle.Spend();
        circle.MarkDirty(true);
    }
}
