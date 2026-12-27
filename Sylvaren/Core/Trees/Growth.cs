using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// each size asks for an age, in months of a fine garden, and for a richer garden than the last
public static class Growth
{
    static readonly (int Height, double Age, int Richness)[] stages = [(10, 1, 0), (18, 4, 0), (28, 9, 60), (40, 15, 160), (54, 24, 420), (70, 36, 540)];

    public static IEnumerable<int> Heights => stages.Select(stage => stage.Height);

    // from the height it has, 0 for a sapling; it never shrinks
    public static int HeightAt(double age, int richness, int height) =>
        stages.SkipWhile(stage => stage.Height <= height).TakeWhile(stage => stage.Age <= age && stage.Richness <= richness).LastOrDefault((height, 0, 0)).Height;

    public static double AgeOf(int height) => stages.LastOrDefault(stage => stage.Height <= height).Age;

    // months go by; it never gets older than its next size, so that one is not skipped once the garden is rich enough
    public static double Older(double age, double months, double pace, int height) => Math.Min(age + months * pace, After(height)?.Age ?? age);

    // the next size and what it asks for, null for a giant
    public static (int Height, double Age, int Richness)? After(int height) => stages.Where(stage => stage.Height > height).Select(stage => ((int, double, int)?)stage).FirstOrDefault();
}
