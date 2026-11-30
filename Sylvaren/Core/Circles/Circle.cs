using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Circles;

public sealed class Circle
{
    public const double Enough = 0.85;

    readonly bool[,] chalk = new bool[Layout.Size, Layout.Size];
    readonly Figure[] figures = new Figure[Layout.Places];
    readonly SortedSet<(int A, int B)> lines = [];

    public bool IsClosed { get; private set; }

    public IReadOnlyCollection<(int A, int B)> Lines => lines;

    public bool IsBlank => lines.Count == 0 && figures.All(f => f.IsEmpty);

    public bool HasChalk(int x, int z) => Layout.InGrid(x, z) && chalk[x, z];

    public bool Paint(int x, int z) => Sketch(x, z, true);

    public bool RubOut(int x, int z) => Sketch(x, z, false);

    public Figure FigureAt(int place) => figures[place];

    public void SetFigure(int place, Figure figure) => figures[place] = figure;

    public bool HasLine(int a, int b) => lines.Contains(Pair(a, b));

    public bool AddLine(int a, int b) => IsPlace(a) && IsPlace(b) && a != b && lines.Add(Pair(a, b));

    public bool RemoveLine(int a, int b) => lines.Remove(Pair(a, b));

    public byte[] ToBytes()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(IsClosed);
        if (!IsClosed) writer.Write(PackedChalk());
        foreach (var figure in figures)
        {
            writer.Write(figure.Strokes);
            writer.Write(figure.Marks);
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
            circle.IsClosed = reader.ReadBoolean();
            if (!circle.IsClosed) circle.Unpack(reader.ReadBytes(Layout.Size * Layout.Size / 8));
            for (int place = 0; place < Layout.Places; place++)
            {
                var figure = new Figure(reader.ReadUInt16(), reader.ReadUInt32());
                if (!figure.IsEmpty && !figure.IsValid) return new Circle();
                circle.figures[place] = figure;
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

    bool Sketch(int x, int z, bool painted)
    {
        if (IsClosed || !Layout.InGrid(x, z) || chalk[x, z] == painted) return false;
        chalk[x, z] = painted;
        if (RingTraced())
        {
            IsClosed = true;
            Array.Clear(chalk);
        }
        return true;
    }

    // stray chalk counts against the ring
    bool RingTraced()
    {
        int ring = 0, score = 0;
        for (int x = 0; x < Layout.Size; x++)
            for (int z = 0; z < Layout.Size; z++)
            {
                bool wanted = Layout.InRing(x, z);
                if (wanted) ring++;
                if (chalk[x, z]) score += wanted ? 1 : -1;
            }
        return score >= Enough * ring;
    }

    byte[] PackedChalk()
    {
        var bytes = new byte[Layout.Size * Layout.Size / 8];
        for (int i = 0; i < Layout.Size * Layout.Size; i++)
            if (chalk[i % Layout.Size, i / Layout.Size]) bytes[i / 8] |= (byte)(1 << (i % 8));
        return bytes;
    }

    void Unpack(byte[] bytes)
    {
        for (int i = 0; i < Layout.Size * Layout.Size; i++)
            chalk[i % Layout.Size, i / Layout.Size] = (bytes[i / 8] & (1 << (i % 8))) != 0;
    }

    static bool IsPlace(int place) => place >= 0 && place < Layout.Places;

    static (int, int) Pair(int a, int b) => a < b ? (a, b) : (b, a);
}
