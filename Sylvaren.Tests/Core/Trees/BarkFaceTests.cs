using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class BarkFaceTests
{
    static List<BarkFace> BarkOf(int seed, int height)
    {
        var logs = new Wood(new Skeleton(seed), height).Logs;
        return [.. from log in logs from side in Enumerable.Range(0, 4) let face = new BarkFace(log, side) where !logs.Contains(face.Front) select face];
    }

    [Fact]
    public void WhatIsStillBarkStays()
    {
        BarkFace kept = new((0, 3, 0), 0), covered = new((0, 4, 0), 0);
        Assert.Equal([new((1, 3, 0), 0), kept], BarkFace.OnNewBark([covered, kept], [kept, new((1, 3, 0), 0)]));
    }

    [Fact]
    public void AThickerTrunkBringsThemOut() =>
        Assert.Equal([new BarkFace((0, 4, -2), 0)], BarkFace.OnNewBark([new((0, 4, 0), 0)], [new((0, 4, -2), 0), new((2, 4, 0), 0), new((0, 4, 2), 2)]));

    [Fact]
    public void AnotherSideRatherThanLost() =>
        Assert.Equal([new BarkFace((3, 9, 0), 1)], BarkFace.OnNewBark([new((0, 4, 0), 0)], [new((3, 9, 0), 1)]));

    [Fact]
    public void NoneIsForgottenWithoutBark() => Assert.Equal([new BarkFace((0, 4, 0), 0)], BarkFace.OnNewBark([new((0, 4, 0), 0)], []));

    [Fact]
    public void RunesKeepTheirSideAllTheLifeOfATree() => Parallel.For(1, 9, seed =>
    {
        IReadOnlyList<BarkFace> runes = [.. BarkOf(seed, 10).Where(face => face.At.Y < 6).Take(20)];
        foreach (int height in Growth.Heights.Skip(1))
        {
            var bark = BarkOf(seed, height);
            var carried = BarkFace.OnNewBark(runes, bark);
            Assert.Equal(runes.Count, carried.Distinct().Count());
            Assert.All(carried, face => Assert.Contains(face, bark));
            Assert.Equal(runes.Select(face => face.Side), carried.Select(face => face.Side));
            runes = carried;
        }
    });
}
