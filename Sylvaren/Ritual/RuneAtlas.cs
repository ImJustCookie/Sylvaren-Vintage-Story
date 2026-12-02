using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Sylvaren.Core.Runes;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace Sylvaren.Ritual;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class RuneAtlas
{
    public List<string> Codes = [];
    public List<int> Strokes = [];
    public List<uint> Marks = [];

    public static RuneAtlas Of(WorldScript script)
    {
        var atlas = new RuneAtlas();
        foreach (var rune in Rune.All)
        {
            var figure = script.FigureOf(rune.Code);
            atlas.Codes.Add(rune.Code);
            atlas.Strokes.Add(figure.Strokes);
            atlas.Marks.Add(figure.Marks);
        }
        return atlas;
    }

    public IEnumerable<(string Code, Figure Figure)> Entries() => Codes.Select((code, i) => (code, new Figure((ushort)Strokes[i], Marks[i])));

    // the world's script is a secret, it only goes to the admin who asked
    public static void Register(ICoreServerAPI api, SylvarenModSystem mod, IServerNetworkChannel channel) =>
        api.ChatCommands.Create("sylvaren")
            .WithDescription(Lang.Get("sylvaren:command-sylvaren"))
            .RequiresPrivilege(Privilege.controlserver)
            .BeginSubCommand("runes")
                .WithDescription(Lang.Get("sylvaren:command-runes"))
                .HandleWith(args =>
                {
                    if (args.Caller.Player is not IServerPlayer player) return TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:command-ingame"));
                    if (mod.Script is not { } script) return TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:command-notready"));
                    channel.SendPacket(Of(script), player);
                    return TextCommandResult.Success();
                })
            .EndSubCommand();
}
