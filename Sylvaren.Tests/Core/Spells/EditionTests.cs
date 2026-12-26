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
    public void TheMarksOfAnEditionNeverChange() =>
        Assert.Equal([
            "28 24 24 4 20",
            "16 8 8 4 28",
            "16 16 16 12 12",
            "16 4 4 8 28",
            "8 8 8 24 12",
            "40 16 16 12 8",
            "12 24 24 4 8",
            "12 24 24 56 8",
            "8 24 24 4 34",
            "28 12 12 16 20",
            "16 12 12 20 28",
            "16 8 8 12 36",
        ], editions.Take(12).Select(e => string.Join(" ", new[] { "eli", "fael", "luna", "niraen", "thal" }.Select(code => e.Exits[code]))));

    [Fact]
    public void WritingBackGivesTheSameFile() => Assert.Equal(text.TrimEnd(), Edition.Write(editions));
}
