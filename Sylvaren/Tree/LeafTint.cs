using System;
using System.Linq;
using HarmonyLib;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace Sylvaren.Tree;

// the game picks a leaf's colour by temperature and rain, ours by the season and a shade of its own
public class LeafTint : ModSystem
{
    const int Moments = 32, Shades = 8;
    const float Energy = 0.75f;

    ICoreClientAPI api = null!;
    Harmony? harmony;
    ColorMap[] maps = [];

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        this.api = api;
        harmony = new Harmony("sylvaren.leaves");
        harmony.Patch(AccessTools.Method(typeof(JsonTesselator), nameof(JsonTesselator.Tesselate)), prefix: new HarmonyMethod(typeof(LeafTint), nameof(Shade)));
        api.Event.LevelFinalize += () =>
        {
            maps = [.. api.World.Blocks.Where(Ours).Select(block => block.ClimateColorMapResolved).Distinct()];
            Turn(0);
            api.Event.RegisterGameTickListener(Turn, 1000);
        };
    }

    public override void Dispose() => harmony?.UnpatchAll(harmony.Id);

    static bool Ours(Block block) => block.ClimateColorMap?.StartsWith("sylvaren-", StringComparison.Ordinal) == true;

    // the shade travels where the game puts the rain
    static void Shade(TCTCache vars)
    {
        if (!Ours(vars.block)) return;
        var was = vars.ColorMapData;
        vars.ColorMapData = new ColorMapData(was.SeasonMapIndex, was.ClimateMapIndex, was.Temperature, (int)(255 * LeafShade.At(vars.posX, vars.posY, vars.posZ)), vars.block.Frostable);
    }

    // a tint has 32 moments of the year from top to bottom, 8 shades in each
    void Turn(float dt)
    {
        float year = api.World.Calendar.GetSeasonRel(api.World.Player.Entity.Pos.AsBlockPos);
        int moment = Math.Min((int)(year * Moments), Moments - 1);
        var rects = api.Render.ShaderUniforms.ColorMapRects4;
        foreach (var map in maps)
        {
            var spot = api.BlockTextureAtlas.Positions[map.BlockAtlasTextureSubId];
            float row = (spot.y2 - spot.y1) / (Moments * Shades);
            int at = (map.RectIndex & 63) * 4;
            rects[at] = spot.x1 + (spot.x2 - spot.x1) * Energy;
            rects[at + 1] = spot.y1 + row * (moment * Shades + 0.5f);
            rects[at + 2] = 0;
            rects[at + 3] = row * (Shades - 1);
        }
    }
}
