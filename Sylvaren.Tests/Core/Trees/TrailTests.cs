using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class TrailTests
{
    [Fact]
    public void ANewcomerDoesNotCountYet() => Assert.False(new Trail(0, 0).IsFree(5));

    [Fact]
    public void AnAnimalThatWentFarCounts() => Assert.True(new Trail(0, 0).MovedTo(9, 9, 5).IsFree(5));

    [Fact]
    public void ManyStepsAddUpToAWalk() =>
        Assert.True(Enumerable.Range(1, 12).Aggregate(new Trail(0, 0), (trail, step) => trail.MovedTo(step, 0, 5)).IsFree(5));

    [Fact]
    public void PacingInAPenNeverCounts() =>
        Assert.False(Enumerable.Range(0, 100).Aggregate(new Trail(0, 0), (trail, step) => trail.MovedTo(step % 2 * 8, step % 3 * 4, 5)).IsFree(5));

    [Fact]
    public void OnePennedLaterStopsCounting()
    {
        var trail = new Trail(0, 0).MovedTo(20, 0, 5).MovedTo(22, 0, 8);
        Assert.True(trail.IsFree(8));
        Assert.False(trail.IsFree(8.1));
    }
}
