using Sylvaren.Core.Chalk;
using Vintagestory.API.Common;

namespace Sylvaren.Chalk;

public static class ChalkLight
{
    public static byte[]? HsvOf(IWorldAccessor world, (ChalkInk Ink, int Level)? glow) =>
        glow is var (ink, level) && world.GetItem(ChalkStick.Code(ChalkStick.Stick, ink)) is { } stick ? [stick.LightHsv[0], stick.LightHsv[1], (byte)level] : null;
}
