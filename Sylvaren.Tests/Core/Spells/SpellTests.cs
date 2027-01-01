using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;
using Sylvaren.Core.Trees;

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
        Assert.Equal(["eli", "fael", "niraen", "thal"], Spirit.VariantOf(["thal", "niraen", "eli", "fael"]));

    [Theory]
    [InlineData("eli", "fael")]
    [InlineData("eli", "fael", "niraen", "thal", "thal")]
    [InlineData("eli", "fael", "niraen")]
    [InlineData("eli", "thal", "fael")]
    [InlineData("eli", "fael", "luna", "niraen")]
    public void AnythingElseIsNotTheSpell(params string[] written) => Assert.Null(Spirit.VariantOf(written));

    [Theory]
    [InlineData(true, "eli", "fael", "niraen", "thal")]
    [InlineData(true, "eli", "fael", "luna", "niraen", "thal")]
    [InlineData(false, "eli", "fael", "niraen")]
    [InlineData(false, "eli", "fael", "niraen", "thal", "vasha")]
    [InlineData(false)]
    public void ASpellStaysSolvedOnlyWhileItsRunesHold(bool solved, params string[] runes) => Assert.Equal(solved, Spirit.IsSolvedBy(runes));

    [Fact]
    public void EverySpellHasAPriceTheBiggestTreeCanPay() => Assert.All(Spell.All, s => Assert.InRange(s.Price, 1, Reserve.Most(70)));

    [Fact]
    public void AYoungTreeCanCallTheKindledSpirit()
    {
        Assert.True(Spirit.IsRitual);
        Assert.InRange(Spirit.Price, 1, Reserve.Most(10));
    }

    [Fact]
    public void ACircleBurnsWithItsSpell()
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", []);
        Assert.False(circle.IsBurnt);
        circle.Spend();
        Assert.True(circle.IsBurnt);
        circle.Choose("kindledspirit", []);
        Assert.False(circle.IsBurnt);
    }

    [Fact]
    public void ItsRunesComeInTheSpellsOrder() =>
        Assert.Equal(["eli", "fael", "luna", "niraen"], Spirit.InSpellOrder(["niraen", "luna", "eli", "fael", "luna"]));

    [Fact]
    public void RunesOfOtherSpellsAreLeftOut() => Assert.Equal(["eli"], Spirit.InSpellOrder(["eli", "shael"]));
}
