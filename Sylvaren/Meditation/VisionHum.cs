using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Meditation;

sealed class VisionHum(ICoreClientAPI capi) : IDisposable
{
    static readonly AssetLocation loop = new("game:sounds/effect/translocate-idle");
    ILoadedSound? sound;
    float level;

    public void RiseTo(float wanted, float deltaTime)
    {
        level += Math.Clamp(wanted - level, -deltaTime * 4, deltaTime * 4);
        if (level <= 0.01f)
        {
            if (sound is { IsPlaying: true }) sound.Stop();
            return;
        }
        sound ??= capi.World.LoadSound(new SoundParams(loop) { ShouldLoop = true, DisposeOnFinish = false, RelativePosition = true, Position = new Vec3f(), Volume = 0 });
        if (sound == null) return;
        if (!sound.IsPlaying) sound.Start();
        sound.SetVolume(0.3f * level);
        sound.SetPitch(0.7f + 0.8f * level);
    }

    public void Dispose()
    {
        sound?.Stop();
        sound?.Dispose();
    }
}
