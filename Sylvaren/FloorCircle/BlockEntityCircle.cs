using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Chalk;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public class BlockEntityCircle : BlockEntity, ITexPositionSource
{
    const double Approach = 3;

    CircleRenderer? renderer;
    (double From, double To)? traced;
    long kindledAt;
    int castsBefore;
    static readonly SimpleParticleProperties spark = new(2, 3, ColorUtil.ToRgba(255, 0, 255, 255), new Vec3d(), new Vec3d(), new Vec3f(-0.02f, 0.02f, -0.02f),
        new Vec3f(0.02f, 0.08f, 0.02f), 0.6f, 0, 0.15f, 0.3f);
    static readonly SimpleParticleProperties smoke = new(6, 10, ColorUtil.ToRgba(120, 90, 90, 90), new Vec3d(), new Vec3d(), new Vec3f(-0.05f, 0.05f, -0.05f),
        new Vec3f(0.05f, 0.2f, 0.05f), 1.5f, -0.01f, 0.3f, 0.6f);
    HashSet<string>? present;
    long? glowing, shimmering;
    byte[]? shown;

    public byte[]? Light => shown;

    public void Relight() => ChalkLight.Relight(this, ref shown, ChalkLight.Hsv(Api.World, Circle.BorderInk, ChalkGlow.Circle));

    public void Darken() => ChalkLight.Darken(this, ref shown);
    readonly ItemStack?[] offerings = new ItemStack?[Layout.Places];
    readonly MeshData?[] offeringMeshes = new MeshData?[Layout.Places];
    Item? tesselating;

    public Circle Circle { get; private set; } = new();

    public bool Kindling { get; set; }

    public IReadOnlyDictionary<int, string> Offered =>
        Enumerable.Range(0, Layout.Places).Where(p => offerings[p] != null).ToDictionary(p => p, p => offerings[p]!.Collectible.Code.ToString());

    public int? PlaceAt(BlockSelection selection)
    {
        var (x, z) = GridAt(selection);
        return Layout.PlaceAt(x, z);
    }

    public (double X, double Z) GridAt(BlockSelection selection) =>
        ((selection.Position.X + selection.HitPosition.X - (Pos.X - 1)) * 16, (selection.Position.Z + selection.HitPosition.Z - (Pos.Z - 1)) * 16);

    public void Offer(IPlayer player, ItemSlot hand, int place)
    {
        if (offerings[place] is { } laid)
        {
            if (!player.InventoryManager.TryGiveItemstack(laid)) Api.World.SpawnItemEntity(laid, Pos.ToVec3d().Add(0.5, 0.1, 0.5));
            offerings[place] = null;
        }
        else if (!hand.Empty && !Circle.FigureAt(place).IsEmpty && !Spell.WornOut(Circle))
        {
            offerings[place] = hand.TakeOut(1);
            hand.MarkDirty();
        }
        else return;
        MarkDirty(true);
    }

    public void Burn(IEnumerable<int> places)
    {
        foreach (int place in places) offerings[place] = null;
        MarkDirty(true);
    }

    public void MoveOffering(int from, int to) => (offerings[from], offerings[to]) = (offerings[to], offerings[from]);

    public void DropLoose()
    {
        for (int place = 0; place < Layout.Places; place++)
            if (offerings[place] is { } laid && Circle.FigureAt(place).IsEmpty) Drop(place, laid);
    }

    void Drop(int place, ItemStack laid)
    {
        Api.World.SpawnItemEntity(laid, Pos.ToVec3d().Add(0.5, 0.1, 0.5));
        offerings[place] = null;
        MarkDirty(true);
    }

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        RegisterDelayedCallback(_ => Relight(), 0);
        if (api.Side == EnumAppSide.Server)
        {
            // a kindling cut short by a restart
            Kindling = false;
            RegisterGameTickListener(_ => Watch(), 250);
        }
        if (api is not ICoreClientAPI capi) return;
        Listen(capi);
        renderer = new CircleRenderer(capi, Pos);
        Redraw();
        UpdateMeshes(capi);
    }

    public bool Under(Entity entity) => Outside(entity) is (0, 0);

    public void Preview((double From, double To)? stroke)
    {
        traced = stroke;
        Redraw();
    }

    void Listen(ICoreClientAPI capi)
    {
        glowing = Toggle(glowing, Kindling, () => RegisterGameTickListener(_ => Glow(capi), 50));
        shimmering = Toggle(shimmering, Circle.Armed, () => RegisterGameTickListener(_ => Shimmer(), 400));
    }

    long? Toggle(long? listener, bool on, Func<long> start)
    {
        if (on) return listener ?? start();
        if (listener is long id) UnregisterGameTickListener(id);
        return null;
    }

    void Redraw() => renderer?.Update(Circle, new CircleView(null, null, 0, false, default, false, traced, Kindling));

    (double X, double Z) GridToWorld(double x, double z) => (Pos.X - 1 + x / 16, Pos.Z - 1 + z / 16);

    // round the border from the gap, then in along the lines
    void Glow(ICoreClientAPI capi)
    {
        double t = (capi.ElapsedMilliseconds - kindledAt) / (double)Ritual.Kindle.Millis;
        if (t < 0.5)
        {
            double angle = t * 2 * Math.PI;
            foreach (double sign in new[] { 1.0, -1.0 })
            {
                double a = Gap.Centre(Circle.Gap) + sign * angle;
                var (x, z) = GridToWorld(Layout.Centre + Math.Cos(a) * Gap.Radius, Layout.Centre + Math.Sin(a) * Gap.Radius);
                Spark(capi, x, z);
            }
            return;
        }
        var flow = Flow.From(Circle);
        double reached = (t - 0.5) * 2 * (Flow.Deepest(flow) + 1);
        foreach (var ((a, b), depth) in flow)
        {
            if (depth >= reached) break;
            var (ax, az) = Layout.PlaceCentre(a);
            var (bx, bz) = Layout.PlaceCentre(b);
            double along = capi.World.Rand.NextDouble();
            var (x, z) = GridToWorld(ax + (bx - ax) * along, az + (bz - az) * along);
            Spark(capi, x, z);
        }
    }

    void Spark(ICoreClientAPI capi, double x, double z)
    {
        spark.MinPos = new Vec3d(x, Pos.Y + 0.05, z);
        capi.World.SpawnParticles(spark);
    }

    void Fizzle(ICoreClientAPI capi)
    {
        double a = Gap.Centre(Circle.Gap);
        var (x, z) = GridToWorld(Layout.Centre + Math.Cos(a) * Gap.Radius, Layout.Centre + Math.Sin(a) * Gap.Radius);
        smoke.MinPos = new Vec3d(x - 0.3, Pos.Y + 0.05, z - 0.3);
        smoke.AddPos = new Vec3d(0.6, 0.1, 0.6);
        capi.World.SpawnParticles(smoke);
    }

    // how far from the circle's nine blocks, flat; null when well above or below them
    (double X, double Z)? Outside(Entity entity)
    {
        double dy = entity.Pos.Y - Pos.Y;
        if (dy < -0.5 || dy > 2) return null;
        return (Math.Max(Math.Abs(entity.Pos.X - Pos.X - 0.5) - 1.5, 0), Math.Max(Math.Abs(entity.Pos.Z - Pos.Z - 0.5) - 1.5, 0));
    }

    // fires on whoever comes in, never on someone already there when it was armed
    void Watch()
    {
        if (!Circle.Armed)
        {
            present = null;
            return;
        }
        var now = new HashSet<string>();
        foreach (var player in Api.World.AllOnlinePlayers)
        {
            if (player.Entity is not { } entity || Outside(entity) is not var (ox, oz)) continue;
            bool on = ox == 0 && oz == 0;
            if (Circle.Trigger == Trigger.Step ? on : !on && Math.Sqrt(ox * ox + oz * oz) <= Approach) now.Add(player.PlayerUID);
        }
        // whoever stands there when it is armed is already present
        var arrived = present == null ? null : now.Except(present).FirstOrDefault();
        present = now;
        if (arrived != null && Circle.Trigger != Trigger.Now) Ritual.Release.Cast(Api, this, Api.World.PlayerByUid(arrived));
    }

    void Shimmer()
    {
        var motes = new SimpleParticleProperties(2, 4, ColorUtil.ToRgba(255, 0, 255, 255), Pos.ToVec3d().Add(-1, 0.05, -1), Pos.ToVec3d().Add(2, 0.1, 2),
            new Vec3f(0, 0.05f, 0), new Vec3f(0, 0.25f, 0), 1.5f, -0.02f, 0.15f, 0.3f);
        Api.World.SpawnParticles(motes);
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetBytes("circle", Circle.ToBytes());
        tree.SetBool("kindling", Kindling);
        for (int place = 0; place < Layout.Places; place++)
            if (offerings[place] is { } laid) tree.SetItemstack("offering" + place, laid);
            else tree.RemoveAttribute("offering" + place);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        bool was = Kindling;
        Circle = Circle.FromBytes(tree.GetBytes("circle") ?? []);
        Kindling = tree.GetBool("kindling");
        for (int place = 0; place < Layout.Places; place++)
        {
            offerings[place] = tree.GetItemstack("offering" + place);
            offerings[place]?.ResolveBlockOrItem(worldForResolving);
        }
        if (Api is not ICoreClientAPI capi) return;
        if (Kindling && !was)
        {
            kindledAt = capi.ElapsedMilliseconds;
            castsBefore = Circle.Casts;
        }
        // the server says nothing when it fails, the circle just stays open
        if (was && !Kindling) capi.Event.RegisterCallback(_ =>
        {
            if (!Kindling && !Circle.Armed && Circle.Casts == castsBefore) Fizzle(capi);
        }, 300);
        if (renderer != null)
        {
            Listen(capi);
            Relight();
        }
        Redraw();
        UpdateMeshes(capi);
        capi.OpenedGuis.OfType<GuiDialogCircle>().FirstOrDefault(dialog => dialog.BlockEntityPosition == Pos)?.Refresh();
    }

    public override void OnReceivedClientPacket(IPlayer fromPlayer, int packetid, byte[] data)
    {
        base.OnReceivedClientPacket(fromPlayer, packetid, data);
        if (fromPlayer is not IServerPlayer player || !Api.World.Claims.TryAccess(player, Pos, EnumBlockAccessFlags.BuildOrBreak)) return;
        if (packetid is Ritual.Kindle.Close or Ritual.Kindle.Open) Ritual.Kindle.Receive(player, this, packetid);
        else EditCircle.Receive(player, this, packetid, data);
    }

    public override void OnBlockBroken(IPlayer? byPlayer = null)
    {
        base.OnBlockBroken(byPlayer);
        for (int place = 0; place < Layout.Places; place++)
            if (offerings[place] is { } laid) Drop(place, laid);
    }

    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
    {
        foreach (var mesh in offeringMeshes)
            if (mesh != null) mesher.AddMeshData(mesh);
        return base.OnTesselation(mesher, tesselator);
    }

    // the terrain mesh needs item textures in the block atlas, like vanilla shelves
    void UpdateMeshes(ICoreClientAPI capi)
    {
        for (int place = 0; place < Layout.Places; place++)
        {
            offeringMeshes[place] = null;
            if (offerings[place] is not { } laid) continue;
            MeshData mesh;
            tesselating = laid.Item;
            if (laid.Class == EnumItemClass.Block) capi.Tesselator.TesselateBlock(laid.Block, out mesh);
            else capi.Tesselator.TesselateItem(laid.Item, out mesh, this);
            var (x, z) = Layout.PlaceCentre(place);
            mesh.Scale(new Vec3f(0.5f, 0, 0.5f), 0.4f, 0.4f, 0.4f);
            mesh.Translate((float)(x / 16 - 1.5), 0.01f, (float)(z / 16 - 1.5));
            offeringMeshes[place] = mesh;
        }
    }

    public Size2i AtlasSize => ((ICoreClientAPI)Api).BlockTextureAtlas.Size;

    public TextureAtlasPosition? this[string textureCode]
    {
        get
        {
            var capi = (ICoreClientAPI)Api;
            var textures = tesselating?.Textures;
            var path = textures != null && (textures.TryGetValue(textureCode, out var texture) || textures.TryGetValue("all", out texture))
                ? texture.Baked?.BakedName ?? texture.Base
                : new AssetLocation(textureCode);
            if (capi.BlockTextureAtlas[path] is { } known) return known;
            var asset = capi.Assets.TryGet(path.Clone().WithPathPrefixOnce("textures/").WithPathAppendixOnce(".png"));
            if (asset == null) return null;
            capi.BlockTextureAtlas.GetOrInsertTexture(path, out _, out var inserted, () => asset.ToBitmap(capi));
            return inserted;
        }
    }

    public override void OnBlockRemoved()
    {
        base.OnBlockRemoved();
        renderer?.Dispose();
    }

    public override void OnBlockUnloaded()
    {
        base.OnBlockUnloaded();
        renderer?.Dispose();
    }

    public static BlockEntityCircle? At(IWorldAccessor world, BlockPos clicked)
    {
        string path = world.BlockAccessor.GetBlock(clicked).Code?.Path ?? "";
        if (path != "circle" && !path.StartsWith("multiblock-")) return null;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (world.BlockAccessor.GetBlockEntity<BlockEntityCircle>(clicked.AddCopy(dx, 0, dz)) is { } circle) return circle;
        return null;
    }
}
