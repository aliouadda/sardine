using UnityEngine;

public class PickupItem : MonoBehaviour
{
    public ItemData itemData;
    [SerializeField, Min(1)] private int amount = 1;

    public int Amount => amount;

    public void SetAmount(int newAmount) => amount = Mathf.Max(1, newAmount);

    // Returns true if at least 1 item was added to the inventory
    public bool Collect(InventorySystem inventory)
    {
        if (inventory == null || itemData == null) return false;

        int original = amount;
        int leftover = inventory.AddItem(itemData, amount);

        if (leftover == 0)
        {
            Destroy(gameObject);
            return true;
        }

        amount = leftover; // Leave whatever didn't fit on the ground
        return leftover < original;
        
    }
    
    
}
