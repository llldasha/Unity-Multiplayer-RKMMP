using Unity.VisualScripting;
using UnityEngine;

public class Plant : MonoBehaviour
{
    public CropData Data { get; private set; }

    public float GrowthProgress { get; private set; }

    public int CurrentStage { get; private set; }

    private IGrowthStrategy growthStrategy;

    public void Initialize(
        CropData data,
        IGrowthStrategy strategy
    )
    {
        Data = data;
        growthStrategy = strategy;
        GrowthProgress = 0f;
        CurrentStage = 0;
    }

    private void Update()
    {
        if (Data == null || CurrentStage >= Data.maxGrowthStage)
            return;

        GrowthProgress += growthStrategy.CalculateGrowth(
            Time.deltaTime
        );

        float normalizedProgress =
            GrowthProgress / Data.growthDuration;

        int newStage = Mathf.Min(
            Mathf.FloorToInt(normalizedProgress * Data.maxGrowthStage),
            Data.maxGrowthStage
        );

        if (newStage != CurrentStage)
        {
            CurrentStage = newStage;
            EventBus.Publish(new PlantGrowthEvent(this));
        }
    }

    public bool IsReadyToHarvest()
    {
        return CurrentStage >= Data.maxGrowthStage;
    }
}