using System;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// a few dark beats over all the player sees, wherever they are
public sealed class Mourning(ICoreClientAPI capi) : IRenderer
{
    const float Darkest = 0.85f;
    const int Veil = 32;

    readonly Vec4f shade = new(1, 1, 1, 0);
    LoadedTexture? veil;
    float seconds;

    // under the hotbar and the windows
    public double RenderOrder => 0;
    public int RenderRange => 0;

    public void Begin()
    {
        if (veil != null) Dispose();
        seconds = 0;
        // the middle stays a little clearer
        var pixels = new int[Veil * Veil];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = (i % Veil + 0.5f) / Veil * 2 - 1, y = (i / Veil + 0.5f) / Veil * 2 - 1;
            pixels[i] = (int)(255 * Math.Min(1, 0.62f + 0.3f * (x * x + y * y))) << 24;
        }
        veil = new LoadedTexture(capi) { Width = Veil, Height = Veil };
        capi.Render.LoadOrUpdateTextureFromRgba(pixels, true, 0, ref veil);
        capi.Event.RegisterRenderer(this, EnumRenderStage.Ortho, "sylvaren-mourning");
        Thud();
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        int before = (int)(seconds / Grief.Every);
        seconds += deltaTime;
        if (seconds > Grief.Seconds)
        {
            Dispose();
            return;
        }
        if ((int)(seconds / Grief.Every) is var beat && beat > before && beat < Grief.Beats) Thud();
        shade.A = Darkest * Grief.At(seconds);
        capi.Render.Render2DTexture(veil!.TextureId, 0, 0, capi.Render.FrameWidth, capi.Render.FrameHeight, 10, shade);
    }

    void Thud() => capi.World.PlaySoundAt(new AssetLocation("game:sounds/thud"), capi.World.Player.Entity, null, false, 8);

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Ortho);
        veil?.Dispose();
        veil = null;
    }
}
