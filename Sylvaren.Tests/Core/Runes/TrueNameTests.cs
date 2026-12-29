using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Runes;

public class TrueNameTests
{
    static readonly WorldScript script = new(5);

    static List<Figure> Names(int count)
    {
        var names = new List<Figure>();
        for (int i = 0; i < count; i++) names.Add(TrueName.Draw(5, "player" + i, script, names));
        return names;
    }

    [Fact]
    public void APlayerAlwaysHasTheSameName() => Assert.Equal(TrueName.Draw(5, "bob", script, []), TrueName.Draw(5, "bob", script, []));

    [Fact]
    public void ANameChangesWithTheWorld() => Assert.NotEqual(TrueName.Draw(5, "bob", script, []), TrueName.Draw(6, "bob", new WorldScript(6), []));

    [Fact]
    public void ANameIsNoRuneAndNoOtherName()
    {
        var names = Names(300);
        Assert.All(names, name => Assert.True(name.IsValid));
        Assert.All(names, name => Assert.Null(script.Read(name)));
        Assert.Equal(300, names.SelectMany(name => Enumerable.Range(0, Figure.RingDots).Select(turn => (name, turned: name.Turned(turn)))).DistinctBy(t => t.turned).Select(t => t.name).Distinct().Count());
    }

    [Fact]
    public void ANewRuneLeavesTheNamesAlone()
    {
        // what this rune would look like without the name
        var figure = script.FigureOf("thal");
        var kept = Rune.All.Where(rune => rune.Code != "thal").ToDictionary(rune => rune.Code, rune => script.FigureOf(rune.Code));
        var around = new WorldScript(5, new Dictionary<string, int>(), kept, [figure.Turned(2)]);
        Assert.Null(around.Read(figure));
    }

    [Fact]
    public void ANameIsWrittenInOneGo()
    {
        for (int player = 0; player < 200; player++)
        {
            var name = TrueName.Draw(5, "player" + player, script, []);
            var written = TrueName.StrokesInWritingOrder(name);
            var again = written.Aggregate(default(Figure), (figure, stroke) => figure.With(stroke.From, stroke.To));
            Assert.Equal(name.Strokes, again.Strokes);
            for (int n = 1; n < written.Count; n++)
                Assert.Contains(written.Take(n), before => before.From == written[n].From || before.To == written[n].From);
        }
    }

    [Fact]
    public void ANameOnOneSideIsCentred()
    {
        var (x, y) = TrueName.CentreOfWhatIsDrawn(default(Figure).With(0, Figure.Middle).With(1, Figure.Middle).WithMark(0, Mark.Dot));
        Assert.Equal(Math.Sin(Math.PI / 3) / 2 - 0.05, x, 3);
        Assert.Equal(0.55, y, 3);
        Assert.Equal((0, 0), TrueName.CentreOfWhatIsDrawn(default));
    }
}
