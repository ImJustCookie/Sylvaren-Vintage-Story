using System.Text.Json;
using Sylvaren.Chalk;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;
using Sylvaren.FloorCircle;
using Sylvaren.Ritual;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace Sylvaren;

public class SylvarenModSystem : ModSystem
{
    public const string Channel = "sylvaren";
    const string PicksKey = "sylvaren:spellpicks";

    public WorldScript? Script { get; private set; }

    public Edition? Edition { get; private set; }

    public SpellPicks? Picks { get; private set; }

    HarmonyLib.Harmony? harmony;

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
        api.RegisterCollectibleBehaviorClass("sylvaren.DrawChalk", typeof(DrawChalk));
        api.RegisterEntityBehaviorClass("sylvaren.spirit", typeof(Familiar.EntityBehaviorSpirit));
        api.RegisterEntityBehaviorClass("sylvaren.paddle", typeof(Familiar.EntityBehaviorPaddle));
        _ = new Familiar.Aura(api);
        api.Network.RegisterChannel(Channel).RegisterMessageType<ChalkStroke>().RegisterMessageType<FocusToggle>().RegisterMessageType<RuneAtlas>().RegisterMessageType<Familiar.PerchToggle>().RegisterMessageType<Book.BookNote>().RegisterMessageType<Meditation.Sight>().RegisterMessageType<Meditation.RevealRune>();
    }

    public override void StartClientSide(ICoreClientAPI api)
    {
        _ = new FocusClient(api);
        _ = new Familiar.PerchClient(api);
        _ = new Book.BookClient(api);
        api.RegisterEntityRendererClass("sylvaren.familiar", typeof(Familiar.FamiliarRenderer));
        _ = new Meditation.VisionGears(api, new Meditation.VisionScreen(api));
        var vision = new Meditation.VisionRenderer(api);
        api.Network.GetChannel(Channel).SetMessageHandler<RuneAtlas>(atlas => new GuiDialogRuneAtlas(api, atlas).TryOpen()).SetMessageHandler<Meditation.Sight>(vision.Show);
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        api.Event.SaveGameLoaded += () =>
        {
            SylvarenConfig.Load(api);
            LoadSpells(api);
        };
        var focus = new Focus(api);
        var channel = api.Network.GetChannel(Channel).SetMessageHandler<ChalkStroke>(ChalkStrokes.Apply).SetMessageHandler<FocusToggle>(focus.Toggle).SetMessageHandler<Familiar.PerchToggle>(Familiar.Perch.Toggle).SetMessageHandler<Book.BookNote>(Book.SpellBook.Write);
        var visions = new Meditation.Visions(api, focus, channel);
        channel.SetMessageHandler<Meditation.RevealRune>(visions.Reveal);
        SylvarenCommands.Register(api, this, channel);
        Familiar.Summon.Register(api);
        ChalkCommands.Register(api);
    }

    void LoadSpells(ICoreServerAPI api)
    {
        var editions = Edition.Parse(api.Assets.Get(new AssetLocation("sylvaren", "config/editions.json")).ToText());
        var saved = api.WorldManager.SaveGame.GetData(PicksKey) is { } bytes ? JsonSerializer.Deserialize<SpellPicks>(bytes) : null;
        Picks = SpellPicks.For(api.World.Seed, editions, saved);
        api.WorldManager.SaveGame.StoreData(PicksKey, JsonSerializer.SerializeToUtf8Bytes(Picks));
        Edition = editions[Picks.Edition];
        Script = new WorldScript(api.World.Seed, Edition.Exits);
    }

    public override void Dispose() => harmony?.UnpatchAll(Mod.Info.ModID);
}
