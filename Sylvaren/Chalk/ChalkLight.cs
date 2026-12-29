using Sylvaren.Core.Chalk;
using Vintagestory.API.Common;

namespace Sylvaren.Chalk;

public sealed class ChalkLight(BlockEntity entity)
{
    public byte[]? Hsv { get; private set; }

    public void Set((ChalkInk Ink, int Level)? glow)
    {
        var now = glow is var (ink, level) ? HsvOfMagicStick(ink, level) : null;
        if (now == Hsv || (now != null && Hsv != null && now.SequenceEqual(Hsv))) return;
        TurnOff();
        Hsv = now;
        if (now != null) entity.Api.World.BlockAccessor.ExchangeBlock(entity.Block.Id, entity.Pos);
    }

    public void TurnOff()
    {
        if (Hsv != null) entity.Api.World.BlockAccessor.RemoveBlockLight(Hsv, entity.Pos);
        Hsv = null;
    }

    byte[]? HsvOfMagicStick(ChalkInk ink, int level) =>
        entity.Api.World.GetItem(ChalkStick.Code(ChalkStick.Stick, ink)) is { } stick ? [stick.LightHsv[0], stick.LightHsv[1], (byte)level] : null;
}
