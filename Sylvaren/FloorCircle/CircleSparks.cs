using Sylvaren.Core.Circles;
using Sylvaren.Ritual;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public sealed class CircleSparks(ICoreClientAPI capi, BlockEntityCircle entity)
{
    const int GlowEvery = 50, ShimmerEvery = 400, WaitForSpell = 300;

    static readonly SimpleParticleProperties spark = new(2, 3, ColorUtil.ToRgba(255, 0, 255, 255), new Vec3d(), new Vec3d(), new Vec3f(-0.02f, 0.02f, -0.02f),
        new Vec3f(0.02f, 0.08f, 0.02f), 0.6f, 0, 0.15f, 0.3f);
    static readonly SimpleParticleProperties smoke = new(6, 10, ColorUtil.ToRgba(120, 90, 90, 90), new Vec3d(), new Vec3d(), new Vec3f(-0.05f, 0.05f, -0.05f),
        new Vec3f(0.05f, 0.2f, 0.05f), 1.5f, -0.01f, 0.3f, 0.6f);

    long? glowing, shimmering;
    long kindledAt;
    int castsBefore;

    public void Update()
    {
        if (entity.Kindling && glowing == null) (kindledAt, castsBefore) = (capi.ElapsedMilliseconds, entity.Circle.Casts);
        if (!entity.Kindling && glowing != null) capi.Event.RegisterCallback(_ => SmokeIfNothingCame(), WaitForSpell);
        glowing = Toggle(glowing, entity.Kindling, Glow, GlowEvery);
        shimmering = Toggle(shimmering, entity.Circle.Armed, Shimmer, ShimmerEvery);
    }

    long? Toggle(long? listener, bool on, Action tick, int every)
    {
        if (on) return listener ?? entity.RegisterGameTickListener(_ => tick(), every);
        if (listener is long id) entity.UnregisterGameTickListener(id);
        return null;
    }

    void Glow()
    {
        double done = (capi.ElapsedMilliseconds - kindledAt) / (double)Kindle.Millis;
        if (done < 0.5) RunRoundTheBorder(done * 2);
        else RunAlongTheLines((done - 0.5) * 2);
    }

    void RunRoundTheBorder(double done)
    {
        foreach (int way in (int[])[1, -1]) Spark(OnBorder(Gap.Centre(entity.Circle.Gap) + way * done * Math.PI));
    }

    void RunAlongTheLines(double done)
    {
        var flow = Flow.From(entity.Circle);
        double reached = done * (Flow.Deepest(flow) + 1);
        foreach (var ((a, b), _) in flow.TakeWhile(line => line.Depth < reached))
        {
            var (from, to) = (Layout.PlaceCentre(a), Layout.PlaceCentre(b));
            double along = capi.World.Rand.NextDouble();
            Spark((from.X + (to.X - from.X) * along, from.Z + (to.Z - from.Z) * along));
        }
    }

    void Spark((double X, double Z) at)
    {
        spark.MinPos = InWorld(at);
        capi.World.SpawnParticles(spark);
    }

    void SmokeIfNothingCame()
    {
        if (entity.Kindling || entity.Circle.Armed || entity.Circle.Casts != castsBefore) return;
        smoke.MinPos = InWorld(OnBorder(Gap.Centre(entity.Circle.Gap))).Add(-0.3, 0, -0.3);
        smoke.AddPos = new Vec3d(0.6, 0.1, 0.6);
        capi.World.SpawnParticles(smoke);
    }

    void Shimmer() => capi.World.SpawnParticles(new SimpleParticleProperties(2, 4, ColorUtil.ToRgba(255, 0, 255, 255), entity.Pos.ToVec3d().Add(-1, 0.05, -1), entity.Pos.ToVec3d().Add(2, 0.1, 2),
        new Vec3f(0, 0.05f, 0), new Vec3f(0, 0.25f, 0), 1.5f, -0.02f, 0.15f, 0.3f));

    static (double X, double Z) OnBorder(double angle) => Geometry.OnCircle((Layout.Centre, Layout.Centre), Gap.RadiusOfBorder, angle);

    Vec3d InWorld((double X, double Z) at) => new(entity.Pos.X - 1 + at.X / Layout.VoxelsPerBlock, entity.Pos.Y + 0.05, entity.Pos.Z - 1 + at.Z / Layout.VoxelsPerBlock);
}
