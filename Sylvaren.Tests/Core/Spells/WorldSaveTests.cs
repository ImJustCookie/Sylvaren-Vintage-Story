using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class WorldSaveTests
{
    const string Spirit = "kindledspirit";

    static readonly List<Edition> editions = Edition.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets", "sylvaren", "config", "editions.json")));

    static WorldSave Fresh(long seed) => WorldSave.For(seed, editions, null);

    static WorldSave Reloaded(WorldSave save) => WorldSave.Read(save.Write())!;

    [Fact]
    public void ANewWorldAlwaysStartsTheSame() => Assert.Equal(Fresh(42).Write(), Fresh(42).Write());

    [Fact]
    public void WorldsSpreadOverTheEditions() =>
        Assert.InRange(Enumerable.Range(0, 60).Select(seed => Fresh(seed).Edition).Distinct().Count(), editions.Count / 2, editions.Count);

    [Fact]
    public void EverySpellGetsAPatternOfItsEdition()
    {
        var save = Fresh(7);
        Assert.All(Spell.All, s => Assert.Contains(save.Spells[s.Code].Pattern, editions[save.Edition].Patterns[s.Code]));
    }

    [Fact]
    public void AWorldComesBackAsItWasSaved()
    {
        var save = Fresh(9);
        Assert.Equal(save.Write(), Reloaded(save).Write());
        Assert.Equal(save.Figures, Reloaded(save).Figures);
        Assert.Equal(save.Spells[Spirit].Pattern.Lines, Reloaded(save).Spells[Spirit].Pattern.Lines);
    }

    [Fact]
    public void SavedRunesAndPuzzlesDoNotMove()
    {
        // another world's save: nothing in it is what this seed would draw
        var saved = Fresh(1);
        var loaded = WorldSave.For(99, editions, Reloaded(saved));
        Assert.NotEqual(Fresh(99).Write(), saved.Write());
        Assert.Equal(saved.Write(), loaded.Write());
    }

    [Fact]
    public void ANewRuneIsAddedWithoutMovingTheOthers()
    {
        var saved = Reloaded(Fresh(1));
        saved.Figures.Remove("thal");
        var loaded = WorldSave.For(99, editions, saved);
        Assert.All(saved.Figures, rune => Assert.Equal(rune.Value, loaded.Figures[rune.Key]));
        Assert.True(loaded.Figures["thal"].IsValid);
    }

    [Fact]
    public void ARemovedRuneIsForgotten()
    {
        var saved = Reloaded(Fresh(1));
        saved.Figures["vasha"] = new Figure(63, 1);
        Assert.Equal(Rune.All.Select(r => r.Code), WorldSave.For(1, editions, saved).Figures.Keys);
    }

    [Fact]
    public void NamesAreKept()
    {
        var saved = Fresh(1);
        saved.Names!["bob"] = new Figure(63, 1);
        Assert.Equal(saved.Names, WorldSave.For(1, editions, Reloaded(saved)).Names);
        Assert.Empty(WorldSave.For(1, editions, saved with { Names = null }).Names!);
    }

    [Fact]
    public void OnlyAChangedSpellGetsANewPuzzle()
    {
        var saved = Reloaded(Fresh(1));
        var old = editions[saved.Edition].Patterns[Spirit].First(p => p != Fresh(1).Spells[Spirit].Pattern);
        saved.Spells[Spirit] = new([["eli"], ["fael", "luna"], ["niraen"], ["thal"]], old);
        Assert.Same(old, WorldSave.For(1, editions, saved).Spells[Spirit].Pattern);
        saved.Spells[Spirit] = new([["eli"], ["fael", "luna"], ["niraen"], ["vasha"]], old);
        Assert.NotEqual(old, WorldSave.For(1, editions, saved).Spells[Spirit].Pattern);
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
}
