using UnityEngine;

public enum ItemCategory
{
    Consumable,
    Resource,
    Tool,
    Misc
}

[CreateAssetMenu(fileName = "NewItem", menuName = "Sardine/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Identity")]
    public string itemName = "New Item";
    [TextArea] public string description;
    public Sprite icon;
    public ItemCategory category = ItemCategory.Misc;

    [Header("Stacking & World")]
    [Min(1)] public int maxStack = 10;
    public GameObject worldPrefab;

    [Header("Consumable Effects")]
    public bool isConsumable;
    public float healthRestore;
    public float hungerRestore;
    public float thirstRestore;
}
