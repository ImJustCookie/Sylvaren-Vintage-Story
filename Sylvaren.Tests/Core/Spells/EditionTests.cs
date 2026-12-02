using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class EditionTests
{
    static readonly string text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets", "sylvaren", "config", "editions.json"));

    static readonly List<Edition> editions = Edition.Parse(text);

    [Fact]
    public void ThereAreEnoughEditions() => Assert.InRange(editions.Count, 10, int.MaxValue);

    [Fact]
    public void EveryEditionMarksEveryRuneOfEverySpell() =>
        Assert.All(editions, e => Assert.All(Spell.All.SelectMany(s => s.Slots).SelectMany(slot => slot), code => Assert.Contains(code, e.Exits.Keys)));

    [Fact]
    public void EverySpellHasSeveralPatternsInEveryEdition() =>
        Assert.All(editions, e => Assert.All(Spell.All, s => Assert.InRange(e.Patterns[s.Code].Count, 4, int.MaxValue)));

    [Fact]
    public void EveryStoredPatternIsHardButFair() =>
        Assert.All(editions, e => Assert.All(Spell.All, s => Assert.All(e.Patterns[s.Code], p => Assert.Null(p.Check(s, e.Exits)))));

    [Fact]
    public void WritingBackGivesTheSameFile() => Assert.Equal(text.TrimEnd(), Edition.Write(editions));
}
