using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class FamiliarFormTests
{
    [Theory]
    [InlineData("fael", "salamander")]
    [InlineData("lumin", "drake")]
    [InlineData("luna", "axolotl")]
    public void TheLightRuneGivesTheForm(string light, string form) =>
        Assert.Equal(form, FamiliarForm.Of(["eli", light, "orin", "niraen"]));

    [Fact]
    public void EveryLightRuneHasAForm() =>
        Assert.All(Rune.All.Where(r => r.Role == "light"), r => Assert.NotNull(FamiliarForm.Of([r.Code])));

    [Fact]
    public void NoLightCallsNoFamiliar() => Assert.Null(FamiliarForm.Of(["eli", null, "niraen"]));
}
