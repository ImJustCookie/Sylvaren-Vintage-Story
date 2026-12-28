using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Datastructures;

namespace Sylvaren.Tree;

// what is carved in the bark around a heart, saved with it
public sealed class HeartRunes
{
    const int Most = 5;

    // a rune the tree answers to is never quite dark
    const double Least = 0.12;

    readonly Figure[] figures = new Figure[Most];

    // the family of each lit rune, -1 for any other
    int[] lit = Enumerable.Repeat(-1, Most).ToArray();
    int[] points = new int[4];

    public IReadOnlyList<RunePlace> Places { get; set; } = [];

    public Figure this[int place] => figures[place];

    public IEnumerable<Family> Lit => lit.Where(family => family >= 0).Select(family => (Family)family);

    public int Points(Family family) => points[(int)family];

    // 0 to 1
    public float LevelAt(int place, int height) =>
        lit[place] < 0 ? 0 : (float)(Least + (1 - Least) * Reserve.Level(points[lit[place]], height));

    public void Carve(int place, Figure figure, WorldScript script)
    {
        figures[place] = figure;
        Read(script);
    }

    // only the look of it
    public void Show(int place, Figure figure) => (figures[place], lit[place]) = (figure, -1);

    public void Read(WorldScript script)
    {
        var read = figures.Select(figure => figure.IsEmpty ? null : Reserve.FamilyOf(script.Read(figure)?.Code)).ToList();
        lit = [.. read.Select((family, place) => family is { } known && read.IndexOf(known) == place ? (int)known : -1)];
    }

    public void Count(Grove garden) => points = [garden.Points(Family.Trees), garden.Points(Family.Plants), garden.Points(Family.Water), garden.Points(Family.Animals)];

    // the tree has grown, they come along
    public void Take(HeartRunes before)
    {
        before.figures.CopyTo(figures, 0);
        (lit, points) = (before.lit, before.points);
    }

    public void Save(ITreeAttribute tree)
    {
        tree["places"] = new IntArrayAttribute(Places.SelectMany(place => new[] { place.At.X, place.At.Y, place.At.Z, place.Size }).ToArray());
        tree["runes"] = new IntArrayAttribute(figures.SelectMany(figure => new[] { figure.Strokes, (int)figure.Marks }).ToArray());
        tree["lit"] = new IntArrayAttribute(lit);
        tree["points"] = new IntArrayAttribute(points);
    }

    public void Load(ITreeAttribute tree)
    {
        Places = [.. Ints("places").Chunk(4).Where(place => place.Length == 4).Select(place => new RunePlace((place[0], place[1], place[2]), place[3])).Take(Most)];
        foreach (var (rune, place) in Ints("runes").Chunk(2).Take(Most).Select((rune, place) => (rune, place))) figures[place] = new((ushort)rune[0], (uint)rune[1]);
        if (Ints("lit") is { Length: Most } families) lit = families;
        if (Ints("points") is { Length: 4 } counted) points = counted;

        int[] Ints(string key) => (tree[key] as IntArrayAttribute)?.value ?? [];
    }
}
