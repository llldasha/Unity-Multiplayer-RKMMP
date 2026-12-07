using UnityEngine;

[CreateAssetMenu(
    fileName = "NewCrop",
    menuName = "Farming/Crop Data"
)]
public class CropData : ScriptableObject
{
    public string cropName;

    public GameObject plantPrefab;

    public Sprite icon;

    public float growthDuration = 60f;

    public int sellPrice = 10;

    public int harvestAmount = 1;

    public int maxGrowthStage = 3;
}