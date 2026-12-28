using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Sylvaren.Book;
using Sylvaren.Core.Meditation;
using Sylvaren.Core.Runes;
using Sylvaren.FloorCircle;
using Sylvaren.Ritual;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Meditation;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class RevealRune
{
    public string Rune = "";
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class Sight
{
    public List<string> Runes = [];
    public List<double> X = [];
    public List<double> Y = [];
    public List<double> Z = [];

    public static Sight Of(IEnumerable<Point> points)
    {
        var sight = new Sight();
        foreach (var point in points)
        {
            sight.Runes.Add(point.Rune);
            sight.X.Add(point.At.X);
            sight.Y.Add(point.At.Y);
            sight.Z.Add(point.At.Z);
        }
        return sight;
    }

    public IEnumerable<Point> Points() =>
        Runes.Take(new[] { X.Count, Y.Count, Z.Count }.Min()).Select((rune, i) => new Point(rune, (X[i], Y[i], Z[i])));
}

public sealed class Visions
{
    const int Every = 2000;
    const long BlocksEvery = 10000;

    readonly ICoreServerAPI api;
    readonly Focus focus;
    readonly IServerNetworkChannel channel;
    readonly Dictionary<string, List<Point>> shown = [];
    readonly Dictionary<string, long> since = [];
    readonly Dictionary<string, (BlockPos Circle, long At, List<(Trace Trace, (double, double, double) At, BlockPos From)> Traces)> walked = [];

    public Visions(ICoreServerAPI api, Focus focus, IServerNetworkChannel channel)
    {
        this.api = api;
        this.focus = focus;
        this.channel = channel;
        api.Event.RegisterGameTickListener(_ => Step(), Every);
        api.Event.PlayerDisconnect += player =>
        {
            shown.Remove(player.PlayerUID);
            walked.Remove(player.PlayerUID);
            since.Remove(player.PlayerUID);
        };
    }

    void Step()
    {
        foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>())
        {
            var points = Meditating(player.PlayerUID) is { } pos
                ? Surroundings.Of(api, player, pos.ToVec3d().Add(0.5, 0, 0.5), Blocks(player.PlayerUID, pos))
                : Forget(player.PlayerUID);
            if (points.SequenceEqual(shown.GetValueOrDefault(player.PlayerUID) ?? [])) continue;
            shown[player.PlayerUID] = points;
            channel.SendPacket(Sight.Of(points), player);
        }
    }

    public void Reveal(IServerPlayer player, RevealRune message)
    {
        string uid = player.PlayerUID;
        if (string.IsNullOrEmpty(message.Rune) || !Rune.All.Any(rune => rune.Code == message.Rune)) return;
        if (Meditating(uid) == null || !since.TryGetValue(uid, out long from) || !shown.TryGetValue(uid, out var points)) return;
        if (api.ModLoader.GetModSystem<SylvarenModSystem>().Script is not { } script) return;
        long now = api.World.ElapsedMilliseconds;
        if (!Vision.CanReveal(message.Rune, points, (now - from) / 1000.0, SylvarenConfig.RevealSecondsOf(api.World))) return;
        since[uid] = now;
        SpellBook.Learn(player, message.Rune, script);
    }

    BlockPos? Meditating(string uid) =>
        focus.CircleOf(uid) is { } pos && BlockEntityCircle.At(api.World, pos) is { Circle.IsMeditation: true } ? pos : null;

    List<(Trace Trace, (double, double, double) At, BlockPos From)> Blocks(string uid, BlockPos circle)
    {
        long now = api.World.ElapsedMilliseconds;
        since.TryAdd(uid, now);
        if (walked.TryGetValue(uid, out var last) && last.Circle == circle && now - last.At < BlocksEvery)
        {
            last.Traces.RemoveAll(trace => !Surroundings.Holds(api.World, trace));
            return last.Traces;
        }
        var traces = Surroundings.Blocks(api.World, circle.ToVec3d().Add(0.5, 0, 0.5));
        walked[uid] = (circle, now, traces);
        return traces;
    }

    List<Point> Forget(string uid)
    {
        walked.Remove(uid);
        since.Remove(uid);
        return [];
    }
}
