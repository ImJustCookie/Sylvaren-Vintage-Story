using System;
using System.Collections.Generic;

namespace Sylvaren.Core.Chalk;

public static class Pixels
{
    public static IEnumerable<(int X, int Y)> Line(int x, int y, int toX, int toY)
    {
        int dx = Math.Abs(toX - x), dy = -Math.Abs(toY - y);
        int stepX = x < toX ? 1 : -1, stepY = y < toY ? 1 : -1;
        int error = dx + dy;
        while (true)
        {
            yield return (x, y);
            if (x == toX && y == toY) yield break;
            int twice = 2 * error;
            if (twice >= dy) { error += dy; x += stepX; }
            if (twice <= dx) { error += dx; y += stepY; }
        }
    }
}
