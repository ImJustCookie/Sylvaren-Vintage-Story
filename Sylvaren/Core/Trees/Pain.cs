namespace Sylvaren.Core.Trees;

public static class Pain
{
    const float HealthAlwaysLeft = 1;

    public static float Bearable(float health, float much) => Math.Clamp(health - HealthAlwaysLeft, 0, much);
}
