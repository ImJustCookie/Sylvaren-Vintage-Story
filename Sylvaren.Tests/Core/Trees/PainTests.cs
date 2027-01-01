using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class PainTests
{
    [Theory]
    [InlineData(15, 3, 3)]
    [InlineData(4, 3, 3)]
    [InlineData(2.5f, 3, 1.5f)]
    [InlineData(1, 3, 0)]
    [InlineData(0.4f, 3, 0)]
    public void ItNeverKills(float health, float much, float taken) => Assert.Equal(taken, Pain.Bearable(health, much));
}
