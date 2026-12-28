using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;

namespace Sylvaren.Tree;

// the game picks a leaf's colour by temperature and rain, ours by how far the beat has come and a shade of its own
public class LeafTint : ModSystem, IRenderer
{
    const int Moments = 32, Shades = 8;

    // a distance has to fit in a byte
    const int StepsPerBlock = 3;

    // degrees where the frost is whole, it starts at 0
    const float WhiteAt = -6;

    const int NearTree = 70;

    // duller than any tree without magic
    const float Dead = -1;

    const string Folder = "textures/block/aethorn/tint/";

    sealed record Tree(string Map, int X, int Y, int Z, float Tall, float Vigour);

    // the mesh threads read it, so it is replaced whole
    static volatile Tree[] trees = [];

    readonly Dictionary<BlockEntityHeart, Tree> followed = [];
    readonly Dictionary<string, (int Moment, Vec3f Tint)> plain = [];
    ICoreClientAPI api = null!;
    Harmony? harmony;
    ColorMap[] maps = [];
    int moment;
    float cold, frost;

    public double RenderOrder => 0;
    public int RenderRange => 0;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void AssetsLoaded(ICoreAPI api)
    {
        foreach (var tint in api.Assets.GetLocations(Folder, "sylvaren"))
            MadePicture.Add(api.Assets, new("sylvaren", $"{Folder}beat/{tint.GetName()}"), tint, LivingTint.Make);
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        this.api = api;
        harmony = new Harmony("sylvaren.leaves");
        harmony.Patch(AccessTools.Method(typeof(JsonTesselator), nameof(JsonTesselator.Tesselate)), prefix: new HarmonyMethod(typeof(LeafTint), nameof(Shade)));
        api.Event.LevelFinalize += () =>
        {
            maps = [.. api.World.Blocks.Where(Ours).Select(block => block.ClimateColorMapResolved).Distinct()];
            Season(0);
            api.Event.RegisterGameTickListener(Season, 1000);
            api.Event.RegisterRenderer(this, EnumRenderStage.Before, "sylvaren-leaves");
        };
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll(harmony.Id);
        trees = [];
    }

    // its leaves are drawn again when the tree is new or has changed
    public void Follow(BlockEntityHeart heart)
    {
        if (heart.Foot is not { } foot) return;
        var fork = new Skeleton(heart.Seed).Fork * heart.Height;
        var tree = new Tree($"sylvaren-{heart.Block.Variant["color"]}", foot.X + (int)MathF.Floor(fork.X), foot.InternalY + (int)fork.Y, foot.Z + (int)MathF.Floor(fork.Z), heart.Height - fork.Y, LeafShade.Vigour(heart.Fullness));
        if (followed.TryGetValue(heart, out var was) && was == tree) return;
        // a tree that grew has moved its heart
        foreach (var before in followed.Keys.Where(other => other != heart && foot.Equals(other.Foot)).ToList()) followed.Remove(before);
        followed[heart] = tree;
        trees = [.. followed.Values];
        Redraw(foot, heart.Height);
    }

    public bool IsNearATree(Vec3d eye)
    {
        foreach (var tree in trees)
            if (Math.Abs(eye.X - tree.X) < NearTree && Math.Abs(eye.Z - tree.Z) < NearTree) return true;
        return false;
    }

    // the plain colour of its leaves in this season, null for any other block
    public Vec3f? TintOf(Block block)
    {
        if (!Ours(block) || block.BlockMaterial != EnumBlockMaterial.Leaves) return null;
        string color = block.Variant["color"];
        if (plain.TryGetValue(color, out var known) && known.Moment == moment) return known.Tint;
        using var picture = api.Assets.Get(new AssetLocation("sylvaren", $"{Folder}{color}.png")).ToBitmap(api);
        var pixel = picture.GetPixel(picture.Width * 3 / 4, moment * Shades + Shades / 2);
        var tint = new Vec3f(pixel.Red / 255f, pixel.Green / 255f, pixel.Blue / 255f);
        plain[color] = (moment, tint);
        return tint;
    }

    // a tree that only grew is followed again at once
    public void Wilt(BlockEntityHeart heart) => api.Event.RegisterCallback(_ =>
    {
        if (heart.Foot is not { } foot || !followed.TryGetValue(heart, out var tree)) return;
        followed[heart] = tree with { Vigour = Dead };
        trees = [.. followed.Values];
        Redraw(foot, heart.Height);
        api.ModLoader.GetModSystem<FallingLeaves>().Shower(foot, heart.Height);
        api.ModLoader.GetModSystem<Ripple>().Burst(foot);
        LastBreath.Begin(api, heart);
    }, 400);

    public void Leave(BlockEntityHeart heart)
    {
        if (followed.Remove(heart)) trees = [.. followed.Values];
    }

    void Redraw(BlockPos foot, int height)
    {
        const int size = GlobalConstants.ChunkSize;
        int wide = height * 2 / 3;
        var at = foot.Copy();
        for (int x = (foot.X - wide) / size; x <= (foot.X + wide) / size; x++)
            for (int z = (foot.Z - wide) / size; z <= (foot.Z + wide) / size; z++)
                for (int y = foot.Y / size; y <= (foot.Y + height) / size; y++)
                {
                    at.Set(x * size + size / 2, y * size + size / 2, z * size + size / 2);
                    if (api.World.BlockAccessor.GetChunkAtBlockPos(at) != null) api.World.BlockAccessor.MarkBlockDirty(at);
                }
    }

    static bool Ours(Block block) => block.ClimateColorMap?.StartsWith("sylvaren-", StringComparison.Ordinal) == true;

    // the distance to the top of the trunk travels where the game puts the temperature, the shade where it puts the rain
    static void Shade(TCTCache vars)
    {
        if (!Ours(vars.block)) return;
        const float none = Beat.Reach * Beat.Reach;
        float nearest = none, up = 0.5f, aside = 0.5f, vigour = 1;
        foreach (var tree in trees)
        {
            float x = vars.posX - tree.X, y = vars.posY - tree.Y, z = vars.posZ - tree.Z, far = x * x + y * y + z * z;
            if (far >= nearest || tree.Map != vars.block.ClimateColorMap) continue;
            nearest = far;
            vigour = tree.Vigour;
            up = Math.Clamp(y / tree.Tall, 0, 1);
            aside = Math.Min(1, MathF.Sqrt(x * x + z * z) / tree.Tall / 1.2f);
        }
        int steps = nearest < none ? Math.Min(255, (int)(MathF.Sqrt(nearest) * StepsPerBlock)) : 0;
        var was = vars.ColorMapData;
        // the game's frost goes by temperature, which is gone
        vars.ColorMapData = new ColorMapData(was.SeasonMapIndex, was.ClimateMapIndex, steps, (int)(255 * LeafShade.At(vars.posX, vars.posY, vars.posZ, up, aside, vigour)), false);
    }

    void Season(float dt)
    {
        var here = api.World.Player.Entity.Pos.AsBlockPos;
        moment = Math.Min((int)(api.World.Calendar.GetSeasonRel(here) * Moments), Moments - 1);
        cold = Math.Clamp((api.World.BlockAccessor.GetClimateAt(here, EnumGetClimateMode.NowValues)?.Temperature ?? 0) / WhiteAt, 0, 1);
    }

    // a tint has 32 moments of the year from top to bottom, 8 shades in each
    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        float turn = 1 - api.InWorldEllapsedMilliseconds / 1000f % Beat.Seconds / Beat.Seconds;
        frost += (cold - frost) * Math.Min(1, deltaTime / 2);
        int veil = (int)MathF.Round(frost * (LivingTint.Frosts - 1));
        var rects = api.Render.ShaderUniforms.ColorMapRects4;
        foreach (var map in maps)
        {
            var spot = api.BlockTextureAtlas.Positions[map.BlockAtlasTextureSubId];
            float wide = (spot.x2 - spot.x1) / LivingTint.Frosts / 2, row = (spot.y2 - spot.y1) / (Moments * Shades);
            int at = (map.RectIndex & 63) * 4;
            rects[at] = spot.x1 + wide * (2 * veil + turn);
            rects[at + 1] = spot.y1 + row * (moment * Shades + 0.5f);
            rects[at + 2] = wide * 255 / StepsPerBlock / Beat.Reach;
            rects[at + 3] = row * (Shades - 1);
        }
    }
}
