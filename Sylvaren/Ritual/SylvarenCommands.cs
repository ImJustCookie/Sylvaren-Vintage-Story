using Sylvaren.Chalk;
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
            .BeginSubCommand("tree")
                .WithDescription(Lang.Get("sylvaren:command-tree"))
                .WithArgs(api.ChatCommands.Parsers.Word("color"), api.ChatCommands.Parsers.OptionalIntRange("height", 10, 70, 28), api.ChatCommands.Parsers.OptionalInt("seed", -1))
                .HandleWith(args => PlantTree(api, args))
            .EndSubCommand()
            .BeginSubCommand("wild")
                .WithDescription(Lang.Get("sylvaren:command-wild"))
                .HandleWith(args => Wild(api, args))
            .EndSubCommand()
            .BeginSubCommand("unbond")
                .WithDescription(Lang.Get("sylvaren:command-unbond"))
                .HandleWith(args => Unbond(api, args))
            .EndSubCommand()
            .BeginSubCommand("clearchalk")
                .WithDescription(Lang.Get("sylvaren:command-clearchalk"))
                .WithArgs(api.ChatCommands.Parsers.OptionalIntRange("radius", 1, ChalkCommands.MaxRadius, ChalkCommands.DefaultRadius))
                .HandleWith(args => ChalkCommands.Clear(api, args))
            .EndSubCommand();

    // the world's script is a secret, it only goes to the admin who asked
    static TextCommandResult Runes(TextCommandCallingArgs args, SylvarenModSystem mod, IServerNetworkChannel channel)
    {
        if (args.Caller.Player is not IServerPlayer player) return Error(args, "command-ingame");
        if (mod.Script is not { } script) return Error(args, "command-notready");
        channel.SendPacket(RuneAtlas.Of(script), player);
        return TextCommandResult.Success();
    }

    static TextCommandResult PlantTree(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        if (args.Caller.Player is not IServerPlayer player) return Error(args, "command-ingame");
        if (player.CurrentBlockSelection is not { } looked) return Error(args, "command-noground");
        var (color, height, seed) = ((string)args[0], (int)args[1], (int)args[2]);
        if (!AethornBlocks.Knows(api.World, color)) return TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:command-nocolor", color));
        if (seed < 0) seed = api.World.Rand.Next(10000);
        string tight = Lang.GetL(args.LanguageCode, "sylvaren:command-tight");
        Planting.Plant(api, seed, height, color, Land.SurfaceAt(api.World.BlockAccessor, looked.Position), () => player.SendMessage(GlobalConstants.GeneralChatGroup, tight, EnumChatType.CommandError));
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

    static TextCommandResult Unbond(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        if (args.Caller.Player is not IServerPlayer player) return Error(args, "command-ingame");
        return api.ModLoader.GetModSystem<Bonds>().FreeTreeOf(player) ? TextCommandResult.Success(Lang.GetL(args.LanguageCode, "sylvaren:command-unbonded")) : Error(args, "bond-none");
    }

    static TextCommandResult Error(TextCommandCallingArgs args, string key) => TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:" + key));
}
