public class LinearGrowthStrategy : IGrowthStrategy
{
    private float speed;

    public LinearGrowthStrategy(float speed)
    {
        this.speed = speed;
    }

    public float CalculateGrowth(float deltaTime)
    {
        return deltaTime * speed;
    }
}