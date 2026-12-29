namespace Sylvaren.Core.Trees;

public readonly record struct Supply(double Left, double Day, double PerDay, double Most)
{
    public Supply On(double today) => this with { Left = Math.Clamp(Left + Math.Max(0, today - Day) * PerDay, 0, Most), Day = today };

    public Supply? Without(double magic) => Left >= magic ? this with { Left = Left - magic } : null;
}
