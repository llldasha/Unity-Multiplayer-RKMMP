using System;

public static class EventBus
{
    public static event Action<PlantGrowthEvent>
        OnPlantGrowth;

    public static void Publish(PlantGrowthEvent eventData)
    {
        OnPlantGrowth?.Invoke(eventData);
    }

    public static void Subscribe(
        Action<PlantGrowthEvent> listener
    )
    {
        OnPlantGrowth += listener;
    }

    public static void Unsubscribe(
        Action<PlantGrowthEvent> listener
    )
    {
        OnPlantGrowth -= listener;
    }
}

public class PlantGrowthEvent
{
    public Plant Plant { get; }

    public PlantGrowthEvent(Plant plant)
    {
        Plant = plant;
    }
}