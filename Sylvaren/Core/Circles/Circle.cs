using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Circles;

public sealed class Circle
{
    readonly Figure[] figures = new Figure[Layout.Places];
    readonly byte[] sizes = Enumerable.Repeat((byte)1, Layout.Places).ToArray();
    readonly SortedSet<(int A, int B)> lines = [];

    public Trigger Trigger { get; set; }

    public IReadOnlyCollection<(int A, int B)> Lines => lines;

    public bool IsBlank => lines.Count == 0 && figures.All(f => f.IsEmpty);

    public Figure FigureAt(int place) => figures[place];

    public void SetFigure(int place, Figure figure) => figures[place] = figure;

    public int SizeAt(int place) => sizes[place];

    public bool SetSize(int place, int size)
    {
        if (!IsPlace(place) || size < 1 || size > Layout.MaxSize || sizes[place] == size) return false;
        sizes[place] = (byte)size;
        return true;
    }

    public void CycleTrigger(bool backwards)
    {
        int count = Enum.GetValues<Trigger>().Length;
        Trigger = (Trigger)(((int)Trigger + (backwards ? count - 1 : 1)) % count);
    }

    public bool HasLine(int a, int b) => lines.Contains(Pair(a, b));

    public bool CanJoin(int a, int b) => IsPlace(a) && IsPlace(b) && a != b && !figures[a].IsEmpty && !figures[b].IsEmpty && !HasLine(a, b);

    public bool AddLine(int a, int b) => IsPlace(a) && IsPlace(b) && a != b && lines.Add(Pair(a, b));

    public bool RemoveLine(int a, int b) => lines.Remove(Pair(a, b));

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
        }
        catch (Exception e) when (e is EndOfStreamException or IndexOutOfRangeException)
        {
            return new Circle();
        }
        return circle;
    }

    static bool IsPlace(int place) => place >= 0 && place < Layout.Places;

    static (int, int) Pair(int a, int b) => a < b ? (a, b) : (b, a);
}
