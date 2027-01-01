using Vintagestory.API.Common;

namespace Sylvaren;

public sealed class BlockLight(BlockEntity entity)
{
    public byte[]? Hsv { get; private set; }

    public void Set(byte[]? now)
    {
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
}
