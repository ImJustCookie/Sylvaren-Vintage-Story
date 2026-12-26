using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Sylvaren.Core.Trees;

public sealed class Leaves
{
    // nobody sees deeper into the crown
    const float Thickness = 2.6f;

    static readonly (int X, int Y, int Z)[] sides = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];

    readonly Wood wood;
    readonly HashSet<(int X, int Y, int Z)> blocks = [];

    public Leaves(Wood wood)
    {
        this.wood = wood;
        AlongTwigs();
        Tufts();
        blocks.ExceptWith(wood.Logs);
        blocks.ExceptWith(wood.Twigs);
        Hang();
        DropLoose();
    }

    public IReadOnlySet<(int X, int Y, int Z)> Blocks => blocks;

    void AlongTwigs()
    {
        foreach (var twig in wood.Twigs)
            for (int i = 0; i < sides.Length; i++)
                if (Noise(twig.X, twig.Y, twig.Z, 10 + i) < 0.28f) blocks.Add(Beside(twig, sides[i]));
    }

    void Tufts()
    {
        var depths = new Dictionary<(int X, int Y, int Z), float>();
        foreach (var (at, grown) in wood.Tips) Tuft(depths, at, wood.Tuft * (0.5f + 0.5f * grown));
        blocks.UnionWith(depths.Where(leaf => leaf.Value < Thickness).Select(leaf => leaf.Key));
    }

    // round, flat, and open below so the wood shows
    void Tuft(Dictionary<(int X, int Y, int Z), float> depths, Vector3 tip, float radius)
    {
        var (tx, ty, tz) = Block(tip);
        float r = radius * (0.85f + 0.3f * Noise(tx, ty, tz, 3)), up = r * 0.75f, down = r * 0.45f;
        var middle = tip + Vector3.UnitY * 0.25f * r;
        var low = Block(middle - new Vector3(r + 1, down + 1, r + 1));
        var high = Block(middle + new Vector3(r + 1, up + 1, r + 1));
        for (int x = low.X; x <= high.X; x++)
            for (int y = low.Y; y <= high.Y; y++)
                for (int z = low.Z; z <= high.Z; z++)
                {
                    var from = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) - middle;
                    from.Y *= r / (from.Y > 0 ? up : down);
                    float depth = r - from.Length();
                    // ragged edges
                    if (depth > (Noise(x, y, z, 1) - 0.35f) * 1.1f) depths[(x, y, z)] = MathF.Max(depth, depths.GetValueOrDefault((x, y, z)));
                }
    }

    // mostly at the rim
    void Hang()
    {
        if (wood.Size <= 0.2f) return;
        var middle = wood.Tips.Aggregate(Vector3.Zero, (sum, tip) => sum + tip.At) / wood.Tips.Count;
        float Out(Vector3 at) => new Vector2(at.X - middle.X, at.Z - middle.Z).Length();
        float rim = wood.Tips.Max(tip => Out(tip.At));
        foreach (var (at, grown) in wood.Tips)
        {
            var (x, y, z) = Block(at);
            float edge = Out(at) / rim;
            if (grown > 0.4f && Noise(x, y, z, 20) < 0.1f + 0.6f * edge * edge) HangFrom(at, edge);
        }
    }

    void HangFrom(Vector3 tip, float edge)
    {
        var (tx, ty, tz) = Block(tip);
        var (x, y, z) = Block(tip + wood.Tuft * new Vector3(Noise(tx, 0, 0, 21) - 0.5f, 0, Noise(0, 0, tz, 22) - 0.5f));
        while (y > tip.Y - 5 && Taken((x, y, z))) y--;
        if (!Taken((x, y + 1, z))) return;

        int length = 1 + (int)((1 + 5 * Noise(x, y, z, 23)) * wood.Size * (0.4f + 0.6f * edge));
        for (int down = 0; down < length; down++)
        {
            Add((x, y - down, z));
            // wide at the top, one leaf at the end
            if (down > length * 0.45f) continue;
            foreach (var side in sides.Where(side => side.Y == 0))
            {
                var leaf = Beside((x, y - down, z), side);
                if (Noise(leaf.X, y, leaf.Z, 24) < 0.75f && Taken((leaf.X, leaf.Y + 1, leaf.Z))) Add(leaf);
            }
        }
    }

    void DropLoose()
    {
        var held = new HashSet<(int X, int Y, int Z)>();
        var next = new Queue<(int X, int Y, int Z)>(wood.Logs.Concat(wood.Twigs));
        while (next.TryDequeue(out var block))
            foreach (var side in sides)
                if (Beside(block, side) is var leaf && blocks.Contains(leaf) && held.Add(leaf)) next.Enqueue(leaf);
        blocks.IntersectWith(held);
    }

    bool Taken((int X, int Y, int Z) block) => blocks.Contains(block) || wood.Logs.Contains(block) || wood.Twigs.Contains(block);

    void Add((int X, int Y, int Z) block)
    {
        if (!Taken(block)) blocks.Add(block);
    }

    // the same for the same tree and block, 0 to 1
    float Noise(int x, int y, int z, int salt)
    {
        unchecked
        {
            uint h = (uint)(wood.Seed * 73856093 ^ x * 19349663 ^ y * 83492791 ^ z * 1640531527 ^ salt * 961748941);
            h ^= h >> 15;
            h *= 2246822519;
            h ^= h >> 13;
            h *= 3266489917;
            h ^= h >> 16;
            return h / (float)uint.MaxValue;
        }
    }

    static (int X, int Y, int Z) Beside((int X, int Y, int Z) block, (int X, int Y, int Z) side) => (block.X + side.X, block.Y + side.Y, block.Z + side.Z);

    static (int X, int Y, int Z) Block(Vector3 at) => ((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y), (int)MathF.Floor(at.Z));
}
