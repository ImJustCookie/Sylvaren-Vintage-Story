using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Datastructures;

namespace Sylvaren.Tree;

// Family: null when the tree does not answer to it
public readonly record struct Carving(BarkFace Face, Figure Figure, Family? Family = null);

// what is carved in the bark of a tree, saved with its heart
public sealed class HeartRunes
{
    const int Most = 64, Ints = 7;

    // a rune the tree answers to is never quite dark
    const double Least = 0.12;

    readonly List<Carving> carvings = [];
    int[] points = new int[4];

    public IReadOnlyList<Carving> All => carvings;

    public bool IsFull => carvings.Count >= Most;

    public Figure this[BarkFace face] => carvings.Find(carving => carving.Face == face).Figure;

    public IEnumerable<Family> Lit => carvings.Select(carving => carving.Family).OfType<Family>().Distinct();

    public int Points(Family family) => points[(int)family];

    // 0 to 1
    public float LevelOf(Carving carving, int height) =>
        carving.Family is { } family ? (float)(Least + (1 - Least) * Reserve.Level(Points(family), height)) : 0;

    // dark until it is read
    public void Set(BarkFace face, Figure figure)
    {
        int at = carvings.FindIndex(carving => carving.Face == face);
        if (figure.IsEmpty)
        {
            if (at >= 0) carvings.RemoveAt(at);
        }
        else if (at >= 0) carvings[at] = new(face, figure);
        else carvings.Add(new(face, figure));
    }

    // no bark, no rune
    public void Read(WorldScript script, System.Func<BarkFace, bool> isBark)
    {
        for (int i = 0; i < carvings.Count; i++)
            carvings[i] = carvings[i] with { Family = isBark(carvings[i].Face) ? Reserve.FamilyOf(script.Read(carvings[i].Figure)?.Code) : null };
    }

    public void Count(Grove garden) => points = [garden.Points(Family.Trees), garden.Points(Family.Plants), garden.Points(Family.Water), garden.Points(Family.Animals)];

    // the tree has grown, they come out on its new bark
    public void Take(HeartRunes before, IReadOnlyCollection<BarkFace> bark)
    {
        var faces = BarkFace.Carry([.. before.carvings.Select(carving => carving.Face)], bark);
        carvings.Clear();
        carvings.AddRange(before.carvings.Select((carving, i) => carving with { Face = faces[i] }));
        points = before.points;
    }

    public void Save(ITreeAttribute tree)
    {
        tree["carvings"] = new IntArrayAttribute(carvings.SelectMany(carving => new[] { carving.Face.At.X, carving.Face.At.Y, carving.Face.At.Z, carving.Face.Side, carving.Figure.Strokes, (int)carving.Figure.Marks, (int?)carving.Family ?? -1 }).ToArray());
        tree["points"] = new IntArrayAttribute(points);
    }

    public void Load(ITreeAttribute tree)
    {
        carvings.Clear();
        carvings.AddRange(Saved("carvings").Chunk(Ints).Where(saved => saved.Length == Ints && saved[3] is >= 0 and < 4).Take(Most)
            .Select(saved => new Carving(new((saved[0], saved[1], saved[2]), saved[3]), new((ushort)saved[4], (uint)saved[5]), saved[6] is >= 0 and < 4 ? (Family)saved[6] : null)));
        if (Saved("points") is { Length: 4 } counted) points = counted;

        int[] Saved(string key) => (tree[key] as IntArrayAttribute)?.value ?? [];
    }
}
