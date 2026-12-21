namespace Sylvaren.Core.Meditation;

public static class Sky
{
    public const double Cloudy = 0.3;

    public static bool MoonVisible(double sunHeight, double moonHeight, bool open, double precipitation, double clouds) =>
        sunHeight < 0 && moonHeight > 0 && open && precipitation <= 0 && clouds < Cloudy;
}
