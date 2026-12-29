using ProtoBuf;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class Bond
{
    public string Uid = "";
    public int X;
    public int Y;
    public int Z;
    public string Color = "";

    public bool IsWith(BlockPos foot) => X == foot.X && Y == foot.InternalY && Z == foot.Z;
}

[ProtoContract]
public class TreeDied
{
}

public class Bonds : ModSystem
{
    const string BondsKey = "sylvaren:bonds", MourningKey = "sylvaren:mourning", Attribute = "sylvaren:bond";

    const float Pain = 3;

    readonly List<Bond> bonds = [];

    readonly HashSet<string> toMourn = [];
    readonly Dictionary<string, long> heldUntil = [];

    ICoreServerAPI api = null!;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        this.api = api;
        api.Event.SaveGameLoaded += () =>
        {
            bonds.AddRange(api.WorldManager.SaveGame.GetData<List<Bond>>(BondsKey) ?? []);
            toMourn.UnionWith(api.WorldManager.SaveGame.GetData<List<string>>(MourningKey) ?? []);
        };
        api.Event.GameWorldSave += () =>
        {
            api.WorldManager.SaveGame.StoreData(BondsKey, bonds);
            api.WorldManager.SaveGame.StoreData(MourningKey, toMourn.ToList());
        };
        api.Event.PlayerNowPlaying += player =>
        {
            Tell(player);
            if (toMourn.Remove(player.PlayerUID)) Mourn(player);
        };
    }

    public static (string Color, Figure Name)? BondOf(Entity player) =>
        player.WatchedAttributes.GetTreeAttribute(Attribute) is { } bond ? (bond.GetString("color"), new((ushort)bond.GetInt("strokes"), (uint)bond.GetInt("marks"))) : null;

    public static bool MayCarve(IPlayer player, BlockEntityHeart heart) => heart.Name.IsEmpty || BondOf(player.Entity)?.Name == heart.Name;

    public bool IsTaken(BlockPos foot) => bonds.Any(bond => bond.IsWith(foot));

    public bool Bind(IServerPlayer player, BlockEntityHeart heart)
    {
        if (heart.Foot is not { } foot || IsTaken(foot) || bonds.Any(bond => bond.Uid == player.PlayerUID)) return false;
        if (api.ModLoader.GetModSystem<SylvarenModSystem>().NameOf(player.PlayerUID) is not { } name) return false;
        bonds.Add(new() { Uid = player.PlayerUID, X = foot.X, Y = foot.InternalY, Z = foot.Z, Color = heart.Block.Variant["color"] });
        toMourn.Remove(player.PlayerUID);
        heart.BeNamed(name);
        Tell(player);
        return true;
    }

    public void Died(BlockPos foot)
    {
        if (bonds.Find(bond => bond.IsWith(foot)) is not { } bond) return;
        bonds.Remove(bond);
        if (api.World.PlayerByUid(bond.Uid) is IServerPlayer { ConnectionState: EnumClientState.Playing } player)
        {
            Tell(player);
            Mourn(player);
        }
        else toMourn.Add(bond.Uid);
    }

    public bool FreeTreeOf(IServerPlayer player)
    {
        if (bonds.Find(bond => bond.Uid == player.PlayerUID) is not { } bond) return false;
        bonds.Remove(bond);
        api.ModLoader.GetModSystem<Felling>().HeartOf(bond)?.BeNamed(default);
        Tell(player);
        return true;
    }

    void Mourn(IServerPlayer player)
    {
        api.Network.GetChannel(SylvarenModSystem.Channel).SendPacket(new TreeDied(), player);
        if (!player.Entity.Alive) return;
        player.Entity.AnimManager.StartAnimation(Mourning.Gesture);
        Wound.Hurt(player, Pain);
        HoldStill(player, Grief.Seconds);
    }

    public void HoldStill(IServerPlayer player, float seconds)
    {
        long until = player.Entity.World.ElapsedMilliseconds + (long)(seconds * 1000);
        if (until <= heldUntil.GetValueOrDefault(player.PlayerUID)) return;
        heldUntil[player.PlayerUID] = until;
        player.Entity.Stats.Set("walkspeed", Attribute, -1);
        api.Event.RegisterCallback(_ =>
        {
            if (heldUntil[player.PlayerUID] == until) player.Entity?.Stats.Remove("walkspeed", Attribute);
        }, (int)(seconds * 1000));
    }

    void Tell(IServerPlayer player)
    {
        var watched = player.Entity.WatchedAttributes;
        if (bonds.Find(bond => bond.Uid == player.PlayerUID) is not { } bond || api.ModLoader.GetModSystem<SylvarenModSystem>().NameOf(bond.Uid) is not { } name)
        {
            if (watched.HasAttribute(Attribute)) watched.RemoveAttribute(Attribute);
            return;
        }
        var told = new TreeAttribute();
        told.SetString("color", bond.Color);
        told.SetInt("strokes", name.Strokes);
        told.SetInt("marks", unchecked((int)name.Marks));
        watched[Attribute] = told;
        watched.MarkPathDirty(Attribute);
    }
}
