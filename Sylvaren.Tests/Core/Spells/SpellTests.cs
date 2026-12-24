using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class SpellTests
{
    static Spell Spirit => Spell.All.Single(s => s.Code == "kindledspirit");

    [Fact]
    public void EverySpellHasItsOwnCode() => Assert.Equal(Spell.All.Count, Spell.All.Select(s => s.Code).Distinct().Count());

    [Fact]
    public void SpellsOnlyUseKnownRunes() =>
        Assert.All(Spell.All.SelectMany(s => s.Slots).SelectMany(slot => slot), code => Assert.Contains(Rune.All, r => r.Code == code));

    [Fact]
    public void OnlyOneSlotOffersAChoiceOfAtMostThree() =>
        Assert.All(Spell.All, s =>
        {
            Assert.True(s.Slots.Count(slot => slot.Count > 1) <= 1);
            Assert.InRange(s.Variants().Count(), 1, 3);
        });

    [Fact]
    public void TheKindledSpiritComesInTwoLights() =>
        Assert.Equal(["fael", "luna"], Spirit.Variants().Select(v => v[1]));

    [Fact]
    public void AWritingIsReadInAnyOrder() =>
        Assert.Equal(["eli", "fael", "niraen", "vasha"], Spirit.VariantOf(["vasha", "niraen", "eli", "fael"]));

    [Theory]
    [InlineData("eli", "fael")]
    [InlineData("eli", "fael", "niraen", "vasha", "vasha")]
    [InlineData("eli", "fael", "niraen")]
    [InlineData("eli", "vasha", "fael")]
    [InlineData("eli", "fael", "luna", "niraen")]
    public void AnythingElseIsNotTheSpell(params string[] written) => Assert.Null(Spirit.VariantOf(written));

    [Fact]
    public void EverySpellCastsAtLeastOnce() => Assert.All(Spell.All, s => Assert.InRange(s.Uses, 1, 255));

    [Fact]
    public void TheKindledSpiritLastsThreeCasts() => Assert.Equal(3, Spirit.Uses);

    [Fact]
    public void ACircleWearsOutAfterItsSpellsUses()
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", []);
        for (int cast = 0; cast < Spirit.Uses; cast++)
        {
            Assert.False(Spell.WornOut(circle));
            circle.Spend();
        }
        Assert.True(Spell.WornOut(circle));
        Assert.False(Spell.WornOut(new Circle()));
    }

    [Fact]
    public void ItsRunesComeInTheSpellsOrder() =>
        Assert.Equal(["eli", "fael", "luna", "niraen"], Spirit.InOrder(["niraen", "luna", "eli", "fael", "luna"]));

    [Fact]
    public void RunesOfOtherSpellsAreLeftOut() => Assert.Equal(["eli"], Spirit.InOrder(["eli", "shael"]));
}
