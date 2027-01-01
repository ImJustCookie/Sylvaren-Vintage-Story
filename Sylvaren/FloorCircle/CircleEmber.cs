using System.Runtime.InteropServices;
using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;

namespace Sylvaren.FloorCircle;

public sealed class CircleEmber
{
    const double Ragged = 0.012, Halo = 0.4;
    const int Tries = 120;

    readonly int size;
    readonly float[] tint;
    readonly bool dies;
    readonly int[] chalk, left, shown, burning;
    readonly double[] reachedAt;
    readonly int[] lights;

    public CircleEmber(int size, Circle circle, CircleView view, float[] tint, bool dies)
    {
        (this.size, this.tint, this.dies) = (size, tint, dies);
        chalk = Pixels(circle, view);
        var burnt = Circle.FromBytes(circle.ToBytes());
        burnt.Spend();
        left = dies ? Pixels(circle, view with { IsKindling = false }) : Pixels(burnt, view);
        (shown, burning) = (new int[chalk.Length], new int[chalk.Length]);
        var rng = new Random(circle.Gap);
        reachedAt = [.. Enumerable.Range(0, chalk.Length).Select(i =>
            Ember.ReachedAt(VoxelAt(i % size), VoxelAt(i / size), circle.Gap) + Hand.Jitter(rng, Ragged))];
        lights = [.. Enumerable.Range(0, chalk.Length).Select(i => chalk[i] != 0 ? i : ChalkBeside(i))];
    }

    // what is hot goes apart, as the night must not dim it
    public void Paint(ImageSurface ground, ImageSurface fire, double done)
    {
        for (int i = 0; i < chalk.Length; i++) (shown[i], burning[i]) = PixelAt(i, done);
        Fill(ground, shown);
        Fill(fire, burning);
    }

    static void Fill(ImageSurface surface, int[] pixels)
    {
        surface.Flush();
        Marshal.Copy(pixels, 0, surface.DataPtr, pixels.Length);
        surface.MarkDirty();
    }

    public double LightAt(double done) => Ember.LightAt(done, dies);

    public (double Share, double Width) CloudAt(double done) => dies ? default : Ember.CloudAt(done);

    // in blocks from the middle, a place the ember reached that long ago
    public (double X, double Z)? Somewhere(Random rng, double done, double youngest, double oldest)
    {
        for (int tries = 0; tries < Tries; tries++)
        {
            int i = rng.Next(chalk.Length);
            if (chalk[i] != 0 && Ember.AgeAt(reachedAt[i], done, dies) is { } age && age >= youngest && age < oldest)
                return ((VoxelAt(i % size) - Layout.Centre) / Layout.VoxelsPerBlock, (VoxelAt(i / size) - Layout.Centre) / Layout.VoxelsPerBlock);
        }
        return null;
    }

    double VoxelAt(int pixel) => (pixel + 0.5) * Layout.Size / size;

    (int Ground, int Fire) PixelAt(int i, double done)
    {
        if (lights[i] < 0 || Ember.AgeAt(reachedAt[lights[i]], done, dies) is not { } age) return (chalk[i], 0);
        bool isChalk = lights[i] == i, burnsAway = isChalk && !(dies && left[i] != 0);
        if (age < (burnsAway ? Ember.Cold : Ember.Hot)) return (0, Argb(Ember.Colour(tint, age), isChalk ? 1 : Halo));
        return (burnsAway && age < 1 ? Argb(Ember.Ash, 1) : left[i], 0);
    }

    int ChalkBeside(int i)
    {
        foreach (int by in (int[])[1, -1, size, -size])
            if (i + by >= 0 && i + by < chalk.Length && chalk[i + by] != 0) return i + by;
        return -1;
    }

    int[] Pixels(Circle circle, CircleView view)
    {
        using var surface = new ImageSurface(Format.Argb32, size, size);
        using (var ctx = new Context(surface)) CirclePainter.Draw(ctx, size, circle, view);
        surface.Flush();
        var pixels = new int[size * size];
        Marshal.Copy(surface.DataPtr, pixels, 0, pixels.Length);
        return pixels;
    }

    static int Argb((double R, double G, double B) colour, double alpha)
    {
        int Byte(double part) => (int)(part * alpha * 255);
        return Byte(1) << 24 | Byte(colour.R) << 16 | Byte(colour.G) << 8 | Byte(colour.B);
    }
}
