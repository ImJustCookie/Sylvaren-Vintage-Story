using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Sylvaren.Tree;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public static class Release
{
    public static void Cast(ICoreAPI api, BlockEntityCircle circle, IPlayer caster)
    {
        var middle = circle.Pos.ToVec3d().Add(0.5, 0.1, 0.5);
        var (r, g, b) = Ember.Colour(BlockHeart.TintOf(api.World, circle.EmberColour), Ember.Warm);
        api.World.SpawnParticles(new SimpleParticleProperties(30, 40, ColorUtil.ToRgba(255, (int)(r * 255), (int)(g * 255), (int)(b * 255)), middle.AddCopy(-0.15, 0.1, -0.15), middle.AddCopy(0.15, 0.4, 0.15),
            new Vec3f(-1.3f, 0.2f, -1.3f), new Vec3f(1.3f, 1.4f, 1.3f), 0.9f, 0.15f, 0.25f, 0.6f)
        {
            VertexFlags = 200,
        });
        if (api is ICoreServerAPI sapi && Spell.Of(circle.Circle) is { Code: "kindledspirit" } spell && api.ModLoader.GetModSystem<SylvarenModSystem>().Script is { } script
            && FamiliarForm.Of(Enumerable.Range(0, Layout.Places).Select(p => script.Read(circle.Circle.FigureAt(p))?.Code)) is { } form)
        {
            Familiar.Summon.Call(sapi, caster, form, circle.Pos.ToVec3d().Add(0.5, 0.1, 0.5));
            api.ModLoader.GetModSystem<Bonds>().Hold(caster.PlayerUID, spell.Price);
        }
        circle.Circle.Spend();
        circle.MarkDirty(true);
    }
}
