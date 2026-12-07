using UnityEngine;

public class PlotController : MonoBehaviour
{
    [SerializeField] private Transform plantPoint;

    private Plant currentPlant;

    public bool IsEmpty => currentPlant == null;

    public bool TryPlant(CropData cropData, PlantFactory factory)
    {
        if (!IsEmpty)
        {
            Debug.Log("This plot is already occupied!");
            return false;
        }

        if (cropData == null || factory == null)
            return false;

        currentPlant = factory.CreatePlant(
            cropData,
            plantPoint != null ? plantPoint : transform
        );

        if (currentPlant == null)
            return false;

        Debug.Log("Plant planted: " + cropData.cropName);

        return true;
    }
}