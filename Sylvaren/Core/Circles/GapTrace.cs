namespace Sylvaren.Core.Circles;

// the closing stroke: starts at one end of the gap and runs to the other without leaving the border
public sealed class GapTrace(int side)
{
    public const double Slack = 8;
    const double Ends = 0.15, Jump = 0.3;

    double? last;

    public double From { get; private set; } = 1;
    public double To { get; private set; }
    public bool Broken { get; private set; }

    public bool Closed => !Broken && From <= Ends && To >= 1 - Ends;

    public static bool StartsAt(int side, double x, double z) => Gap.Along(side, x, z, Slack) is double at && (at <= Ends || at >= 1 - Ends);

    public void Add(double x, double z)
    {
        if (Broken) return;
        if (Gap.Along(side, x, z, Slack) is not double at || (last is null && !StartsAt(side, x, z)) || (last is double was && System.Math.Abs(at - was) > Jump))
        {
            Broken = true;
            return;
        }
        last = at;
        if (at < From) From = at;
        if (at > To) To = at;
    }
}
