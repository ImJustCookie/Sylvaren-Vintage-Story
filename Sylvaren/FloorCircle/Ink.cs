using System;
using System.Runtime.InteropServices;
using Cairo;
using Sylvaren.Core.Chalk;

namespace Sylvaren.FloorCircle;

public static class Ink
{
    public readonly record struct Colour(double R, double G, double B);

    public static readonly Colour Chalk = new(0.95, 0.95, 0.95);
    public static readonly Colour Highlight = new(0.95, 0.72, 0.25);
    public static readonly Colour Erase = new(0.7, 0.2, 0.15);
    public const double Variation = 0.03, Roughness = 0.5, Noise = 0.10, Weight = 1.2;
    public const double CanvasGrain = 1, PanelGrain = 3;
    public const double Guide = 0.6;

    public static void Use(Context ctx, Colour c, double alpha) => ctx.SetSourceRGBA(c.R, c.G, c.B, alpha);

    public static Colour Stroke(int seed)
    {
        var rng = new Random(seed);
        double shade = 1 + Hand.Jitter(rng, Variation);
        double C(double v) => Math.Clamp(v * shade + Hand.Jitter(rng, Variation * 0.3), 0, 1);
        return new(C(Chalk.R), C(Chalk.G), C(Chalk.B));
    }

    public static double PixelSize(double unit, double grain) => Math.Max(1, Math.Round(grain * unit));

    // wearAt: 0 to 1 at a point, (0,0) is top left
    public static void Pixelated(Context target, double size, double pixel, Action<Context> draw, Func<double, double, double>? wearAt = null)
    {
        int n = (int)Math.Ceiling(size / pixel);
        using var low = new ImageSurface(Format.Argb32, n, n);
        using (var ctx = new Context(low))
        {
            ctx.Antialias = Antialias.None;
            ctx.Scale(1 / pixel, 1 / pixel);
            draw(ctx);
        }
        low.Flush();
        DryBrush(low, wearAt);
        target.Save();
        target.Scale(pixel, pixel);
        target.SetSourceSurface(low, 0, 0);
        using (var pattern = (SurfacePattern)target.GetSource()) pattern.Filter = Filter.Nearest;
        target.Paint();
        target.Restore();
    }

    public static void FillCircle(Context ctx, double x, double y, double radius)
    {
        ctx.NewPath();
        ctx.Arc(x, y, radius, 0, 2 * Math.PI);
        ctx.Fill();
    }

    public static void StrokeCircle(Context ctx, double x, double y, double radius, double width, int? seed = null, bool centred = false)
    {
        if (seed is not int s)
        {
            ctx.LineWidth = width;
            ctx.NewPath();
            ctx.Arc(x, y, radius, 0, 2 * Math.PI);
            ctx.Stroke();
            return;
        }
        var rng = new Random(Hand.Seed(s, 7));
        double start = rng.NextDouble() * 2 * Math.PI, sweep = 2 * Math.PI + (-0.10 + rng.NextDouble() * 0.30) * Roughness;
        ctx.LineWidth = width;
        ctx.NewPath();
        TraceWobblyArc(ctx, x, y, radius, start, sweep, s, centred);
        ctx.Stroke();
    }

    // the wobble follows the angle, so arcs with one seed all lie on the same imperfect circle
    public static void TraceWobblyArc(Context ctx, double cx, double cy, double radius, double start, double sweep, int seed, bool centred = false)
    {
        var rng = new Random(seed);
        double minWobble = Math.Min(0.06, 1.2 / Math.Max(radius, 1));
        double a1 = Math.Max(0.015 + rng.NextDouble() * 0.015, minWobble) * Roughness, p1 = rng.NextDouble() * 2 * Math.PI;
        double a2 = rng.NextDouble() * 0.012 * Roughness, p2 = rng.NextDouble() * 2 * Math.PI;
        int n = Math.Max(8, (int)(radius * Math.Abs(sweep) / 2));
        for (int i = 0; i <= n; i++)
        {
            double t = start + sweep * i / n;
            double r = centred
                ? radius * (1 + 0.004 * Roughness * Math.Sin(2 * t + p1) + a2 * 0.5 * Math.Sin(3 * t + p2))
                : radius * (1 + a1 * Math.Sin(t + p1) + a2 * Math.Sin(2 * t + p2));
            double px = cx + Math.Cos(t) * r, py = cy + Math.Sin(t) * r;
            if (i == 0) ctx.MoveTo(px, py);
            else ctx.LineTo(px, py);
        }
    }

    public static void TraceHandLine(Context ctx, double ax, double ay, double bx, double by, Random rng)
    {
        double dx = bx - ax, dy = by - ay;
        double bow = Hand.Jitter(rng, 0.06 * Roughness), over = Hand.Jitter(rng, 0.05 * Roughness);
        ctx.MoveTo(ax, ay);
        QuadraticTo(ctx, (ax, ay), ((ax + bx) / 2 - dy * bow, (ay + by) / 2 + dx * bow), (bx + dx * over, by + dy * over));
    }

    public static void QuadraticTo(Context ctx, (double X, double Y) from, (double X, double Y) control, (double X, double Y) to) =>
        ctx.CurveTo(from.X + (control.X - from.X) * 2 / 3, from.Y + (control.Y - from.Y) * 2 / 3,
            to.X + (control.X - to.X) * 2 / 3, to.Y + (control.Y - to.Y) * 2 / 3, to.X, to.Y);


    static readonly (int X, int Y)[] rubs = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)];

    // rubbed chalk: loose grains dragged off the strokes, a different way in each patch of the circle
    public static int Style;

    static void Smudge(byte[] data, int stride, int width, int height, double wear)
    {
        if (wear <= 0 || Style == 3) return;
        var left = (byte[])data.Clone();
        if (Style == 1)
        {
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int j = y * stride + x * 4;
                    if (left[j + 3] == 0 || PixelHash(x + 313, y + 717) >= wear * 0.18) continue;
                    var (rx, ry) = rubs[(int)(PixelHash(x / 8 + 401, y / 8 + 809) * rubs.Length) % rubs.Length];
                    int length = 2 + (int)(PixelHash(x + 5, y + 9) * Math.Ceiling(wear * 3));
                    for (int t = 1; t <= length; t++)
                    {
                        int tx = x + rx * t, ty = y + ry * t;
                        if (tx < 0 || ty < 0 || tx >= width || ty >= height) break;
                        int i = ty * stride + tx * 4;
                        if (left[i + 3] != 0) continue;
                        double strength = 0.45 * (1 - (double)t / (length + 1)) * (1 - wear * 0.3);
                        for (int c = 0; c < 4; c++) data[i + c] = (byte)Math.Max(data[i + c], left[j + c] * strength);
                    }
                }
            return;
        }
        if (Style == 2)
        {
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int i = y * stride + x * 4;
                    if (left[i + 3] != 0 || PixelHash(x + 77, y + 199) >= 0.7) continue;
                    foreach (var (dx, dy) in rubs)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                        int j = ny * stride + nx * 4;
                        if (left[j + 3] == 0) continue;
                        for (int c = 0; c < 4; c++) data[i + c] = (byte)(left[j + c] * 0.3 * wear);
                        break;
                    }
                }
            return;
        }
        int reach = (int)Math.Ceiling(wear * 4);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * stride + x * 4;
                if (left[i + 3] != 0) continue;
                var (rx, ry) = rubs[(int)(PixelHash(x / 8 + 401, y / 8 + 809) * rubs.Length) % rubs.Length];
                for (int step = 1; step <= reach; step++)
                {
                    int sx = x - rx * step, sy = y - ry * step;
                    if (sx < 0 || sy < 0 || sx >= width || sy >= height) break;
                    int j = sy * stride + sx * 4;
                    if (left[j + 3] == 0) continue;
                    if (PixelHash(x * 31 + step * 7, y * 17 + step * 13) >= 0.6 - step * 0.12) break;
                    double strength = (0.2 + 0.3 * PixelHash(x + step * 101, y + 57)) * (1 - wear * 0.3);
                    for (int c = 0; c < 4; c++) data[i + c] = (byte)(left[j + c] * strength);
                    break;
                }
            }
    }

    // worn chalk is wiped clean in patches, the same patches growing first, and the rest thins a little
    static void DryBrush(ImageSurface surface, Func<double, double, double>? wearAt)
    {
        int stride = surface.Stride;
        var data = new byte[stride * surface.Height];
        Marshal.Copy(surface.DataPtr, data, 0, data.Length);
        for (int y = 0; y < surface.Height; y++)
            for (int x = 0; x < surface.Width; x++)
            {
                int i = y * stride + x * 4;
                double roll = PixelHash(x, y);
                double wear = wearAt?.Invoke((x + 0.5) / surface.Width, (y + 0.5) / surface.Height) ?? 0;
                if (data[i + 3] == 0) continue;
                bool dead = wear > 0 && Patch(x, y) < wear * 0.35;
                double noise = Noise + wear * 0.3, fade = 1 - wear * 0.4;
                double keep = dead ? (Style == 3 && roll < 0.6 ? 0.14 : 0) : (roll >= noise ? 1 : roll < noise * 0.5 ? 0 : 0.55) * fade;
                for (int c = 0; c < 4; c++) data[i + c] = (byte)(data[i + c] * keep);
            }
        Smudge(data, stride, surface.Width, surface.Height, wearAt?.Invoke(0.5, 0.5) ?? 0);
        Marshal.Copy(data, 0, surface.DataPtr, data.Length);
        surface.MarkDirty();
    }

    // smooth noise in blobs a few pixels wide
    static double Patch(int x, int y)
    {
        const double Cell = 6;
        double fx = x / Cell, fy = y / Cell;
        int cx = (int)fx, cy = (int)fy;
        double tx = Smooth(fx - cx), ty = Smooth(fy - cy);
        double Corner(int ox, int oy) => PixelHash((cx + ox) * 7 + 1013, (cy + oy) * 13 + 733);
        double top = Corner(0, 0) + (Corner(1, 0) - Corner(0, 0)) * tx, bottom = Corner(0, 1) + (Corner(1, 1) - Corner(0, 1)) * tx;
        return top + (bottom - top) * ty;
    }

    static double Smooth(double t) => t * t * (3 - 2 * t);

    public static double PixelHash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) / (double)uint.MaxValue;
        }
    }
}
