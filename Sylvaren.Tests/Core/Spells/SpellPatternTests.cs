using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;

namespace Sylvaren.Tests.Core.Spells;

public class SpellPatternTests
{
    static readonly Spell spell = new("test", [["a"], ["b"], ["c"], ["d"]]);

    static readonly Dictionary<string, int> exits = new() { ["a"] = 0b101010, ["b"] = 0b011000, ["c"] = 0b001000, ["d"] = 0b001100 };

    static SpellPattern Pattern(int[]? anchors = null, (int, int)[]? lines = null, int[]? turns = null) =>
        new([0, 2, 5, 8], turns ?? [0, 0, 0, 0], lines ?? [(0, 5), (0, 2), (2, 8), (0, 8)], anchors ?? [0, 1]);

    [Fact]
    public void AHardPatternWithOneAnswerHolds() => Assert.Null(Pattern().Check(spell, exits));

    [Fact]
    public void TurnsAreAppliedToTheRunes()
    {
        var turnedBack = new Dictionary<string, int>(exits) { ["b"] = 0b001100 };
        Assert.Null(Pattern(turns: [0, 1, 0, 0]).Check(spell, turnedBack));
        Assert.Equal(PatternFault.Broken, Pattern().Check(spell, turnedBack));
    }

    [Fact]
    public void AnOpenMarkIsBroken() => Assert.Equal(PatternFault.Broken, Pattern(lines: [(0, 5), (0, 2), (2, 8)]).Check(spell, exits));

    [Fact]
    public void GivingEveryRuneAwayIsTooEasy() => Assert.Equal(PatternFault.TooEasy, Pattern(anchors: [0, 1, 2, 3]).Check(spell, exits));

    [Fact]
    public void ChoicesMustShareTheirMarks()
    {
        var choice = new Spell("test", [["a"], ["b"], ["c", "e"], ["d"]]);
        Assert.Equal(PatternFault.Shape, Pattern().Check(choice, new Dictionary<string, int>(exits) { ["e"] = 0b000001 }));
        Assert.Null(Pattern().Check(choice, new Dictionary<string, int>(exits) { ["e"] = 0b001000 }));
    }

    [Fact]
    public void APatternMustFitItsSpell()
    {
        Assert.Equal(PatternFault.Shape, new SpellPattern([0, 2, 5], [0, 0, 0], [], [0]).Check(spell, exits));
        Assert.Equal(PatternFault.Shape, Pattern(anchors: [4]).Check(spell, exits));
    }

    [Fact]
    public void AnchorsSayWhereAndHowTheirRuneSits() =>
        Assert.Equal([new Anchor(0, 0, 0), new Anchor(2, 1, 1)], new SpellPattern([0, 2, 5, 8], [0, 1, 0, 0], [], [0, 1]).Given());

    [Fact]
    public void AChoiceIsNeverGiven()
    {
        var choice = new Spell("test", [["a"], ["b", "e"], ["c"], ["d"]]);
        Assert.Equal(PatternFault.Shape, Pattern().Check(choice, new Dictionary<string, int>(exits) { ["e"] = 0b011000 }));
    }
}
