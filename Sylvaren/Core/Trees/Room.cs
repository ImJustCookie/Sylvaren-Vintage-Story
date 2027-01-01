namespace Sylvaren.Core.Trees;

public enum Site
{
    Free,
    Natural,
    Built,
    Hung,
}

public sealed class Room
{
    const double TrunkInTheWay = 0.1, CrownLeft = 0.6;
    const int FewLogs = 5;
    const int Gap = 2, Headroom = 2;
    const int Walls = 4, Roof = 6;

    readonly Func<Spot, Site> look;
    readonly Dictionary<Spot, Site> seen = [];
    readonly HashSet<Spot> standing = [];

    public Room(Wood wood, Leaves leaves, Func<Spot, Site> look)
    {
        this.look = look;
        if (HasRoomForWood((0, 0, 0))) standing.Add((0, 0, 0));
        GrowFromWhatStands(wood.Logs, HasRoomForWood);
        GrowFromWhatStands(wood.Twigs, HasRoomForLeaf);
        var bearers = NearestBearers(wood.Logs.Concat(wood.Twigs), leaves.Blocks.Contains);
        GrowFromWhatStands(leaves.Blocks.Where(leaf => standing.Contains(bearers[leaf])).ToHashSet(), HasRoomForLeaf);

        Wood = new Wood(wood, standing);
        Leaves = new Leaves(leaves, standing);
        Heart = wood.Heart is { } best && best.Blocks.All(standing.Contains) && IsInTheOpen(best) ? best : HeartPlace.OtherPlaces(Wood, Leaves).FirstOrDefault(IsInTheOpen);
        IsTight = Heart == null || IsTrunkBlocked(wood) || standing.Count < CrownLeft * (wood.Logs.Count + wood.Twigs.Count + leaves.Blocks.Count);
    }

    public Wood Wood { get; }

    public Leaves Leaves { get; }

    public HeartPlace? Heart { get; }

    public bool IsTight { get; }

    void GrowFromWhatStands(IReadOnlySet<Spot> blocks, Func<Spot, bool> hasRoom) =>
        standing.UnionWith(Cell.Reached(standing, block => blocks.Contains(block) && hasRoom(block)));

    internal static Dictionary<Spot, Spot> NearestBearers(IEnumerable<Spot> wood, Func<Spot, bool> hangs)
    {
        var bearers = wood.ToDictionary(block => block);
        var next = new Queue<Spot>(bearers.Keys);
        while (next.TryDequeue(out var block))
            foreach (var near in Cell.Around(block))
                if (hangs(near) && bearers.TryAdd(near, bearers[block])) next.Enqueue(near);
        return bearers;
    }

    bool HasRoomForWood(Spot at) =>
        !IsBuilt(at) && !Enumerable.Range(1, Headroom).Any(down => SiteAt((at.X, at.Y - down, at.Z)) == Site.Built) && !IsUnderARoof(at);

    bool HasRoomForLeaf(Spot at)
    {
        for (int x = -Gap; x <= Gap; x++)
            for (int y = -Gap; y <= Gap; y++)
                for (int z = -Gap; z <= Gap; z++)
                    if (IsBuilt((at.X + x, at.Y + y, at.Z + z))) return false;
        return !IsUnderARoof(at);
    }

    bool IsUnderARoof(Spot at) => at.Y is >= 0 and <= Walls && Enumerable.Range(1, Roof).Any(up => SiteAt((at.X, at.Y + up, at.Z)) == Site.Built);

    bool IsInTheOpen(HeartPlace place) =>
        place.Blocks.All(at => SiteAt(at) == Site.Free && SiteAt(Cell.Beside(at, place.Side)) == Site.Free);

    bool IsTrunkBlocked(Wood wood)
    {
        int waist = Math.Max(2, (int)wood.Height / 12), top = Math.Max(3, (int)wood.Height / 8);
        var trunk = wood.Logs.Where(log => log.Y >= 0 && log.Y <= top && wood.Logs.Contains((log.X, waist, log.Z))).ToList();
        int blocked = trunk.Count(log => !standing.Contains(log));
        return blocked >= FewLogs && blocked > trunk.Count * TrunkInTheWay;
    }

    bool IsBuilt(Spot at) => SiteAt(at) is Site.Built or Site.Hung;

    Site SiteAt(Spot at)
    {
        if (!seen.TryGetValue(at, out var site)) seen[at] = site = look(at);
        return site;
    }
}
