using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class GriefTests
{
    static readonly float[] felt = [.. Enumerable.Range(0, (int)(Grief.Seconds * 100) + 1).Select(i => Grief.Darkness(i / 100f))];

    [Fact]
    public void ItComesAndGoes()
    {
        Assert.InRange(felt[0], 0, 0.01f);
        Assert.InRange(felt[^1], 0, 0.05f);
        Assert.All(felt, dark => Assert.InRange(dark, 0, 1));
    }

    [Fact]
    public void TheyFallAndStandAgain()
    {
        Assert.Equal(0, Grief.ShareKneeling(0));
        Assert.Equal(1, Grief.ShareKneeling(2));
        Assert.Equal(0, Grief.ShareKneeling(Grief.Seconds));
    }

    [Fact]
    public void ItBeatsThreeTimesWeakerAndWeaker()
    {
        var beats = Enumerable.Range(1, felt.Length - 2).Where(i => felt[i] > felt[i - 1] && felt[i] >= felt[i + 1]).Select(i => felt[i]).ToList();
        Assert.Equal(Grief.Beats, beats.Count);
        Assert.Equal(beats.OrderDescending(), beats);
    }
}
