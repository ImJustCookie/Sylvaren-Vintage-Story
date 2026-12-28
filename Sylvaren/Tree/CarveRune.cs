using System;
using System.IO;
using ProtoBuf;
using Sylvaren.Core.Runes;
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
    public int Place;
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
        if (carving.Place < 0 || carving.Place >= heart.Runes.Places.Count || !figure.IsEmpty && !figure.IsValid || figure == heart.Runes[carving.Place]) return;
        var place = heart.PlaceOf(heart.Runes.Places[carving.Place]);
        if (!HasTools(player) || !CanReach(player, place) || !player.Entity.World.Claims.TryAccess(player, place.AsBlockPos, EnumBlockAccessFlags.BuildOrBreak))
        {
            // the player already sees it carved
            heart.MarkDirty();
            return;
        }
        int cuts = Math.Max(1, Figure.ChalkFor(heart.Runes[carving.Place], figure));
        heart.Carve(carving.Place, figure);
        player.Entity.World.PlaySoundAt(new AssetLocation(figure.IsEmpty ? "game:sounds/player/scrape" : "game:sounds/block/wood-tool"), place.X, place.Y, place.Z, player, true, 16);
        var slot = player.InventoryManager.ActiveHotbarSlot;
        if (player.WorldData.CurrentGameMode != EnumGameMode.Creative) slot.Itemstack?.Collectible.DamageItem(player.Entity.World, player.Entity, slot, cuts);
    }

    static bool CanReach(IServerPlayer player, Vec3d place) =>
        player.Entity.Pos.XYZ.AddCopy(player.Entity.LocalEyePos).DistanceTo(place) <= player.WorldData.PickingRange + Slack;
}
