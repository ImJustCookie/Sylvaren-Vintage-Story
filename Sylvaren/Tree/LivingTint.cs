using System;
using SkiaSharp;
using Sylvaren.Core.Trees;

namespace Sylvaren.Tree;

// a drawn tint goes from tired to bright; this one holds two beats, so that it can slide, for each strength of frost
static class LivingTint
{
    public const int Frosts = 8;

    const int Turn = 48;
    const float Whitest = 0.2f;

    static readonly SKColor frost = new(222, 230, 238);

    public static SKBitmap Make(SKBitmap tint)
    {
        var made = new SKBitmap(2 * Turn * Frosts, tint.Height);
        for (int x = 0; x < made.Width; x++)
        {
            int from = (int)MathF.Round(Beat.At(-x / (float)Turn) * (tint.Width - 1));
            float white = Whitest * (x / (2 * Turn)) / (Frosts - 1);
            for (int y = 0; y < made.Height; y++) made.SetPixel(x, y, Mix(tint.GetPixel(from, y), white));
        }
        return made;
    }

    static SKColor Mix(SKColor color, float white)
    {
        return new(To(color.Red, frost.Red), To(color.Green, frost.Green), To(color.Blue, frost.Blue));

        byte To(byte a, byte b) => (byte)MathF.Round(a + (b - a) * white);
    }
}
