using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Chalk;

public sealed class Scribble
{
    public const int Size = 16;

    readonly ushort[] rows = new ushort[Size];
    readonly byte[] inks = new byte[Size * Size];

    public bool IsEmpty => Array.TrueForAll(rows, row => row == 0);

    public bool Has(int u, int v) => InFace(u, v) && (rows[v] & (1 << u)) != 0;

    public static bool Touches(int fromU, int fromV, int toU, int toV) => Line(fromU, fromV, toU, toV).Any(p => InFace(p.U, p.V));

    public bool SameAs(Scribble other)
    {
        if (!rows.AsSpan().SequenceEqual(other.rows)) return false;
        foreach (var (u, v) in Marks())
            if (inks[v * Size + u] != other.inks[v * Size + u]) return false;
        return true;
    }

    public ChalkInk InkAt(int u, int v) => ChalkInk.FromByte(inks[v * Size + u]) ?? default;

    public IEnumerable<(int U, int V)> Marks()
    {
        for (int v = 0; v < Size; v++)
            for (int u = 0; u < Size; u++)
                if (Has(u, v)) yield return (u, v);
    }

    // drawing over a mark in another ink takes that ink, and counts
    public int Draw(int fromU, int fromV, int toU, int toV, ChalkInk ink = default) => Trace(fromU, fromV, toU, toV, true, 0, ink.ToByte());

    public int RubOut(int fromU, int fromV, int toU, int toV, int reach = 0) => Trace(fromU, fromV, toU, toV, false, reach, 0);

    int Trace(int fromU, int fromV, int toU, int toV, bool on, int reach, byte ink)
    {
        int changed = 0;
        foreach (var (u, v) in Line(fromU, fromV, toU, toV))
            for (int du = -reach; du <= reach; du++)
                for (int dv = -reach; dv <= reach; dv++)
                    if (Set(u + du, v + dv, on, ink)) changed++;
        return changed;
    }

    public byte[] ToBytes()
    {
        // rows, the inks used, then an ink per mark only when there are several
        var used = Marks().Select(m => inks[m.V * Size + m.U]).Distinct().ToList();
        var head = new byte[Size * 2];
        Buffer.BlockCopy(rows, 0, head, 0, head.Length);
        var bytes = new List<byte>(head) { (byte)used.Count };
        bytes.AddRange(used);
        if (used.Count > 1) bytes.AddRange(Marks().Select(m => (byte)used.IndexOf(inks[m.V * Size + m.U])));
        return [.. bytes];
    }

    public static Scribble FromBytes(byte[] bytes)
    {
        var scribble = new Scribble();
        if (bytes.Length < Size * 2) return scribble;
        Buffer.BlockCopy(bytes, 0, scribble.rows, 0, Size * 2);
        // scribbles from before inks are plain white
        if (bytes.Length == Size * 2) return scribble;
        int count = bytes[Size * 2], marks = scribble.Marks().Count(), at = Size * 2 + 1 + count;
        if (count == 0 || bytes.Length != at + (count > 1 ? marks : 0)) return new Scribble();
        foreach (var (u, v) in scribble.Marks())
        {
            int index = count > 1 ? bytes[at++] : 0;
            if (index >= count) return new Scribble();
            scribble.inks[v * Size + u] = bytes[Size * 2 + 1 + index];
        }
        return scribble;
    }

    static bool InFace(int u, int v) => u >= 0 && v >= 0 && u < Size && v < Size;

    bool Set(int u, int v, bool on, byte ink)
    {
        if (!InFace(u, v) || (Has(u, v) == on && (!on || inks[v * Size + u] == ink))) return false;
        if (Has(u, v) != on) rows[v] ^= (ushort)(1 << u);
        if (on) inks[v * Size + u] = ink;
        return true;
    }

    static bool Near(int u, int v) => u >= -2 * Size && v >= -2 * Size && u < 3 * Size && v < 3 * Size;

    static IEnumerable<(int U, int V)> Line(int u, int v, int toU, int toV) =>
        Near(u, v) && Near(toU, toV) ? Pixels.Line(u, v, toU, toV) : [];
}
