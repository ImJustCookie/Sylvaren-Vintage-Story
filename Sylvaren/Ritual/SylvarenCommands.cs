using System.Linq;
using Sylvaren.Book;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;
using Sylvaren.Core.Trees;
using Sylvaren.FloorCircle;
using Sylvaren.Tree;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace Sylvaren.Ritual;

public static class SylvarenCommands
{
    public static void Register(ICoreServerAPI api, SylvarenModSystem mod, IServerNetworkChannel channel) =>
        api.ChatCommands.Create("sylvaren")
            .WithDescription(Lang.Get("sylvaren:command-sylvaren"))
            .RequiresPrivilege(Privilege.controlserver)
            .BeginSubCommand("runes")
                .WithDescription(Lang.Get("sylvaren:command-runes"))
                .HandleWith(args => Runes(args, mod, channel))
            .EndSubCommand()
            .BeginSubCommand("spells")
                .WithDescription(Lang.Get("sylvaren:command-spells"))
                .HandleWith(args => Spells(api, args))
            .EndSubCommand()
            .BeginSubCommand("solve")
                .WithDescription(Lang.Get("sylvaren:command-solve"))
                .WithArgs(api.ChatCommands.Parsers.OptionalWord("rune"))
                .HandleWith(args => Solve(api, args, mod))
            .EndSubCommand()
            .BeginSubCommand("forget")
                .WithDescription(Lang.Get("sylvaren:command-forget"))
                .HandleWith(Forget)
            .EndSubCommand()
            .BeginSubCommand("tree")
                .WithDescription(Lang.Get("sylvaren:command-tree"))
                .WithArgs(api.ChatCommands.Parsers.Word("color"), api.ChatCommands.Parsers.OptionalIntRange("height", 10, 70, 28), api.ChatCommands.Parsers.OptionalInt("seed", -1))
                .HandleWith(args => PlantTree(api, args))
            .EndSubCommand()
            .BeginSubCommand("wild")
                .WithDescription(Lang.Get("sylvaren:command-wild"))
                .HandleWith(args => Wild(api, args))
            .EndSubCommand()
            .BeginSubCommand("garden")
                .WithDescription(Lang.Get("sylvaren:command-garden"))
                .HandleWith(args => Tell(api, args, 0))
            .EndSubCommand()
            .BeginSubCommand("age")
                .WithDescription(Lang.Get("sylvaren:command-age"))
                .WithArgs(api.ChatCommands.Parsers.IntRange("months", 1, 500))
                .HandleWith(args => Tell(api, args, (int)args[0]))
            .EndSubCommand()
            .BeginSubCommand("magic")
                .WithDescription(Lang.Get("sylvaren:command-magic"))
                .WithArgs(api.ChatCommands.Parsers.OptionalIntRange("percent", 0, 100, -1))
                .HandleWith(args => HeartCommands.Magic(api, args))
            .EndSubCommand()
            .BeginSubCommand("bond")
                .WithDescription(Lang.Get("sylvaren:command-bond"))
                .HandleWith(args => HeartCommands.Bond(api, args))
            .EndSubCommand()
            .BeginSubCommand("unbond")
                .WithDescription(Lang.Get("sylvaren:command-unbond"))
                .HandleWith(args => HeartCommands.Unbond(api, args))
            .EndSubCommand()
            .BeginSubCommand("carve")
                .WithDescription(Lang.Get("sylvaren:command-carve"))
                .WithArgs(api.ChatCommands.Parsers.OptionalWord("rune"))
                .HandleWith(args => HeartCommands.Carve(api, args, mod))
            .EndSubCommand();

    // the world's script is a secret, it only goes to the admin who asked
    static TextCommandResult Runes(TextCommandCallingArgs args, SylvarenModSystem mod, IServerNetworkChannel channel)
    {
        if (args.Caller.Player is not IServerPlayer player) return Error(args, "command-ingame");
        if (mod.Script is not { } script) return Error(args, "command-notready");
        channel.SendPacket(RuneAtlas.Of(script), player);
        return TextCommandResult.Success();
    }

    static TextCommandResult Spells(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        string lang = args.LanguageCode;
        var lines = Spell.All.Select(spell => Lang.GetL(lang, "sylvaren:spell-" + spell.Code) + ": " + string.Join(" + ", spell.Slots.Select((slot, i) =>
        {
            string role = Lang.GetL(lang, "sylvaren:role-" + Rune.All.First(r => r.Code == slot[0]).Role);
            string part = string.Join("/", slot) + " (" + role + ")";
            if (!spell.Offerings.TryGetValue(i, out var item)) return part;
            string name = api.World.GetItem(new AssetLocation(item)) is { } found ? found.GetHeldItemName(new ItemStack(found)) : item;
            return part + " " + Lang.GetL(lang, "sylvaren:spells-offering", name);
        })));
        return TextCommandResult.Success(string.Join("\n", lines));
    }

    static TextCommandResult Solve(ICoreServerAPI api, TextCommandCallingArgs args, SylvarenModSystem mod)
    {
        if (args.Caller.Player is not IServerPlayer player) return Error(args, "command-ingame");
        if (mod.Script is not { } script || mod.World is not { } world) return Error(args, "command-notready");
        if (player.CurrentBlockSelection is not { } looked || BlockEntityCircle.At(api.World, looked.Position) is not { Circle.Spell: { } code } entity
            || Spell.All.FirstOrDefault(s => s.Code == code) is not { } spell)
            return Error(args, "command-nocircle");
        var chosen = args[0] as string;
        if (chosen != null && !spell.Slots.Any(slot => slot.Count > 1 && slot.Contains(chosen)))
            return TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:command-novariant", chosen));
        var pattern = world.Spells[code].Pattern;
        var circle = entity.Circle;
        foreach (var (a, b) in circle.Lines.ToList()) circle.RemoveLine(a, b);
        var board = Enumerable.Repeat(-1, Layout.Places).ToArray();
        for (int place = 0; place < Layout.Places; place++) circle.SetFigure(place, default);
        for (int slot = 0; slot < spell.Slots.Count; slot++)
        {
            circle.SetFigure(pattern.Places[slot], script.FigureOf(chosen != null && spell.Slots[slot].Contains(chosen) ? chosen : spell.Slots[slot][0]).Turned(pattern.Turns[slot]), pattern.Turns[slot]);
            board[pattern.Places[slot]] = slot;
        }
        var sizes = Puzzle.SmallestSizes(board, pattern.Lines)!;
        foreach (int place in pattern.Places) circle.SetSize(place, sizes[place]);
        foreach (var (a, b) in pattern.Lines) circle.AddLine(a, b);
        entity.DropLoose();
        entity.MarkDirty(true);
        return TextCommandResult.Success();
    }

    static TextCommandResult Forget(TextCommandCallingArgs args)
    {
        if (args.Caller.Player is not IServerPlayer player) return Error(args, "command-ingame");
        SpellBook.Forget(player);
        return TextCommandResult.Success(Lang.GetL(args.LanguageCode, "sylvaren:command-forgotten"));
    }

    static TextCommandResult PlantTree(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        if (args.Caller.Player is not IServerPlayer player) return Error(args, "command-ingame");
        if (player.CurrentBlockSelection is not { } looked) return Error(args, "command-noground");
        var (color, height, seed) = ((string)args[0], (int)args[1], (int)args[2]);
        if (!AethornBlocks.Knows(api.World, color)) return TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:command-nocolor", color));
        if (seed < 0) seed = api.World.Rand.Next(10000);
        string tight = Lang.GetL(args.LanguageCode, "sylvaren:command-tight");
        Planting.Plant(api, seed, height, color, Land.Surface(api.World.BlockAccessor, looked.Position), () => player.SendMessage(GlobalConstants.GeneralChatGroup, tight, EnumChatType.CommandError));
        return TextCommandResult.Success(Lang.GetL(args.LanguageCode, "sylvaren:command-planting", seed, height));
    }

    static TextCommandResult Wild(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        if (args.Caller.Player is not IServerPlayer player) return Error(args, "command-ingame");
        string lang = args.LanguageCode;
        api.ModLoader.GetModSystem<WildTrees>().FindNearest(player.Entity.Pos.AsBlockPos, found =>
        {
            var spawn = api.World.DefaultSpawnPosition;
            string text = found is { } at ? Lang.GetL(lang, "sylvaren:wild-nearest", at.X - (int)spawn.X, at.Z - (int)spawn.Z) : Lang.GetL(lang, "sylvaren:wild-none");
            player.SendMessage(GlobalConstants.GeneralChatGroup, text, EnumChatType.CommandSuccess);
        });
        return TextCommandResult.Success(Lang.GetL(lang, "sylvaren:wild-looking"));
    }

    static TextCommandResult Tell(ICoreServerAPI api, TextCommandCallingArgs args, int months)
    {
        if (HeartCommands.HeartLookedAt(api, args) is not { } heart) return Error(args, "command-noheart");
        var garden = heart.Count();
        if (months > 0) heart.GetOlder(months, garden);
        string lang = args.LanguageCode, age = heart.Age.ToString("0.0"), pace = garden.Pace.ToString("0.00");
        int grown = Growth.HeightAt(heart.Age, garden.Richness, heart.Height);
        string next = Growth.After(heart.Height) is not { } after ? Lang.GetL(lang, "sylvaren:garden-giant")
            : heart.IsTight ? Lang.GetL(lang, "sylvaren:garden-tight", after.Height)
            : grown > heart.Height ? Lang.GetL(lang, "sylvaren:garden-ready", grown)
            : Lang.GetL(lang, "sylvaren:garden-next", after.Height, after.Age, after.Richness);
        return TextCommandResult.Success(string.Join("\n",
            Lang.GetL(lang, "sylvaren:garden-tree", heart.Height, age, pace),
            Lang.GetL(lang, "sylvaren:garden-worth", Grove.Reach(heart.Height), garden.Richness),
            Lang.GetL(lang, "sylvaren:garden-families", garden.Points(Family.Trees), garden.Points(Family.Plants), garden.Points(Family.Water), garden.Points(Family.Animals)),
            next));
    }

    static TextCommandResult Error(TextCommandCallingArgs args, string key) => TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:" + key));
}
