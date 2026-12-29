using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class BeatTests
{
    const int Steps = 200;

    static readonly float[] turn = [.. Enumerable.Range(0, Steps).Select(i => Beat.BrightnessAt(i / (float)Steps))];

    [Fact]
    public void LeavesAreNeverOutNorTooBright() => Assert.All(turn, light => Assert.InRange(light, 0.25f, 0.95f));

    [Fact]
    public void ATurnFollowsTheOther()
    {
        Assert.Equal(Beat.BrightnessAt(0), Beat.BrightnessAt(1), 4);
        Assert.Equal(Beat.BrightnessAt(0.9f), Beat.BrightnessAt(-0.1f), 4);
        Assert.InRange(Math.Abs(turn[0] - turn[^1]), 0, 0.03f);
    }

    [Fact]
    public void ItKnocksTwice() => Assert.Equal(2, Enumerable.Range(1, Steps - 2).Count(i => turn[i] > turn[i - 1] && turn[i] >= turn[i + 1] && turn[i] > 0.5f));
}
