using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class SpellPicksTests
{
    static readonly List<Edition> editions = Edition.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets", "sylvaren", "config", "editions.json")));

    [Fact]
    public void AWorldAlwaysPicksTheSame() => Assert.Equal(SpellPicks.For(42, editions, null), SpellPicks.For(42, editions, null), new PicksComparer());

    [Fact]
    public void WorldsSpreadOverTheEditions() =>
        Assert.InRange(Enumerable.Range(0, 60).Select(seed => SpellPicks.For(seed, editions, null).Edition).Distinct().Count(), editions.Count / 2, editions.Count);

    [Fact]
    public void EverySpellGetsAPatternOfItsEdition()
    {
        var picks = SpellPicks.For(7, editions, null);
        Assert.All(Spell.All, s => Assert.InRange(picks.Patterns[s.Code], 0, editions[picks.Edition].Patterns[s.Code].Count - 1));
    }

    [Fact]
    public void ASavedWorldKeepsItsPicks()
    {
        var saved = new SpellPicks(3, new() { ["kindledspirit"] = 2 });
        var picks = SpellPicks.For(99, editions, saved);
        Assert.Equal(3, picks.Edition);
        Assert.Equal(2, picks.Patterns["kindledspirit"]);
    }

    [Fact]
    public void ASpellNewToASavedWorldIsPickedAsAFreshWorldWould()
    {
        var fresh = SpellPicks.For(5, editions, null);
        var older = SpellPicks.For(5, editions, new SpellPicks(fresh.Edition, []));
        Assert.Equal(fresh.Patterns["kindledspirit"], older.Patterns["kindledspirit"]);
    }

    [Fact]
    public void RunesWearTheMarksOfTheirEdition()
    {
        var exits = editions[0].Exits;
        var script = new WorldScript(11, exits);
        foreach (var (code, marks) in exits)
        {
            var figure = script.FigureOf(code);
            Assert.Equal(marks, Enumerable.Range(0, Figure.RingDots).Sum(dot => figure.MarkAt(dot) != Mark.None ? 1 << dot : 0));
            Assert.Equal(code, script.Read(figure.Turned(2))!.Code);
        }
    }

    sealed class PicksComparer : IEqualityComparer<SpellPicks>
    {
        public bool Equals(SpellPicks? a, SpellPicks? b) => a!.Edition == b!.Edition && a.Patterns.OrderBy(p => p.Key).SequenceEqual(b.Patterns.OrderBy(p => p.Key));

        public int GetHashCode(SpellPicks p) => p.Edition;
    }
}
