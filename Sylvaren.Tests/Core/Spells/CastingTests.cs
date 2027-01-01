using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class CastingTests
{
    static readonly Edition edition = Edition.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "assets", "sylvaren", "config", "editions.json")))[0];
    static readonly Spell spirit = Spell.All.Single(s => s.Code == "kindledspirit");
    static readonly SpellPattern pattern = edition.Patterns["kindledspirit"][0];
    static readonly WorldScript script = new(3, edition.Exits);

    static int LightPlace => pattern.Places[1];

    static Circle Laid(string light = "fael")
    {
        var circle = new Circle();
        var board = Enumerable.Repeat(-1, Layout.Places).ToArray();
        for (int slot = 0; slot < spirit.Slots.Count; slot++)
        {
            string code = slot == 1 ? light : spirit.Slots[slot][0];
            circle.SetFigure(pattern.Places[slot], script.FigureOf(code).Turned(pattern.Turns[slot]));
            board[pattern.Places[slot]] = slot;
        }
        var sizes = Puzzle.SmallestSizes(board, pattern.Lines)!;
        foreach (int place in pattern.Places) circle.SetSize(place, sizes[place]);
        foreach (var (a, b) in pattern.Lines) circle.AddLine(a, b);
        circle.Choose("kindledspirit", pattern.Given());
        return circle;
    }

    static Dictionary<int, string> Candle => new() { [LightPlace] = "game:candle" };

    static Hint? Failure(Circle circle, Dictionary<int, string>? offered = null) => Casting.Read(circle, script, offered ?? Candle).Failure;

    [Fact]
    public void AWellWrittenCircleCastsItsSpell()
    {
        var casting = Casting.Read(Laid(), script, Candle);
        Assert.Null(casting.Failure);
        Assert.Equal(spirit, casting.Spell);
        Assert.Equal(["eli", "fael", "niraen", "thal"], casting.Variant);
        Assert.Equal([LightPlace], casting.Burnt);
    }

    [Fact]
    public void AnotherLightGivesAnotherVariant() =>
        Assert.Equal(["eli", "luna", "niraen", "thal"], Casting.Read(Laid("luna"), script, Candle).Variant);

    [Fact]
    public void ACircleWithoutASpellCastsNothing()
    {
        var circle = Laid();
        circle.Choose(null, []);
        Assert.Equal(Hint.NoSpell, Failure(circle));
    }

    [Fact]
    public void ACircleOlderThanItsSpellCastsNothing()
    {
        var circle = Laid();
        circle.Choose("kindledspirit", [new Anchor(LightPlace, spirit.Slots.Count, 0)]);
        Assert.Equal(Hint.Sign, Failure(circle));
    }

    [Fact]
    public void AScribbleIsCalledOut()
    {
        var circle = Laid();
        int free = Enumerable.Range(0, Layout.Places).First(p => !pattern.Places.Contains(p));
        circle.SetFigure(free, default(Figure).With(0, 1).With(1, 2).With(2, 3));
        Assert.Equal(Hint.Scribble, Failure(circle));
    }

    [Fact]
    public void AMissingRuneIsNotTheSpell()
    {
        var circle = Laid();
        circle.SetFigure(pattern.Places[2], default);
        Assert.Equal(Hint.NotTheSpell, Failure(circle));
    }

    [Fact]
    public void ARuneTurnedAgainstItsSignBreaksIt()
    {
        var circle = Laid();
        int place = pattern.Given().First().Place;
        circle.SetFigure(place, circle.FigureAt(place).Turned(1));
        Assert.Equal(Hint.Sign, Failure(circle));
    }

    [Fact]
    public void AMissingLineLeavesAnOpenMark()
    {
        var circle = Laid();
        var (a, b) = pattern.Lines[0];
        circle.RemoveLine(a, b);
        Assert.Equal(Hint.OpenMark, Failure(circle));
    }

    [Fact]
    public void TheLightRuneWantsACandle()
    {
        Assert.Equal(Hint.NoOffering, Failure(Laid(), []));
        Assert.Equal(Hint.NoOffering, Failure(Laid(), new() { [LightPlace] = "game:torch" }));
    }

    [Fact]
    public void OfferingsSitOnRealSlots() =>
        Assert.All(Spell.All, s => Assert.All(s.OfferingBySlot.Keys, slot => Assert.InRange(slot, 0, s.Slots.Count - 1)));
}
