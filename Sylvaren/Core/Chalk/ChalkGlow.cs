using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Chalk;

// the light temporal chalk gives off: a little per handful of marks, never much
public static class ChalkGlow
{
    public const int MarksPerLevel = 16, MaxLevel = 4, Circle = 5;

    public static (ChalkInk Ink, int Level)? Of(IEnumerable<ChalkInk> marks)
    {
        var magic = marks.Where(m => m.Magic).ToList();
        int level = Math.Min(MaxLevel, magic.Count / MarksPerLevel);
        return level == 0 ? null : (ChalkInk.MostUsed(magic, magic[0]), level);
    }
}
