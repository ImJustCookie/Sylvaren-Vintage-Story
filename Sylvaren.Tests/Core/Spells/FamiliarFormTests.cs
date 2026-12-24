using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class FamiliarFormTests
{
    [Theory]
    [InlineData("fael", "salamander")]
    [InlineData("luna", "axolotl")]
    public void TheLightRuneGivesTheForm(string light, string form) =>
        Assert.Equal(form, FamiliarForm.Of(["eli", light, "niraen", "vasha"]));

    [Fact]
    public void EveryLightASpellOffersHasAForm() =>
        Assert.All(Spell.All.SelectMany(s => s.Slots).SelectMany(slot => slot).Where(code => Rune.All.Single(r => r.Code == code).Role == "light"),
            code => Assert.NotNull(FamiliarForm.Of([code])));

    [Fact]
    public void NoLightCallsNoFamiliar() => Assert.Null(FamiliarForm.Of(["eli", null, "niraen"]));
}
