namespace Sylvaren.Core.Chalk;

public static class ChalkGlow
{
    public const int MarksPerLevel = 16, MaxLevel = 4, LevelOfCircle = 5;

    public static (ChalkInk Ink, int Level)? Of(IEnumerable<ChalkInk> marks)
    {
        var magic = marks.Where(m => m.Magic).ToList();
        int level = Math.Min(MaxLevel, magic.Count / MarksPerLevel);
        return level == 0 ? null : (ChalkInk.MostUsedOr(magic, magic[0]), level);
    }
}
