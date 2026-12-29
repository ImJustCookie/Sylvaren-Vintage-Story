using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class PactTests
{
    static readonly float[] pulse = [.. Enumerable.Range(0, (int)(Pact.Seconds * 100) + 1).Select(i => Pact.Pulse(i / 100f))];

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
        Assert.InRange(Pact.Pulse(Pact.In), 0, 0.01f);
        Assert.InRange(Pact.Pulse(Pact.Out), 0, 0.05f);
    }

    [Fact]
    public void ItIsOnlyAllThereAtTheLastBlow()
    {
        Assert.Equal(0, Pact.Near(Pact.In));
        Assert.All(Enumerable.Range(0, 610).Select(i => Pact.Near(i / 100f)), near => Assert.InRange(near, 0, 0.65f));
        Assert.Equal(1, Pact.Near(Pact.Last));
        Assert.Equal(0, Pact.Near(Pact.Seconds));
    }

    [Fact]
    public void TheNameIsWholeBeforeTheMagicComes()
    {
        Assert.True(Pact.Written(Pact.In) < 0);
        Assert.Equal(1, Pact.Written(Pact.Given));
    }
}
