using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class PactTests
{
    static readonly float[] pulse = [.. Enumerable.Range(0, (int)(Pact.Seconds * 100) + 1).Select(i => Pact.PulseUnderHand(i / 100f))];

    [Fact]
    public void TheTreeBeatsStrongerAndStronger()
    {
        var beats = Enumerable.Range(1, pulse.Length - 2).Where(i => pulse[i] > 0.1f && pulse[i] > pulse[i - 1] && pulse[i] >= pulse[i + 1]).Select(i => pulse[i]).ToList();
        Assert.Equal(Pact.Beats, beats.Count);
        Assert.Equal(beats.Order(), beats);
    }

    [Fact]
    public void ItOnlyBeatsWithTheArmInside()
    {
        Assert.InRange(Pact.PulseUnderHand(Pact.ArmIsIn), 0, 0.01f);
        Assert.InRange(Pact.PulseUnderHand(Pact.ArmIsOut), 0, 0.05f);
    }

    [Fact]
    public void ItIsOnlyAllThereAtTheLastBlow()
    {
        Assert.Equal(0, Pact.MagicNearness(Pact.ArmIsIn));
        Assert.All(Enumerable.Range(0, 610).Select(i => Pact.MagicNearness(i / 100f)), near => Assert.InRange(near, 0, 0.65f));
        Assert.Equal(1, Pact.MagicNearness(Pact.LastBlow));
        Assert.Equal(0, Pact.MagicNearness(Pact.Seconds));
    }

    [Fact]
    public void TheNameIsWholeBeforeTheMagicComes()
    {
        Assert.True(Pact.ShareOfNameWritten(Pact.ArmIsIn) < 0);
        Assert.Equal(1, Pact.ShareOfNameWritten(Pact.NameIsGiven));
    }
}
