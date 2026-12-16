using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class CircleTests
{
    static Circle Written()
    {
        var circle = new Circle();
        circle.SetFigure(Layout.Heart, default(Figure).With(0, 1).WithMark(2, Mark.Ring));
        circle.SetFigure(3, default(Figure).With(4, Figure.Middle));
        circle.AddLine(3, Layout.Heart);
        return circle;
    }

    [Fact]
    public void ANewCircleIsBlank() => Assert.True(new Circle().IsBlank);

    [Fact]
    public void ALineJoinsTwoPlacesOnce()
    {
        var circle = new Circle();
        Assert.True(circle.AddLine(2, 5));
        Assert.False(circle.AddLine(5, 2));
        Assert.True(circle.HasLine(5, 2));
        Assert.Single(circle.Lines);
    }

    [Theory]
    [InlineData(4, 4)]
    [InlineData(-1, 2)]
    [InlineData(2, Layout.Places)]
    public void ALineNeedsTwoRealPlaces(int a, int b) => Assert.False(new Circle().AddLine(a, b));

    [Fact]
    public void LinesComeOff()
    {
        var circle = Written();
        Assert.True(circle.RemoveLine(Layout.Heart, 3));
        Assert.Empty(circle.Lines);
    }

    [Fact]
    public void ACircleSurvivesBeingSaved()
    {
        var circle = Written();
        var loaded = Circle.FromBytes(circle.ToBytes());
        for (int place = 0; place < Layout.Places; place++) Assert.Equal(circle.FigureAt(place), loaded.FigureAt(place));
        Assert.Equal(circle.Lines, loaded.Lines);
    }

    [Fact]
    public void BrokenBytesGiveABlankCircle()
    {
        var bytes = Written().ToBytes();
        Assert.True(Circle.FromBytes(bytes[..10]).IsBlank);
        Assert.True(Circle.FromBytes([]).IsBlank);

        bytes[^5] = 200; // last line's second place
        Assert.True(Circle.FromBytes(bytes).IsBlank);
    }

    [Fact]
    public void ARuneStartsAtSizeOne() => Assert.Equal(1, new Circle().SizeAt(4));

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void SizesGoFromOneToThree(int size, bool changed) => Assert.Equal(changed, new Circle().SetSize(2, size));

    [Fact]
    public void TheTriggerGoesRoundBothWays()
    {
        var circle = new Circle();
        Assert.Equal(Trigger.Now, circle.Trigger);
        circle.CycleTrigger(backwards: true);
        Assert.Equal(Trigger.Step, circle.Trigger);
        circle.CycleTrigger(backwards: false);
        Assert.Equal(Trigger.Now, circle.Trigger);
    }

    [Fact]
    public void SizesAndTriggerSurviveBeingSaved()
    {
        var circle = Written();
        circle.SetSize(3, 3);
        circle.Trigger = Trigger.Approach;
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(3, loaded.SizeAt(3));
        Assert.Equal(1, loaded.SizeAt(Layout.Heart));
        Assert.Equal(Trigger.Approach, loaded.Trigger);
    }

    [Fact]
    public void AnUnknownTriggerGivesABlankCircle()
    {
        var bytes = Written().ToBytes();
        bytes[0] = 9;
        Assert.True(Circle.FromBytes(bytes).IsBlank);
    }

    [Fact]
    public void AChosenSpellSurvivesBeingSaved()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [new Anchor(Layout.Heart, 0, 2), new Anchor(5, 3, 0)]);
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal("kindledspirit", loaded.Spell);
        Assert.Equal(circle.Anchors, loaded.Anchors);
        Assert.Equal(circle.Lines, loaded.Lines);
    }

    [Fact]
    public void CirclesSavedBeforeSpellsStillLoad()
    {
        var circle = Written();
        var older = circle.ToBytes()[..^15];
        var loaded = Circle.FromBytes(older);
        Assert.Null(loaded.Spell);
        Assert.Equal(circle.Lines, loaded.Lines);
        Assert.Equal(circle.FigureAt(Layout.Heart), loaded.FigureAt(Layout.Heart));
    }

    [Fact]
    public void ClearingTheSpellDropsItsAnchors()
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", [new Anchor(1, 0, 0)]);
        circle.Choose(null, [new Anchor(1, 0, 0)]);
        Assert.Null(circle.Spell);
        Assert.Empty(circle.Anchors);
    }

    [Fact]
    public void ABrokenAnchorGivesABlankCircle()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [new Anchor(1, 0, 9)]);
        Assert.Null(Circle.FromBytes(circle.ToBytes()).Spell);
    }

    [Fact]
    public void AFreshCircleHoldsOnlyWhatTheSpellGave()
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", [new Anchor(3, 0, 1)]);
        circle.SetFigure(3, default(Figure).With(0, 1));
        Assert.True(circle.IsFresh);
        Assert.True(circle.IsAnchored(3));
        circle.SetFigure(4, default(Figure).With(0, 1));
        Assert.False(circle.IsFresh);
    }

    [Fact]
    public void CastsAndArmingSurviveBeingSaved()
    {
        var circle = Written();
        circle.Choose("kindledspirit", []);
        circle.Spend();
        circle.Arm();
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(1, loaded.Casts);
        Assert.True(loaded.Armed);
    }

    [Fact]
    public void TheGapAndTheAuthorSurviveBeingSaved()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [], 5, "witch");
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(5, loaded.Gap);
        Assert.Equal("witch", loaded.Author);
    }

    [Fact]
    public void CirclesSavedBeforeGapsStillLoad()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [], 5, "witch");
        var loaded = Circle.FromBytes(circle.ToBytes()[..^7]);
        Assert.Equal("kindledspirit", loaded.Spell);
        Assert.Equal(0, loaded.Gap);
        Assert.Equal("", loaded.Author);
    }

    [Fact]
    public void ACircleWithoutASpellHasNoAuthor()
    {
        var circle = new Circle();
        circle.Choose(null, [], 3, "witch");
        Assert.Equal("", circle.Author);
    }

    [Fact]
    public void ARuneIsWrittenUprightAndLaidTurned()
    {
        var written = default(Figure).With(0, 1).WithMark(2, Mark.Ring);
        var circle = new Circle();
        circle.SetFigure(3, written.Turned(2), 2);
        Assert.Equal(written.Turned(2), circle.FigureAt(3));
        Assert.Equal(written, circle.WrittenAt(3));
    }

    [Fact]
    public void TurnsSurviveBeingSaved()
    {
        var written = default(Figure).With(0, 1);
        var circle = new Circle();
        circle.SetFigure(3, written.Turned(-1), -1);
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(5, loaded.TurnAt(3));
        Assert.Equal(written, loaded.WrittenAt(3));
    }

    [Fact]
    public void CirclesSavedBeforeTurnsStillLoad()
    {
        var circle = Written();
        circle.Spend();
        var loaded = Circle.FromBytes(circle.ToBytes()[..^11]);
        Assert.Equal(1, loaded.Casts);
        Assert.Equal(circle.FigureAt(3), loaded.WrittenAt(3));
    }

    [Fact]
    public void ABrokenTurnGivesABlankCircle()
    {
        var bytes = Written().ToBytes();
        bytes[^1] = Figure.RingDots;
        Assert.True(Circle.FromBytes(bytes).IsBlank);
    }

    [Fact]
    public void CirclesSavedBeforeCastsStillLoad()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [new Anchor(3, 0, 1)]);
        var loaded = Circle.FromBytes(circle.ToBytes()[..^11]);
        Assert.Equal("kindledspirit", loaded.Spell);
        Assert.Equal(0, loaded.Casts);
        Assert.False(loaded.Armed);
    }

    [Fact]
    public void SpendingDisarmsAndChoosingStartsOver()
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", []);
        circle.Arm();
        circle.Spend();
        Assert.False(circle.Armed);
        Assert.Equal(1, circle.Casts);
        circle.Choose("kindledspirit", []);
        Assert.Equal(0, circle.Casts);
    }
}
