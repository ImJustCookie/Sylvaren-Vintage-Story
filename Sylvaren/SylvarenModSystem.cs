using Sylvaren.Chalk;
using Sylvaren.Commands;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace Sylvaren;

public class SylvarenModSystem : ModSystem
{
    public const string Channel = "sylvaren";
    const string SaveKey = "sylvaren:world";

    public WorldScript? Script { get; private set; }

    public WorldSave? World { get; private set; }

    HarmonyLib.Harmony? harmony;
    ICoreServerAPI? sapi;

    public override void Start(ICoreAPI api)
    {
        // singleplayer starts both sides in one process
        if (!HarmonyLib.Harmony.HasAnyPatches(Mod.Info.ModID))
        {
            harmony = new HarmonyLib.Harmony(Mod.Info.ModID);
            harmony.PatchAll(typeof(SylvarenModSystem).Assembly);
        }
        api.RegisterBlockClass("sylvaren.Chalk", typeof(BlockChalk));
        api.RegisterBlockEntityClass("sylvaren.Chalk", typeof(BlockEntityChalk));
        api.RegisterBlockClass("sylvaren.ChalkMold", typeof(BlockChalkMold));
        api.RegisterBlockEntityClass("sylvaren.ChalkMold", typeof(BlockEntityChalkMold));
        api.RegisterBlockClass("sylvaren.Circle", typeof(BlockCircle));
        api.RegisterBlockEntityClass("sylvaren.Circle", typeof(BlockEntityCircle));
        api.RegisterBlockClass("sylvaren.Heart", typeof(Tree.BlockHeart));
        api.RegisterBlockClass("sylvaren.AethornWood", typeof(Tree.BlockAethornWood));
        api.RegisterBlockEntityClass("sylvaren.Heart", typeof(Tree.BlockEntityHeart));
        api.RegisterBlockEntityClass("sylvaren.Cutting", typeof(Tree.BlockEntityCutting));
        api.RegisterItemClass("sylvaren.TreeMap", typeof(Tree.ItemTreeMap));
        api.RegisterCollectibleBehaviorClass("sylvaren.DrawChalk", typeof(DrawChalk));
        api.RegisterCollectibleBehaviorClass("sylvaren.Engrave", typeof(Tree.Engrave));
        api.RegisterEntityBehaviorClass("sylvaren.spirit", typeof(Familiar.EntityBehaviorSpirit));
        api.RegisterEntityBehaviorClass("sylvaren.paddle", typeof(Familiar.EntityBehaviorPaddle));
        _ = new Familiar.Aura(api);
        api.Network.RegisterChannel(Channel)
            .RegisterMessageType<ChalkStroke>()
            .RegisterMessageType<Meditation.FocusToggle>()
            .RegisterMessageType<RuneAtlas>()
            .RegisterMessageType<Familiar.PerchToggle>()
            .RegisterMessageType<Book.BookNote>()
            .RegisterMessageType<Meditation.Sight>()
            .RegisterMessageType<Meditation.RevealRune>()
            .RegisterMessageType<Tree.TreeDied>()
            .RegisterMessageType<Tree.HeartBroken>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        _ = new Meditation.FocusClient(api);
        _ = new Familiar.PerchClient(api);
        var book = new Book.BookClient(api);
        api.RegisterEntityRendererClass("sylvaren.familiar", typeof(Familiar.FamiliarRenderer));
        _ = new Meditation.VisionGears(api, new Meditation.VisionScreen(api));
        var mourning = new Tree.Mourning(api);
        var vision = new Meditation.VisionRenderer(api);
        api.Network.GetChannel(Channel)
            .SetMessageHandler<RuneAtlas>(atlas => new GuiDialogRuneAtlas(api, atlas).TryOpen())
            .SetMessageHandler<Meditation.Sight>(vision.Show)
            .SetMessageHandler<Tree.HeartBroken>(heart => Tree.LastBreath.Begin(api, heart))
            .SetMessageHandler<Tree.TreeDied>(_ =>
            {
                book.CloseAsTreeDied();
                mourning.Begin();
            });
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.SaveGameLoaded += () =>
        {
            SylvarenConfig.Load(api);
            LoadSpells(api);
        };
        api.Event.PlayerNowPlaying += player =>
        {
            if (Script is { } script) Book.SpellBook.ForgetWhatUpdatesDropped(player, script);
        };
        var focus = new Meditation.Focus(api);
        var channel = api.Network.GetChannel(Channel)
            .SetMessageHandler<ChalkStroke>(ChalkStrokes.Apply)
            .SetMessageHandler<Meditation.FocusToggle>(focus.Toggle)
            .SetMessageHandler<Familiar.PerchToggle>(Familiar.Perch.Toggle)
            .SetMessageHandler<Book.BookNote>(Book.SpellBook.Write);
        var visions = new Meditation.Visions(api, focus, channel);
        channel.SetMessageHandler<Meditation.RevealRune>(visions.Reveal);
        SylvarenCommands.Register(api, this, channel);
        Familiar.Summon.Register(api);
    }

    public Figure? NameOf(string uid)
    {
        if (World is not { Names: { } names } || Script is not { } script || sapi is null) return null;
        if (names.TryGetValue(uid, out var name)) return name;
        name = names[uid] = TrueName.Draw(sapi.World.Seed, uid, script, names.Values);
        sapi.WorldManager.SaveGame.StoreData(SaveKey, World.Write());
        return name;
    }

    void LoadSpells(ICoreServerAPI api)
    {
        var editions = Edition.Parse(api.Assets.Get(new AssetLocation("sylvaren", "config/editions.json")).ToText());
        var saved = api.WorldManager.SaveGame.GetData(SaveKey) is { } bytes ? WorldSave.Read(bytes) : null;
        World = WorldSave.For(api.World.Seed, editions, saved);
        api.WorldManager.SaveGame.StoreData(SaveKey, World.Write());
        Script = new WorldScript(api.World.Seed, editions[World.Edition].Exits, World.Figures);
    }

    public override void Dispose() => harmony?.UnpatchAll(Mod.Info.ModID);
}
