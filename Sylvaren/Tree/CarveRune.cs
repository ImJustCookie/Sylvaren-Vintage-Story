using System;
using System.IO;
using ProtoBuf;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace Sylvaren.Tree;

// a player's chisel in the bark of an aethorn, the whole rune each time
[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class CarveRune
{
    public const int Packet = 1;
    public int X;
    public int Y;
    public int Z;
    public int Side;
    public ushort Strokes;
    public uint Marks;

    // the player may have moved a little since
    const double Slack = 2;

    public static bool HasTools(IPlayer player) =>
        player.InventoryManager.ActiveTool == EnumTool.Chisel && (player.InventoryManager.OffhandTool == EnumTool.Hammer || player.WorldData.CurrentGameMode == EnumGameMode.Creative);

    public static void Receive(IServerPlayer player, BlockEntityHeart heart, byte[] data)
    {
        CarveRune carving;
        try
        {
            carving = SerializerUtil.Deserialize<CarveRune>(data);
        }
        catch (Exception e) when (e is ProtoException or InvalidOperationException or EndOfStreamException)
        {
            return;
        }
        var figure = new Figure(carving.Strokes, carving.Marks);
        if (carving.Side < 0 || carving.Side >= BarkFace.Sides.Count || !figure.IsEmpty && !figure.IsValid) return;
        var face = new BarkFace((carving.X, carving.Y, carving.Z), carving.Side);
        var before = heart.Runes[face];
        if (figure == before) return;
        var middle = heart.MiddleOf(face);
        var pos = heart.Foot!.AddCopy(face.At.X, face.At.Y, face.At.Z);
        if (!CanReach(player, middle) || !heart.IsBark(face) || !heart.IsWithinReach(pos) || !HasTools(player) || !Bonds.MayCarve(player, heart) || before.IsEmpty && heart.Runes.IsFull
            || !player.Entity.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak))
        {
            // the player already sees it carved
            heart.MarkDirty();
            return;
        }
        int cuts = Math.Max(1, Figure.ChalkFor(before, figure));
        heart.Carve(face, figure);
        player.Entity.World.PlaySoundAt(new AssetLocation(Figure.ChalkFor(before, figure) == 0 ? "game:sounds/player/scrape" : "game:sounds/block/wood-tool"), middle.X, middle.Y, middle.Z, player, true, 16);
        var slot = player.InventoryManager.ActiveHotbarSlot;
        if (player.WorldData.CurrentGameMode != EnumGameMode.Creative) slot.Itemstack?.Collectible.DamageItem(player.Entity.World, player.Entity, slot, cuts);
    }

    static bool CanReach(IServerPlayer player, Vec3d at) =>
        player.Entity.Pos.XYZ.AddCopy(player.Entity.LocalEyePos).DistanceTo(at) <= player.WorldData.PickingRange + Slack;
}
