using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public static class EditCircle
{
    public const double Reach = 6;

    public static void Rune(IServerPlayer player, RuneEdit edit)
    {
        if (edit.Place is < 0 or >= Layout.Places || edit.Size is < 1 or > Layout.MaxSize) return;
        if (Editable(player, edit.X, edit.Y, edit.Z) is not var (circle, slot)) return;
        var figure = new Figure(edit.Strokes, edit.Marks);
        if (!figure.IsEmpty && !figure.IsValid) return;
        var before = circle.Circle.FigureAt(edit.Place);
        bool resized = circle.Circle.SetSize(edit.Place, edit.Size);
        if (before == figure && !resized) return;
        circle.Circle.SetFigure(edit.Place, figure);
        Changed(player, circle, slot, Figure.ChalkFor(before, figure));
    }

    public static void Line(IServerPlayer player, LineEdit edit)
    {
        if (Editable(player, edit.X, edit.Y, edit.Z) is not var (circle, slot)) return;
        bool changed = edit.Remove ? circle.Circle.RemoveLine(edit.A, edit.B) : circle.Circle.AddLine(edit.A, edit.B);
        if (changed) Changed(player, circle, slot, edit.Remove ? 0 : 1);
    }

    public static void Source(IServerPlayer player, SourceEdit edit)
    {
        if (Editable(player, edit.X, edit.Y, edit.Z) is not var (circle, slot)) return;
        circle.Circle.CycleSource(edit.Backwards);
        Changed(player, circle, slot, 0);
    }

    static (BlockEntityCircle, ItemSlot)? Editable(IServerPlayer player, int x, int y, int z)
    {
        var slot = player.InventoryManager.ActiveHotbarSlot;
        if (slot?.Itemstack?.Collectible.Code.Path != "chalkstick") return null;
        var pos = new BlockPos(x, y, z);
        if (player.Entity.Pos.DistanceTo(pos.ToVec3d().Add(0.5, 0, 0.5)) > Reach) return null;
        return player.Entity.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(pos) is { } circle ? (circle, slot) : null;
    }

    static void Changed(IServerPlayer player, BlockEntityCircle circle, ItemSlot slot, int chalk)
    {
        circle.MarkDirty(true);
        if (chalk > 0 && player.WorldData.CurrentGameMode != EnumGameMode.Creative && slot.Itemstack is { } stick)
            stick.Collectible.DamageItem(player.Entity.World, player.Entity, slot, chalk);
    }
}
