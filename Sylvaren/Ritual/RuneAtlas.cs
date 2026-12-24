using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Sylvaren.Core.Runes;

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
}
