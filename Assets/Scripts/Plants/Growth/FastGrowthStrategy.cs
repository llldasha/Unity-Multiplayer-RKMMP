public class FastGrowthStrategy : IGrowthStrategy
{
    private float multiplier;

    public FastGrowthStrategy(float multiplier)
    {
        this.multiplier = multiplier;
    }

    public float CalculateGrowth(float deltaTime)
    {
        return deltaTime * multiplier;
    }
}