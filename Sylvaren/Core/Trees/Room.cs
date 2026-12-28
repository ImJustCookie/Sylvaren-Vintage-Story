using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

public enum Site
{
    Free,
    // the land and what grows on it: never replaced, but a tree may touch it
    Natural,
    Built,
}

// the part of a tree that can stand among what players built, and whether that is enough of it
public sealed class Room
{
    const double TrunkInTheWay = 0.1, CrownLeft = 0.6;
    const int FewLogs = 5;
    const int Gap = 2, Headroom = 2;
    const int Walls = 4, Roof = 6;

    readonly Func<(int X, int Y, int Z), Site> look;
    readonly Dictionary<(int X, int Y, int Z), Site> seen = [];
    readonly HashSet<(int X, int Y, int Z)> standing = [];

    public Room(Wood wood, Leaves leaves, Func<(int X, int Y, int Z), Site> look)
    {
        this.look = look;
        if (HasRoomForWood((0, 0, 0))) standing.Add((0, 0, 0));
        Spread(wood.Logs, HasRoomForWood);
        Spread(wood.Twigs, HasRoomForLeaf);
        // a leaf goes with the branch it hangs from
        var bearers = Bearers(wood.Logs.Concat(wood.Twigs), leaves.Blocks.Contains);
        Spread(leaves.Blocks.Where(leaf => standing.Contains(bearers[leaf])).ToHashSet(), HasRoomForLeaf);

        Wood = new Wood(wood, standing);
        Leaves = new Leaves(leaves, standing);
        Heart = wood.Heart is { } best && best.Blocks.All(standing.Contains) && IsInTheOpen(best) ? best : HeartPlace.Find(Wood, Leaves).FirstOrDefault(IsInTheOpen);
        IsTight = Heart == null || IsTrunkBlocked(wood) || standing.Count < CrownLeft * (wood.Logs.Count + wood.Twigs.Count + leaves.Blocks.Count);
    }

    public Wood Wood { get; }

    public Leaves Leaves { get; }

    public HeartPlace? Heart { get; }

    public bool IsTight { get; }

    // from what stands already, so nothing grows on behind a wall
    void Spread(IReadOnlySet<(int X, int Y, int Z)> blocks, Func<(int X, int Y, int Z), bool> hasRoom)
    {
        var next = new Queue<(int X, int Y, int Z)>(standing);
        while (next.TryDequeue(out var block))
            foreach (var near in Cell.Around(block))
                if (blocks.Contains(near) && !standing.Contains(near) && hasRoom(near))
                {
                    standing.Add(near);
                    next.Enqueue(near);
                }
    }

    // the nearest wood each hanging block is held by
    internal static Dictionary<(int X, int Y, int Z), (int X, int Y, int Z)> Bearers(IEnumerable<(int X, int Y, int Z)> wood, Func<(int X, int Y, int Z), bool> hangs)
    {
        var bearers = wood.ToDictionary(block => block);
        var next = new Queue<(int X, int Y, int Z)>(bearers.Keys);
        while (next.TryDequeue(out var block))
            foreach (var near in Cell.Around(block))
                if (hangs(near) && bearers.TryAdd(near, bearers[block])) next.Enqueue(near);
        return bearers;
    }

    bool HasRoomForWood((int X, int Y, int Z) at) =>
        !IsBuilt(at) && !Enumerable.Range(1, Headroom).Any(down => IsBuilt((at.X, at.Y - down, at.Z))) && !IsIndoors(at);

    bool HasRoomForLeaf((int X, int Y, int Z) at)
    {
        for (int x = -Gap; x <= Gap; x++)
            for (int y = -Gap; y <= Gap; y++)
                for (int z = -Gap; z <= Gap; z++)
                    if (IsBuilt((at.X + x, at.Y + y, at.Z + z))) return false;
        return !IsIndoors(at);
    }

    // a hut without a door is still a hut
    bool IsIndoors((int X, int Y, int Z) at) => at.Y is >= 0 and <= Walls && Enumerable.Range(1, Roof).Any(up => IsBuilt((at.X, at.Y + up, at.Z)));

    bool IsInTheOpen(HeartPlace place) =>
        place.Blocks.All(at => SiteAt(at) == Site.Free && SiteAt(Cell.Beside(at, place.Side)) == Site.Free);

    // without its roots
    bool IsTrunkBlocked(Wood wood)
    {
        int waist = Math.Max(2, (int)wood.Height / 12), top = Math.Max(3, (int)wood.Height / 8);
        var trunk = wood.Logs.Where(log => log.Y >= 0 && log.Y <= top && wood.Logs.Contains((log.X, waist, log.Z))).ToList();
        int blocked = trunk.Count(log => !standing.Contains(log));
        return blocked >= FewLogs && blocked > trunk.Count * TrunkInTheWay;
    }

    bool IsBuilt((int X, int Y, int Z) at) => SiteAt(at) == Site.Built;

    Site SiteAt((int X, int Y, int Z) at)
    {
        if (!seen.TryGetValue(at, out var site)) seen[at] = site = look(at);
        return site;
    }
}
