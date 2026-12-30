using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text countText;

    private int slotIndex;
    private InventorySystem inventory;

    public void Setup(int index, InventorySystem owner)
    {
        slotIndex = index;
        inventory = owner;
    }

    public void Refresh(InventorySlot slot)
    {
        if (slot == null || slot.IsEmpty)
        {
            iconImage.enabled = false;
            iconImage.sprite = null;
            countText.text = string.Empty;
            return;
        }

        iconImage.enabled = true;
        iconImage.sprite = slot.item.icon;
        countText.text = slot.quantity > 1 ? slot.quantity.ToString() : string.Empty;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (inventory == null) return;

        if (eventData.button == PointerEventData.InputButton.Left)
            inventory.UseSlot(slotIndex);
        else if (eventData.button == PointerEventData.InputButton.Right)
            inventory.DropSlot(slotIndex);
    }
}
