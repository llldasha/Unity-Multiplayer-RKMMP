using UnityEngine;

public class PlantBuilder
{
    private CropData data;
    private IGrowthStrategy strategy;

    public PlantBuilder SetData(CropData cropData)
    {
        data = cropData;
        return this;
    }

    public PlantBuilder SetGrowthStrategy(
        IGrowthStrategy growthStrategy
    )
    {
        strategy = growthStrategy;
        return this;
    }

    public Plant Build(GameObject prefab)
    {
        GameObject instance = Object.Instantiate(prefab);

        Plant plant = instance.GetComponent<Plant>();

        plant.Initialize(data, strategy);

        return plant;
    }
}