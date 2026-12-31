namespace Sylvaren.Core.Meditation;

public static class Gaze
{
    const double Reach = 0.45, Cone = 0.966;

    // the same ray as the game's own block selection: along the head's pitch and yaw
    public static (double X, double Y, double Z) Direction(double pitch, double yaw) =>
        (-Math.Cos(pitch) * Math.Sin(yaw), Math.Sin(pitch), -Math.Cos(pitch) * Math.Cos(yaw));

    // 1 for a point right in the middle, 0 for one that is not looked at
    public static double On((double X, double Y, double Z) point, (double X, double Y, double Z) eyes, (double X, double Y, double Z) direction)
    {
        double x = point.X - eyes.X, y = point.Y - eyes.Y, z = point.Z - eyes.Z;
        double square = x * x + y * y + z * z, along = x * direction.X + y * direction.Y + z * direction.Z;
        if (along <= 0 || square - along * along > Reach * Reach) return 0;
        double straight = along / Math.Sqrt(square);
        return straight > Cone ? straight : 0;
    }
}
