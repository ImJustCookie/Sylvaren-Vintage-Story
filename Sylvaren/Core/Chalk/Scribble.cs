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

    public const int BleedOneIn = 8;

    public IEnumerable<(int U, int V)> Bleed(int seed)
    {
        for (int v = 0; v < Size; v++)
            for (int u = 0; u < Size; u++)
                if (!Has(u, v) && (Has(u - 1, v) || Has(u + 1, v) || Has(u, v - 1) || Has(u, v + 1)) && Roll(seed, u, v) % BleedOneIn == 0)
                    yield return (u, v);
    }

    // same face, same specks, so they don't jump around when the mesh is rebuilt
    static uint Roll(int seed, int u, int v)
    {
        uint h = (uint)seed * 2654435761u ^ (uint)(u * 73856093) ^ (uint)(v * 19349663);
        h ^= h >> 15;
        h *= 2246822519u;
        return h ^ (h >> 13);
    }

    public int Draw(int fromU, int fromV, int toU, int toV)
    {
        int drawn = 0;
        foreach (var (u, v) in Line(fromU, fromV, toU, toV))
            if (Set(u, v, true)) drawn++;
        return drawn;
    }

    public int RubOut(int fromU, int fromV, int toU, int toV)
    {
        int rubbed = 0;
        foreach (var (u, v) in Line(fromU, fromV, toU, toV))
            for (int du = -1; du <= 1; du++)
                for (int dv = -1; dv <= 1; dv++)
                    if (Set(u + du, v + dv, false)) rubbed++;
        return rubbed;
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

    static bool Near(int u, int v) => u >= -Size && v >= -Size && u < 2 * Size && v < 2 * Size;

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
