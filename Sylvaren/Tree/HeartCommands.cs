using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// to see and set what a heart holds, for whoever tests
static class HeartCommands
{
    public static TextCommandResult Magic(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        if (HeartLookedAt(api, args) is not { } heart) return Error(args, "command-noheart");
        heart.Count();
        heart.SetMagic((int)args[0] is >= 0 and var percent ? Reserve.Most(heart.Height) * percent / 100 : heart.Magic);
        string lang = args.LanguageCode;
        double most = Reserve.Most(heart.Height), perDay = Reserve.PerDay(heart.Share, heart.Height);
        var lines = new List<string>
        {
            Lang.GetL(lang, "sylvaren:magic-reserve", heart.Magic.ToString("0.0"), most, (100 * heart.Magic / most).ToString("0")),
            Lang.GetL(lang, "sylvaren:magic-pace", perDay.ToString("0.0"), (100 * heart.Share).ToString("0"), ((most - heart.Magic) / perDay).ToString("0.0")),
        };
        foreach (var family in Enum.GetValues<Family>())
            lines.Add(Lang.GetL(lang, heart.Runes.Lit.Contains(family) ? "sylvaren:magic-lit" : "sylvaren:magic-dark", Reserve.RuneOf(family), heart.Runes.Points(family), (100 * Reserve.Level(heart.Runes.Points(family), heart.Height)).ToString("0")));
        return TextCommandResult.Success(string.Join("\n", lines));
    }

    // no rune planes the place clean
    public static TextCommandResult Carve(ICoreServerAPI api, TextCommandCallingArgs args, SylvarenModSystem mod)
    {
        if (mod.Script is not { } script) return Error(args, "command-notready");
        if (BarkLookedAt(api, args) is not var (heart, face)) return Error(args, "command-nobark");
        var rune = args[0] as string;
        if (rune != null && !Rune.All.Any(known => known.Code == rune)) return TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:carve-norune", string.Join(", ", Rune.All.Select(known => known.Code))));
        if (rune != null && heart.Runes.IsFull && heart.Runes[face].IsEmpty) return Error(args, "carve-full");
        heart.Carve(face, rune == null ? default : script.FigureOf(rune));
        return TextCommandResult.Success();
    }

    public static TextCommandResult Bond(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        if (args.Caller.Player is not IServerPlayer player || HeartLookedAt(api, args) is not { } heart) return Error(args, "command-noheart");
        return api.ModLoader.GetModSystem<Bonds>().Bind(player, heart) ? TextCommandResult.Success() : Error(args, heart.Name.IsEmpty ? "bond-already" : "bond-taken");
    }

    public static TextCommandResult Unbond(ICoreServerAPI api, TextCommandCallingArgs args) =>
        args.Caller.Player is IServerPlayer player && api.ModLoader.GetModSystem<Bonds>().Free(player) ? TextCommandResult.Success() : Error(args, "bond-none");

    public static BlockEntityHeart? HeartLookedAt(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        if (args.Caller.Player is not IServerPlayer { CurrentBlockSelection: { } looked }) return null;
        return BlockEntityHeart.At(api.World, looked.Position) is { Foot: not null } heart ? heart : BarkLookedAt(api, args)?.Heart;
    }

    static (BlockEntityHeart Heart, BarkFace Face)? BarkLookedAt(ICoreServerAPI api, TextCommandCallingArgs args) =>
        api.ModLoader.GetModSystem<Felling>().BarkAt((args.Caller.Player as IServerPlayer)?.CurrentBlockSelection);

    static TextCommandResult Error(TextCommandCallingArgs args, string key) => TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:" + key));
}
