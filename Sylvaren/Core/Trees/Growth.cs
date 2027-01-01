namespace Sylvaren.Core.Trees;

public static class Growth
{
    static readonly (int Height, double Age, int Richness)[] stages = [(10, 1, 0), (18, 4, 0), (28, 9, 60), (40, 25, 250), (54, 52, 420), (70, 106, 540)];

    public static IEnumerable<int> Heights => stages.Select(stage => stage.Height);

    public static int HeightAt(double age, int richness, int height) =>
        stages.SkipWhile(stage => stage.Height <= height).TakeWhile(stage => stage.Age <= age && stage.Richness <= richness).LastOrDefault((height, 0, 0)).Height;

    public static double MonthsAt(int height) => stages.LastOrDefault(stage => stage.Height <= height).Age;

    public static double AgeAfter(double age, double months, double pace, int height) => Math.Min(age + months * pace, NextStage(height)?.Age ?? age);

    public static (int Height, double Age, int Richness)? NextStage(int height) => stages.Where(stage => stage.Height > height).Select(stage => ((int, double, int)?)stage).FirstOrDefault();
}
