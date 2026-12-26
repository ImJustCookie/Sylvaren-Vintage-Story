using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Circles;

public readonly record struct Anchor(int Place, int Slot, int Turn);

public sealed class Circle
{
    // drawn as a sigil, only to meditate on: no runes, never cast
    public const string Meditation = "meditation";

    readonly Figure[] figures = new Figure[Layout.Places];
    readonly byte[] sizes = Enumerable.Repeat((byte)1, Layout.Places).ToArray();
    readonly byte[] turns = new byte[Layout.Places];
    readonly SortedSet<(int A, int B)> lines = [];
    readonly List<Anchor> anchors = [];
    // per place, in the rune's written frame so turning keeps them
    readonly byte[] strokeInks = Enumerable.Repeat(ChalkInk.Old.ToByte(), Layout.Places * Figure.StrokeCount).ToArray();
    readonly byte[] markInks = Enumerable.Repeat(ChalkInk.Old.ToByte(), Layout.Places * Figure.Dots).ToArray();
    readonly Dictionary<(int A, int B), ChalkInk> lineInks = [];

    public Trigger Trigger { get; set; }

    public string? Spell { get; private set; }

    public bool IsMeditation => Spell == Meditation;

    public IReadOnlyList<Anchor> Anchors => anchors;

    public int Casts { get; private set; }

    public bool Armed { get; private set; }

    public int Gap { get; private set; }

    // who chose the spell; empty for circles from before
    public string Author { get; private set; } = "";

    public ChalkInk BorderInk { get; set; } = ChalkInk.Old;

    public ChalkInk SeamInk { get; set; } = ChalkInk.Old;

    // the sigil's turn in degrees, it looks the same every 45
    public int Tilt { get; set; }

    public IReadOnlyCollection<(int A, int B)> Lines => lines;

    public bool IsBlank => lines.Count == 0 && figures.All(f => f.IsEmpty);

    public bool IsAnchored(int place) => anchors.Any(a => a.Place == place);

    public bool IsFresh => lines.Count == 0 && Enumerable.Range(0, Layout.Places).All(p => IsAnchored(p) || figures[p].IsEmpty);

    public Figure FigureAt(int place) => figures[place];

    public Figure WrittenAt(int place) => figures[place].Turned(-turns[place]);

    public int TurnAt(int place) => turns[place];

    public void SetFigure(int place, Figure figure, int turn = 0)
    {
        figures[place] = figure;
        turns[place] = (byte)((turn % Figure.RingDots + Figure.RingDots) % Figure.RingDots);
    }

    public ChalkInk StrokeInk(int place, int stroke) => ChalkInk.FromByte(strokeInks[place * Figure.StrokeCount + stroke]) ?? ChalkInk.Old;

    public ChalkInk StrokeInk(int place, int a, int b) => StrokeInk(place, Figure.StrokeIndex(a, b) ?? 0);

    // a and b as the rune lies on the ground, turned
    public ChalkInk LaidStrokeInk(int place, int a, int b) => StrokeInk(place, Unturned(place, a), Unturned(place, b));

    public ChalkInk LaidMarkInk(int place, int dot) => MarkInk(place, Unturned(place, dot));

    // the ink most of the rune is written in, for its ring
    public ChalkInk RuneInk(int place) =>
        ChalkInk.MostUsed(WrittenAt(place).StrokePairs().Select(s => StrokeInk(place, s.A, s.B))
            .Concat(Enumerable.Range(0, Figure.Dots).Where(dot => WrittenAt(place).MarkAt(dot) != Mark.None).Select(dot => MarkInk(place, dot))), ChalkInk.Old);

    int Unturned(int place, int dot) => dot == Figure.Middle ? dot : (dot - turns[place] + Figure.RingDots) % Figure.RingDots;

    public ChalkInk MarkInk(int place, int dot) => ChalkInk.FromByte(markInks[place * Figure.Dots + dot]) ?? ChalkInk.Old;

    public ChalkInk LineInk(int a, int b) => lineInks.GetValueOrDefault(Pair(a, b), ChalkInk.Old);

    // strokes and dots given as bits, written frame
    public void InkStrokes(int place, int strokes, ChalkInk ink)
    {
        for (int stroke = 0; stroke < Figure.StrokeCount; stroke++)
            if ((strokes & (1 << stroke)) != 0) strokeInks[place * Figure.StrokeCount + stroke] = ink.ToByte();
    }

    public void InkMarks(int place, int dots, ChalkInk ink)
    {
        for (int dot = 0; dot < Figure.Dots; dot++)
            if ((dots & (1 << dot)) != 0) markInks[place * Figure.Dots + dot] = ink.ToByte();
    }

    // lays the rune and inks what was drawn or traced again in another ink; returns the chalk it took
    public int Write(int place, Figure written, int turn, int traced, ChalkInk ink)
    {
        var before = WrittenAt(place);
        int recoloured = 0, marked = 0;
        for (int stroke = 0; stroke < Figure.StrokeCount; stroke++)
            if ((traced & before.Strokes & written.Strokes & (1 << stroke)) != 0 && StrokeInk(place, stroke) != ink) recoloured |= 1 << stroke;
        for (int dot = 0; dot < Figure.Dots; dot++)
            if (written.MarkAt(dot) != Mark.None && written.MarkAt(dot) != before.MarkAt(dot)) marked |= 1 << dot;
        SetFigure(place, written.Turned(turn), turn);
        InkStrokes(place, (written.Strokes & ~before.Strokes) | recoloured, ink);
        InkMarks(place, marked, ink);
        return Figure.ChalkFor(before, written) + BitOperations.PopCount((uint)recoloured);
    }

    public int SizeAt(int place) => sizes[place];

    public bool SetSize(int place, int size)
    {
        if (!IsPlace(place) || size < 1 || size > Layout.MaxSize || sizes[place] == size) return false;
        sizes[place] = (byte)size;
        return true;
    }

    public bool CanMove(int from, int to) =>
        IsPlace(from) && IsPlace(to) && from != to && !figures[from].IsEmpty && !IsAnchored(from) && !IsAnchored(to);

    // a rune already there comes back the other way; lines to either place go
    public bool Move(int from, int to)
    {
        if (!CanMove(from, to)) return false;
        foreach (var (a, b) in lines.Where(l => l.A == from || l.B == from || l.A == to || l.B == to).ToList()) RemoveLine(a, b);
        Swap(figures, from, to, 1);
        Swap(sizes, from, to, 1);
        Swap(turns, from, to, 1);
        Swap(strokeInks, from, to, Figure.StrokeCount);
        Swap(markInks, from, to, Figure.Dots);
        return true;
    }

    static void Swap<T>(T[] values, int from, int to, int each)
    {
        for (int i = 0; i < each; i++)
            (values[from * each + i], values[to * each + i]) = (values[to * each + i], values[from * each + i]);
    }

    public void CycleTrigger(bool backwards)
    {
        int count = Enum.GetValues<Trigger>().Length;
        Trigger = (Trigger)(((int)Trigger + (backwards ? count - 1 : 1)) % count);
    }

    public void Choose(string? spell, IEnumerable<Anchor> given, int gap = 0, string author = "")
    {
        Spell = spell;
        Gap = ((gap % Circles.Gap.Sides) + Circles.Gap.Sides) % Circles.Gap.Sides;
        Author = spell == null ? "" : author;
        Casts = 0;
        Armed = false;
        anchors.Clear();
        if (spell != null) anchors.AddRange(given);
    }

    public void Arm() => Armed = true;

    public void Disarm() => Armed = false;

    public void Spend()
    {
        Armed = false;
        Casts++;
    }

    public bool HasLine(int a, int b) => lines.Contains(Pair(a, b));

    public bool AddLine(int a, int b, ChalkInk? ink = null)
    {
        if (!IsPlace(a) || !IsPlace(b) || a == b || !lines.Add(Pair(a, b))) return false;
        lineInks[Pair(a, b)] = ink ?? ChalkInk.Old;
        return true;
    }

    public bool RemoveLine(int a, int b)
    {
        lineInks.Remove(Pair(a, b));
        return lines.Remove(Pair(a, b));
    }

    public byte[] ToBytes()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)Trigger);
        for (int place = 0; place < Layout.Places; place++)
        {
            writer.Write(figures[place].Strokes);
            writer.Write(figures[place].Marks);
            writer.Write(sizes[place]);
        }
        writer.Write((byte)lines.Count);
        foreach (var (a, b) in lines)
        {
            writer.Write((byte)a);
            writer.Write((byte)b);
        }
        writer.Write(Spell ?? "");
        writer.Write((byte)anchors.Count);
        foreach (var anchor in anchors)
        {
            writer.Write((byte)anchor.Place);
            writer.Write((byte)anchor.Slot);
            writer.Write((byte)anchor.Turn);
        }
        writer.Write((byte)Math.Min(Casts, byte.MaxValue));
        writer.Write(Armed);
        writer.Write(turns);
        writer.Write((byte)Gap);
        writer.Write(Author);
        writer.Write(strokeInks);
        writer.Write(markInks);
        foreach (var line in lines) writer.Write(LineInk(line.A, line.B).ToByte());
        writer.Write(BorderInk.ToByte());
        writer.Write(SeamInk.ToByte());
        writer.Write((byte)Tilt);
        return stream.ToArray();
    }

    public static Circle FromBytes(byte[] bytes)
    {
        var circle = new Circle();
        try
        {
            using var reader = new BinaryReader(new MemoryStream(bytes));
            circle.Trigger = (Trigger)reader.ReadByte();
            if (!Enum.IsDefined(circle.Trigger)) return new Circle();
            for (int place = 0; place < Layout.Places; place++)
            {
                var figure = new Figure(reader.ReadUInt16(), reader.ReadUInt32());
                if (!figure.IsEmpty && !figure.IsValid) return new Circle();
                circle.figures[place] = figure;
                int size = reader.ReadByte();
                if (size != 1 && !circle.SetSize(place, size)) return new Circle();
            }
            for (int count = reader.ReadByte(); count > 0; count--)
                if (!circle.AddLine(reader.ReadByte(), reader.ReadByte())) return new Circle();
            if (reader.BaseStream.Position == reader.BaseStream.Length) return circle;
            string spell = reader.ReadString();
            var given = new List<Anchor>();
            for (int count = reader.ReadByte(); count > 0; count--)
            {
                var anchor = new Anchor(reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                if (!IsPlace(anchor.Place) || anchor.Turn >= Figure.RingDots || given.Any(a => a.Place == anchor.Place)) return new Circle();
                given.Add(anchor);
            }
            circle.Choose(spell.Length > 0 ? spell : null, given);
            if (reader.BaseStream.Position == reader.BaseStream.Length) return circle;
            circle.Casts = reader.ReadByte();
            circle.Armed = reader.ReadBoolean();
            if (reader.BaseStream.Position == reader.BaseStream.Length) return circle;
            for (int place = 0; place < Layout.Places; place++)
            {
                circle.turns[place] = reader.ReadByte();
                if (circle.turns[place] >= Figure.RingDots) return new Circle();
            }
            if (reader.BaseStream.Position == reader.BaseStream.Length) return circle;
            circle.Gap = reader.ReadByte();
            if (circle.Gap >= Circles.Gap.Sides) return new Circle();
            circle.Author = reader.ReadString();
            if (reader.BaseStream.Position == reader.BaseStream.Length) return circle;
            if (!ReadInks(reader, circle.strokeInks) || !ReadInks(reader, circle.markInks)) return new Circle();
            foreach (var line in circle.lines.ToList())
            {
                if (Ink(reader) is not { } ink) return new Circle();
                circle.lineInks[line] = ink;
            }
            if (Ink(reader) is not { } border || Ink(reader) is not { } seam) return new Circle();
            (circle.BorderInk, circle.SeamInk) = (border, seam);
            if (reader.BaseStream.Position == reader.BaseStream.Length) return circle;
            circle.Tilt = reader.ReadByte();
            if (circle.Tilt >= 45) return new Circle();
        }
        catch (Exception e) when (e is EndOfStreamException or IndexOutOfRangeException)
        {
            return new Circle();
        }
        return circle;
    }

    static ChalkInk? Ink(BinaryReader reader) => ChalkInk.FromByte(reader.ReadByte());

    static bool ReadInks(BinaryReader reader, byte[] inks)
    {
        for (int i = 0; i < inks.Length; i++)
        {
            inks[i] = reader.ReadByte();
            if (ChalkInk.FromByte(inks[i]) == null) return false;
        }
        return true;
    }

    static bool IsPlace(int place) => place >= 0 && place < Layout.Places;

    static (int, int) Pair(int a, int b) => a < b ? (a, b) : (b, a);
}
