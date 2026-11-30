using System;
using System.Collections.Generic;

namespace Sylvaren.Core.Chalk;

public sealed class Scribble
{
    public const int Size = 16;

    readonly ushort[] rows = new ushort[Size];

    public bool IsEmpty => Array.TrueForAll(rows, row => row == 0);

    public bool Has(int u, int v) => InFace(u, v) && (rows[v] & (1 << u)) != 0;

    public IEnumerable<(int U, int V)> Marks()
    {
        for (int v = 0; v < Size; v++)
            for (int u = 0; u < Size; u++)
                if (Has(u, v)) yield return (u, v);
    }

    public int Draw(int fromU, int fromV, int toU, int toV) => Trace(fromU, fromV, toU, toV, true, 0);

    public int RubOut(int fromU, int fromV, int toU, int toV, int reach = 0) => Trace(fromU, fromV, toU, toV, false, reach);

    int Trace(int fromU, int fromV, int toU, int toV, bool on, int reach)
    {
        int changed = 0;
        foreach (var (u, v) in Line(fromU, fromV, toU, toV))
            for (int du = -reach; du <= reach; du++)
                for (int dv = -reach; dv <= reach; dv++)
                    if (Set(u + du, v + dv, on)) changed++;
        return changed;
    }

    public byte[] ToBytes()
    {
        var bytes = new byte[Size * 2];
        Buffer.BlockCopy(rows, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    public static Scribble FromBytes(byte[] bytes)
    {
        var scribble = new Scribble();
        if (bytes.Length == Size * 2) Buffer.BlockCopy(bytes, 0, scribble.rows, 0, bytes.Length);
        return scribble;
    }

    static bool InFace(int u, int v) => u >= 0 && v >= 0 && u < Size && v < Size;

    bool Set(int u, int v, bool on)
    {
        if (!InFace(u, v) || Has(u, v) == on) return false;
        rows[v] ^= (ushort)(1 << u);
        return true;
    }

    static bool Near(int u, int v) => u >= -2 * Size && v >= -2 * Size && u < 3 * Size && v < 3 * Size;

    static IEnumerable<(int U, int V)> Line(int u, int v, int toU, int toV)
    {
        if (!Near(u, v) || !Near(toU, toV)) yield break;
        int du = Math.Abs(toU - u), dv = -Math.Abs(toV - v);
        int stepU = u < toU ? 1 : -1, stepV = v < toV ? 1 : -1;
        int error = du + dv;
        while (true)
        {
            yield return (u, v);
            if (u == toU && v == toV) yield break;
            int twice = 2 * error;
            if (twice >= dv) { error += dv; u += stepU; }
            if (twice <= du) { error += du; v += stepV; }
        }
    }
}
