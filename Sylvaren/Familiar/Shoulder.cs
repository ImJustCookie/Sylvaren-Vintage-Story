using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Sylvaren.Familiar;

public sealed class Shoulder : IDisposable
{
    const float Side = 0.3f;
    const float BelowEyes = 0.3f;
    // a bit behind the arm so the tail hangs down the back
    const float Back = 2.5f;
    const float FlameEvery = 0.15f;

    readonly ICoreClientAPI capi;
    readonly EntityPlayer carrier;
    readonly AnimationUtil anim;
    readonly Vec3d at = new();
    readonly float[] transform = Mat4f.Create();
    readonly float size;
    readonly float offsetX;
    readonly SimpleParticleProperties sparks = EntityBehaviorFlame.Sparks();
    readonly Vec3d body = new();
    readonly ILoadedSound? crackle;
    float wait;
    Shape? anchorOf;
    Vec3f? anchor;

    Shoulder(ICoreClientAPI capi, EntityPlayer carrier, string form, EntityProperties type, Shape shape)
    {
        this.capi = capi;
        this.carrier = carrier;
        size = type.Client.Size;
        offsetX = type.Client.Shape.offsetX;
        anim = new AnimationUtil(capi, at);
        anim.InitializeShapeAndAnimator("sylvaren-shoulder-" + form, shape, new Skin(capi, type.Client.Textures), new Vec3f(), out _);
        var rgb = Perch.Flame(capi, form)?["sparkColor"].AsArray<int>() is { Length: 3 } c ? c : [255, 170, 40];
        sparks.Color = ColorUtil.ToRgba(255, rgb[0], rgb[1], rgb[2]);
        crackle = capi.World.LoadSound(new SoundParams(EntityBehaviorFlame.Burn) { ShouldLoop = true, DisposeOnFinish = false, Position = carrier.Pos.XYZ.ToVec3f(), Range = 12, Volume = 0.35f });
        crackle?.Start();
        anim.StartAnimation(new AnimationMetaData { Code = form + "_mounted", Animation = form + "_mounted" }.Init());
    }

    public static Shoulder? Of(ICoreClientAPI capi, EntityPlayer carrier, string form)
    {
        if (capi.World.GetEntityType(new AssetLocation("sylvaren", "familiar-" + form)) is not { Client.Shape: { } composite } type) return null;
        var path = composite.Base.CopyWithPath("shapes/" + composite.Base.Path + ".json");
        return Shape.TryGet(capi, path) is { } shape ? new Shoulder(capi, carrier, form, type, shape) : null;
    }

    public void Place(float dt)
    {
        if (anim.renderer is not { } renderer) return;
        var me = capi.World.Player;
        bool shown = carrier != me.Entity || me.CameraMode != EnumCameraMode.FirstPerson;
        renderer.ShouldRender = shown;
        at.Set(carrier.Pos.X, carrier.Pos.InternalY, carrier.Pos.Z);
        Mat4f.Identity(transform);
        if (!OnShoulderBone()) BesideEyes();
        body.Set(at.X + transform[12], at.Y + transform[13], at.Z + transform[14]);
        crackle?.SetPosition((float)body.X, (float)body.Y, (float)body.Z);
        if (shown && (wait -= dt) <= 0)
        {
            wait = FlameEvery;
            sparks.MinPos.Set(body.X - 0.15, body.Y, body.Z - 0.15);
            sparks.AddPos.Set(0.3, 0.05, 0.3);
            capi.World.SpawnParticles(sparks);
        }
        Mat4f.Scale(transform, transform, size, size, size);
        Mat4f.Translate(transform, transform, -0.5f + offsetX, 0, -0.5f);
        renderer.CustomTransform = transform;
    }

    bool OnShoulderBone()
    {
        if (carrier.Properties.Client.Renderer is not EntityShapeRenderer body || Anchor() is not { } point) return false;
        if (carrier.AnimManager?.Animator?.GetPosebyName("UpperTorso") is not { AnimModelMatrix: { } torso }) return false;
        var cam = capi.World.Player.Entity.CameraPos;
        Mat4f.Translate(transform, transform, (float)(cam.X - at.X), (float)(cam.Y - at.Y), (float)(cam.Z - at.Z));
        Mat4f.Mul(transform, transform, body.ModelMat);
        Mat4f.Mul(transform, transform, torso);
        Mat4f.Translate(transform, transform, point.X, point.Y, point.Z);
        // the body may be scaled by its model, the familiar keeps its own size
        float scale = 1 / MathF.Sqrt(transform[0] * transform[0] + transform[1] * transform[1] + transform[2] * transform[2]);
        Mat4f.Scale(transform, transform, scale, scale, scale);
        return true;
    }

    Vec3f? Anchor()
    {
        var model = carrier.Properties.Client.LoadedShapeForEntity;
        if (model == anchorOf) return anchor;
        anchorOf = model;
        anchor = null;
        if (model?.GetElementByName("UpperTorso") is { From: { } from, To: { } to } && model.GetElementByName("UpperArmL") is { From: { } armFrom, To: { } armTo })
            anchor = new Vec3f((float)((armFrom[0] + armTo[0]) / 2 + Back) / 16, (float)(to[1] - from[1]) / 16, (float)((armFrom[2] + armTo[2]) / 2) / 16);
        return anchor;
    }

    void BesideEyes()
    {
        Mat4f.Translate(transform, transform, 0, (float)carrier.Properties.EyeHeight - BelowEyes, 0);
        Mat4f.RotateY(transform, transform, carrier.BodyYaw);
        Mat4f.Translate(transform, transform, Side, 0, 0);
        Mat4f.RotateY(transform, transform, MathF.PI / 2);
    }

    public void Dispose()
    {
        anim.Dispose();
        crackle?.Stop();
        crackle?.Dispose();
    }

    sealed class Skin(ICoreClientAPI capi, IDictionary<string, CompositeTexture> textures) : ITexPositionSource
    {
        public Size2i AtlasSize => capi.EntityTextureAtlas.Size;

        public TextureAtlasPosition this[string code] =>
            textures.TryGetValue(code, out var texture) && texture.Baked != null
                ? capi.EntityTextureAtlas.Positions[texture.Baked.TextureSubId]
                : capi.EntityTextureAtlas.UnknownTexturePosition;
    }
}
