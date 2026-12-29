namespace Sylvaren.Core.Circles;

// the meditation sigil: two squares of one size and centre, one turned 45° on the other
public static class SigilFit
{
    public const double Straightness = 2.5, Unbroken = 0.9, MaxSkew = 8, SameSize = 0.12;
    public const int SideBins = 10;
    const double Step = 0.5, Vote = 2, SmallestInner = 5.5, LargestInner = 31.5;
    const int Search = 16;

    public static (RingVerdict Verdict, int X, int Z, int Tilt) Read(IReadOnlyCollection<(int X, int Z)> marks, IEnumerable<(int X, int Z)>? others = null, int strays = 0)
    {
        (RingVerdict, int, int, int) none = (RingVerdict.NotARing, 0, 0, 0);
        if (marks.Count < 2 * CircleFit.Sectors) return none;
        var points = marks.ToArray();
        double cx = points.Average(m => m.X + 0.5), cz = points.Average(m => m.Z + 0.5);
        var dx = points.Select(m => m.X + 0.5 - cx).ToArray();
        var dz = points.Select(m => m.Z + 0.5 - cz).ToArray();

        if (!IsSpreadLikeOne(dx, dz)) return none;
        // the whole rosette first, then each square again on its own marks to catch a skewed pair
        if (Fit(dx, dz, null, false, 0, 45) is not { } both) return none;
        var onSecond = new bool[dx.Length];
        for (int i = 0; i < dx.Length; i++)
        {
            var (u, v) = Turned(dx[i], dz[i], both.Turn);
            onSecond[i] = Math.Abs((Math.Abs(u) + Math.Abs(v)) / Math.Sqrt(2) - both.Inner) < Math.Abs(Math.Max(Math.Abs(u), Math.Abs(v)) - both.Inner);
        }
        if (Fit(dx, dz, onSecond, false, both.Turn - Search, 2 * Search + 1) is not { } first
            || Fit(dx, dz, onSecond, true, both.Turn + 45 - Search, 2 * Search + 1) is not { } second) return none;
        int skew = ((second.Turn - first.Turn - 45) % 90 + 135) % 90 - 45;
        if (Math.Abs(skew) > MaxSkew || Math.Abs(second.Inner - first.Inner) > SameSize * first.Inner) return none;

        int blockX = (int)Math.Floor(cx / 16), blockZ = (int)Math.Floor(cz / 16);
        var sides = new bool[8 * SideBins];
        int onFigure = 0;
        bool spills = false;
        for (int i = 0; i < dx.Length; i++)
        {
            bool onFirst = Cover(dx[i], dz[i], first, sides, 0), onOther = Cover(dx[i], dz[i], second, sides, 4 * SideBins);
            if (!onFirst && !onOther) continue;
            onFigure++;
            spills |= !CircleFit.InThreeByThree(points[i].X - (blockX - 1) * 16, points[i].Z - (blockZ - 1) * 16);
        }
        double inner = Math.Min(first.Inner, second.Inner);
        int inside = 0;
        foreach (var (x, z) in others ?? [])
        {
            double ox = x + 0.5 - cx, oz = z + 0.5 - cz;
            if (Math.Sqrt(ox * ox + oz * oz) < inner - CircleFit.Tolerance) inside++;
        }
        if (onFigure < CircleFit.OnTheLine * (marks.Count + inside + strays) || sides.Count(s => s) < Unbroken * sides.Length) return none;
        double reach = (first.Inner + second.Inner) / 2 * Math.Sqrt(2);
        if (reach < CircleFit.MinRadius) return (RingVerdict.TooSmall, 0, 0, 0);
        if (reach > CircleFit.MaxRadius) return (RingVerdict.TooBig, 0, 0, 0);
        if (spills) return (RingVerdict.OffTheGrid, 0, 0, 0);
        int tilt = (int)Math.Round(first.Turn + skew / 2.0);
        return (RingVerdict.Fits, blockX, blockZ, (tilt % 45 + 45) % 45);
    }

    static bool IsSpreadLikeOne(double[] dx, double[] dz)
    {
        var distances = dx.Zip(dz, (x, z) => Math.Sqrt(x * x + z * z)).Order().ToArray();
        for (int nearest = 0, count = 0; nearest < distances.Length; nearest++)
        {
            double inner = Math.Min((distances[nearest] + Straightness) / (1 - SameSize), LargestInner), corner = (inner + Straightness) * Math.Sqrt(2);
            while (count < distances.Length && distances[count] <= corner) count++;
            if (count - nearest >= CircleFit.OnTheLine * distances.Length) return true;
        }
        return false;
    }

    // the turn and half-width that best fit the rosette (pick null) or one square (the marks pick says)
    static (int Turn, double Inner)? Fit(double[] dx, double[] dz, bool[]? pick, bool picked, int from, int turns)
    {
        var votes = new double[(int)((LargestInner - SmallestInner) / Step) + 1];
        double best = 0;
        (int, double)? found = null;
        for (int t = from; t < from + turns; t++)
        {
            int turn = (t % 90 + 90) % 90;
            double cos = Math.Cos(turn * Math.PI / 180), sin = Math.Sin(turn * Math.PI / 180);
            Array.Clear(votes);
            for (int i = 0; i < dx.Length; i++)
            {
                if (pick != null && pick[i] != picked) continue;
                double u = dx[i] * cos + dz[i] * sin, v = dz[i] * cos - dx[i] * sin;
                double square = Math.Max(Math.Abs(u), Math.Abs(v)), other = pick == null ? (Math.Abs(u) + Math.Abs(v)) / Math.Sqrt(2) : -LargestInner;
                Add(votes, square, other, true);
                Add(votes, other, square, false);
            }
            for (int b = 0; b < votes.Length; b++)
                if (votes[b] > best) (best, found) = (votes[b], (turn, SmallestInner + b * Step));
        }
        return found;
    }

    // a mark near both squares votes once per half-width, for the nearer one
    static void Add(double[] votes, double side, double other, bool wins)
    {
        int at = (int)Math.Round((side - SmallestInner) / Step), spread = (int)(Vote / Step);
        for (int b = Math.Max(at - spread, 0); b <= Math.Min(at + spread, votes.Length - 1); b++)
        {
            double near = Near(side, b), rival = Near(other, b);
            if (near > rival || (wins && near == rival)) votes[b] += near;
        }
    }

    static double Near(double side, int bin) => 1 - Math.Abs(side - SmallestInner - bin * Step) / (Vote + Step);

    static (double U, double V) Turned(double dx, double dz, double degrees)
    {
        double cos = Math.Cos(degrees * Math.PI / 180), sin = Math.Sin(degrees * Math.PI / 180);
        return (dx * cos + dz * sin, dz * cos - dx * sin);
    }

    // whether the mark lies on the square, ticking the bit of side it falls on
    static bool Cover(double dx, double dz, (int Turn, double Inner) square, bool[] sides, int offset)
    {
        var (u, v) = Turned(dx, dz, square.Turn);
        double a = square.Inner;
        bool across = Math.Abs(u) >= Math.Abs(v);
        if (Math.Abs((across ? Math.Abs(u) : Math.Abs(v)) - a) > Straightness) return false;
        int side = across ? (u >= 0 ? 0 : 2) : (v >= 0 ? 1 : 3);
        double along = ((across ? v : u) + a) / (2 * a);
        sides[offset + side * SideBins + Math.Clamp((int)(along * SideBins), 0, SideBins - 1)] = true;
        return true;
    }
}
