using Sylvaren.Core.Circles;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public sealed class EmberSparks : IPointLight, IDisposable
{
    const float RisingLife = 1.1f, HoppingLife = 0.55f, FlyingLife = (float)(Ember.Flight * Kindle.Millis / 1000), CloudLife = 0.6f, SmokeLife = 1.8f, Brightest = 5, CloudHeight = 0.35f;
    const int FlyingAtOnce = 4, CloudAtOnce = 12;

    readonly ICoreClientAPI capi;
    readonly Vec3d middle;
    readonly CircleEmber ember;
    readonly float[] tint;
    readonly SimpleParticleProperties rising, hopping, flying, cloud, smoke;

    public EmberSparks(ICoreClientAPI capi, BlockPos pos, CircleEmber ember, float[] tint)
    {
        (this.capi, this.ember, this.tint) = (capi, ember, tint);
        middle = pos.ToVec3d().Add(0.5, 0.05, 0.5);
        Pos = middle.AddCopy(0, 0.5, 0);
        var (r, g, b) = Ember.Colour(tint, Ember.Warm);
        int colour = ColorUtil.ToRgba(255, (int)(r * 255), (int)(g * 255), (int)(b * 255));
        rising = Glowing(colour, RisingLife, -0.01f, 0.25f, 0.65f);
        hopping = Glowing(colour, HoppingLife, 0.35f, 0.2f, 0.45f);
        flying = Glowing(colour, FlyingLife, 0, 0.25f, 0.6f);
        cloud = Glowing(colour, CloudLife, 0, 0.3f, 0.75f);
        smoke = new(1, 1, ColorUtil.ToRgba(60, 120, 115, 110), new Vec3d(), new Vec3d(), new Vec3f(), new Vec3f(), SmokeLife, -0.01f, 0.15f, 0.3f, EnumParticleModel.Quad)
        {
            WithTerrainCollision = false,
            SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.5f),
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -60 / SmokeLife),
        };
        capi.Render.AddPointLight(this);
    }

    public Vec3f Color { get; } = new();

    public Vec3d Pos { get; }

    static SimpleParticleProperties Glowing(int colour, float life, float weight, float smallest, float biggest) =>
        new(1, 1, colour, new Vec3d(), new Vec3d(), new Vec3f(), new Vec3f(), life, weight, smallest, biggest)
        {
            VertexFlags = 200,
            WithTerrainCollision = false,
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -200 / life),
        };

    public void Throw(double done)
    {
        float light = (float)ember.LightAt(done) * Brightest;
        // the game takes blue first here
        Color.Set(tint[2] * light, tint[1] * light, tint[0] * light);
        if (ember.Somewhere(capi.World.Rand, done, 0, Ember.Hot) is var (x, z))
        {
            Spawn(rising, x, z, Any(0.08f), 0.35f + Any(0.2f), Any(0.08f));
            if (capi.World.Rand.NextDouble() < 0.4) Spawn(hopping, x, z, Any(0.5f), 1 + Any(0.3f), Any(0.5f));
        }
        if (ember.Somewhere(capi.World.Rand, done, Ember.Cold, 1) is var (ashX, ashZ)) Spawn(smoke, ashX, ashZ, Any(0.04f), 0.22f, Any(0.04f));
        var (share, width) = ember.CloudAt(done);
        if (width == 0) return;
        for (int i = 0; i < FlyingAtOnce; i++)
            if (ember.Somewhere(capi.World.Rand, done, 0, Ember.Hot) is var (fromX, fromZ)) FlyToMiddle(fromX, fromZ);
        for (int i = 0; i < CloudAtOnce * share; i++) Condense(width);
    }

    void FlyToMiddle(double x, double z) =>
        Spawn(flying, x, z, (float)-x / FlyingLife + Any(0.1f), (CloudHeight + Any(0.1f)) / FlyingLife, (float)-z / FlyingLife + Any(0.1f));

    void Condense(double width)
    {
        double angle = capi.World.Rand.NextDouble() * 2 * Math.PI, far = width * Math.Sqrt(capi.World.Rand.NextDouble()), x = Math.Cos(angle) * far, z = Math.Sin(angle) * far;
        Spawn(cloud, x, z, (float)(-z * 2), Any(0.1f), (float)(x * 2), CloudHeight + Any((float)width));
    }

    void Spawn(SimpleParticleProperties kind, double x, double z, float east, float up, float south, float height = 0)
    {
        kind.MinPos.Set(middle.X + x, middle.Y + height, middle.Z + z);
        kind.MinVelocity.Set(east, up, south);
        capi.World.SpawnParticles(kind);
    }

    float Any(float most) => (float)(capi.World.Rand.NextDouble() * 2 - 1) * most;

    public void Dispose() => capi.Render.RemovePointLight(this);
}
