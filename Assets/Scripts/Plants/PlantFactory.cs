using UnityEngine;

public class PlantFactory : MonoBehaviour
{
    public Plant CreatePlant(CropData data, Transform spawnPoint)
    {
        if (data == null || data.plantPrefab == null)
        {
            Debug.LogWarning("CropData or prefab is missing!");
            return null;
        }

        PlantBuilder builder = new PlantBuilder();

        Plant plant = builder
            .SetData(data)
            .SetGrowthStrategy(
                new LinearGrowthStrategy(1f)
            )
            .Build(data.plantPrefab);

        if (plant == null)
            return null;

        plant.transform.SetParent(spawnPoint, false);
        plant.transform.localPosition = Vector3.zero;
        plant.transform.localRotation = Quaternion.identity;

        return plant;
    }
}