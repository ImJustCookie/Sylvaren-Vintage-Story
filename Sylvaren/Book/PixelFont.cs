using System;
using System.Collections.Generic;
using System.Text.Json;
using Cairo;

namespace Sylvaren.Book;

// a font baked into an atlas, one font pixel per atlas pixel, drawn as a mask of the current source, never smoothed
public sealed class PixelFont : IDisposable
{
    sealed record Metrics(int[] Cell, int[] Origin, int Line, double Unit, int Columns, string Chars, int[] Advances);

    static readonly JsonSerializerOptions json = new() { PropertyNameCaseInsensitive = true };

    readonly ImageSurface atlas;
    readonly Metrics metrics;
    readonly Dictionary<char, int> indexOf = [];

    public double Unit => metrics.Unit;

    public PixelFont(ImageSurface atlas, string metricsJson)
    {
        this.atlas = atlas;
        metrics = JsonSerializer.Deserialize<Metrics>(metricsJson, json)!;
        for (int i = 0; i < metrics.Chars.Length; i++) indexOf[metrics.Chars[i]] = i;
    }

    int Index(char c) => indexOf.TryGetValue(c, out int i) ? i : indexOf.GetValueOrDefault('?');

    // in book pixels
    public double Width(string text, double scale = 1)
    {
        int width = 0;
        foreach (char c in text) width += metrics.Advances[Index(c)];
        return width * Unit * scale;
    }

    // the line's top at y
    public void Draw(Context ctx, string text, double x, double y, double scale = 1)
    {
        double unit = Unit * scale, pen = Math.Round(x);
        int cellW = metrics.Cell[0], cellH = metrics.Cell[1], originX = metrics.Origin[0];
        y = Math.Round(y);
        foreach (char c in text)
        {
            int i = Index(c);
            ctx.Save();
            ctx.Rectangle(pen - originX * unit, y, cellW * unit, cellH * unit);
            ctx.Clip();
            ctx.Translate(pen - (i % metrics.Columns * cellW + originX) * unit, y - i / metrics.Columns * cellH * unit);
            ctx.Scale(unit, unit);
            using (var pattern = new SurfacePattern(atlas) { Filter = Filter.Nearest }) ctx.Mask(pattern);
            ctx.Restore();
            pen += metrics.Advances[i] * unit;
        }
    }

    public void Dispose() => atlas.Dispose();
}
