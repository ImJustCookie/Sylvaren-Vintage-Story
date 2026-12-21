using System.Linq;
using Sylvaren.Core.Chalk;
using Vintagestory.API.Common;

namespace Sylvaren.Chalk;

public static class ChalkLight
{
    // the hue a temporal stick of that ink shines with
    public static byte[]? Hsv(IWorldAccessor world, ChalkInk ink, int level) =>
        world.GetItem(ChalkStick.Code(ChalkStick.Stick, ink)) is { } stick ? [stick.LightHsv[0], stick.LightHsv[1], (byte)level] : null;

    public static void Relight(BlockEntity entity, ref byte[]? shown, byte[]? now)
    {
        if (shown == now || (shown != null && now != null && shown.SequenceEqual(now))) return;
        var blocks = entity.Api.World.BlockAccessor;
        if (shown != null) blocks.RemoveBlockLight(shown, entity.Pos);
        shown = now;
        if (now != null) blocks.ExchangeBlock(entity.Block.Id, entity.Pos);
    }

    public static void Darken(BlockEntity entity, ref byte[]? shown)
    {
        if (shown != null) entity.Api.World.BlockAccessor.RemoveBlockLight(shown, entity.Pos);
        shown = null;
    }
}
