using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Runes;

public class WorldScriptTests
{
    public static TheoryData<long> Seeds => [0L, 42L, -987654321L];

    [Fact]
    public void TheSameSeedAlwaysGivesTheSameScript()
    {
        var a = new WorldScript(12345);
        var b = new WorldScript(12345);
        Assert.All(Rune.All, r => Assert.Equal(a.FigureOf(r.Code), b.FigureOf(r.Code)));
    }

    [Theory]
    [InlineData(1, "eli", 2792, 1146883u)]
    [InlineData(1, "lumin", 1860, 32963u)]
    [InlineData(1, "fael", 716, 8195u)]
    [InlineData(1, "luna", 713, 536579u)]
    [InlineData(1, "niraen", 3184, 532496u)]
    [InlineData(1, "vasha", 2946, 139264u)]
    [InlineData(-987654321, "eli", 1265, 73728u)]
    [InlineData(-987654321, "lumin", 1310, 65664u)]
    [InlineData(-987654321, "fael", 2145, 77824u)]
    [InlineData(-987654321, "luna", 3312, 66049u)]
    [InlineData(-987654321, "niraen", 2595, 528384u)]
    [InlineData(-987654321, "vasha", 1804, 790528u)]
    public void ExistingWorldsKeepTheirRunes(long seed, string code, int strokes, uint marks) =>
        Assert.Equal(new Figure((ushort)strokes, marks), new WorldScript(seed).FigureOf(code));

    [Fact]
    public void AnotherSeedGivesAnotherScript()
    {
        var a = new WorldScript(1);
        var b = new WorldScript(2);
        Assert.Contains(Rune.All, r => a.FigureOf(r.Code) != b.FigureOf(r.Code));
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void EveryRuneIsReadBackFromItsFigure(long seed)
    {
        var script = new WorldScript(seed);
        Assert.All(Rune.All, r => Assert.Same(r, script.Read(script.FigureOf(r.Code))));
        Assert.Equal(Rune.All.Count, Rune.All.Select(r => script.FigureOf(r.Code)).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void FiguresKeepToTheirBounds(long seed)
    {
        var script = new WorldScript(seed);
        foreach (var rune in Rune.All)
        {
            var figure = script.FigureOf(rune.Code);
            var strokes = figure.StrokePairs().ToList();
            Assert.True(figure.IsValid);
            Assert.InRange(strokes.Count, 4, 6);
            Assert.True(Connected(strokes));
            Assert.InRange(Enumerable.Range(0, Figure.Dots).Count(d => figure.MarkAt(d) != Mark.None), 2, 3);
        }
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void RunesOfAKindShareTheirFamilyMark(long seed)
    {
        var script = new WorldScript(seed);
        Assert.NotEqual(script.FamilyMarkOf(RuneKind.Thing), script.FamilyMarkOf(RuneKind.Deed));
        foreach (var rune in Rune.All)
        {
            var (dot, mark) = script.FamilyMarkOf(rune.Kind);
            Assert.Equal(mark, script.FigureOf(rune.Code).MarkAt(dot));
        }
    }

    [Fact]
    public void AScribbleIsNotARune()
    {
        var everything = default(Figure);
        for (int i = 0; i < Figure.StrokeCount; i++)
        {
            var (a, b) = Figure.StrokeEnds(i);
            everything = everything.With(a, b);
        }
        Assert.Null(new WorldScript(7).Read(everything));
    }

    static bool Connected(List<(int A, int B)> strokes)
    {
        var reached = new HashSet<int> { strokes[0].A };
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (var (a, b) in strokes)
            {
                if (reached.Contains(a) && reached.Add(b)) grew = true;
                if (reached.Contains(b) && reached.Add(a)) grew = true;
            }
        }
        return strokes.All(s => reached.Contains(s.A));
    }
}
