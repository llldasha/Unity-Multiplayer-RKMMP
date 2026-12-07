
using System;

[Serializable]
public struct InventoryItem
{
    public string itemName;
    public int amount;


    public InventoryItem(string itemName, int amount) // Конструктор структуры
    {
        this.itemName = itemName;
        this.amount = amount;
    }
}
