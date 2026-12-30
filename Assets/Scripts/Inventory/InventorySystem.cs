using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventorySlot
{
    public ItemData item;
    public int quantity;

    public bool IsEmpty => item == null || quantity <= 0;

    public void Clear()
    {
        item = null;
        quantity = 0;
    }
}

public class InventorySystem : MonoBehaviour
{
    [Header("Capacity")]
    [SerializeField] private int slotCount = 16;

    [Header("References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private Transform dropOrigin; // Player camera or a Transform in front of the player
    [SerializeField] private float dropDistance = 1.2f;
    [SerializeField] private float dropForce = 3f;

    public IReadOnlyList<InventorySlot> Slots => slots;
    public event Action OnInventoryChanged;

    private List<InventorySlot> slots = new();

    private void Awake()
    {
        if (playerStats == null) playerStats = GetComponent<PlayerStats>();
        if (dropOrigin == null && Camera.main != null) dropOrigin = Camera.main.transform;

        slots = new List<InventorySlot>(slotCount);
        for (int i = 0; i < slotCount; i++)
            slots.Add(new InventorySlot());
    }

    // Returns leftover items that didn't fit (0 = all added)
    public int AddItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return amount;

        int remaining = amount;
        bool changed = false;

        // Pass 1: stack onto existing partial slots
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            var slot = slots[i];
            if (slot.item == item && slot.quantity < item.maxStack)
            {
                int add = Mathf.Min(remaining, item.maxStack - slot.quantity);
                slot.quantity += add;
                remaining -= add;
                changed = true;
            }
        }

        // Pass 2: fill empty slots
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            var slot = slots[i];
            if (slot.IsEmpty)
            {
                int add = Mathf.Min(remaining, item.maxStack);
                slot.item = item;
                slot.quantity = add;
                remaining -= add;
                changed = true;
            }
        }

        if (changed) OnInventoryChanged?.Invoke();
        return remaining;
    }

    public bool RemoveItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0 || GetItemCount(item) < amount)
            return false;

        int remaining = amount;
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            var slot = slots[i];
            if (slot.item != item) continue;

            int take = Mathf.Min(remaining, slot.quantity);
            slot.quantity -= take;
            remaining -= take;
            if (slot.quantity <= 0) slot.Clear();
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    public int GetItemCount(ItemData item)
    {
        int total = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].item == item)
                total += slots[i].quantity;
        }
        return total;
    }

    public bool HasItem(ItemData item, int amount = 1) => GetItemCount(item) >= amount;

    public bool UseSlot(int index)
    {
        if (!IsValidSlot(index) || slots[index].IsEmpty) return false;

        ItemData item = slots[index].item;
        if (!item.isConsumable || playerStats == null) return false;

        playerStats.ApplyConsumable(item.healthRestore, item.hungerRestore, item.thirstRestore);

        DecrementSlot(index, 1);
        return true;
    }

    public void DropSlot(int index)
    {
        if (!IsValidSlot(index) || slots[index].IsEmpty) return;

        ItemData item = slots[index].item;
        if (item.worldPrefab != null && dropOrigin != null)
        {
            Vector3 spawnPos = dropOrigin.position + dropOrigin.forward * dropDistance;
            GameObject dropped = Instantiate(item.worldPrefab, spawnPos, Quaternion.identity);

            if (dropped.TryGetComponent<PickupItem>(out var pickup)) pickup.SetAmount(1);

            if (dropped.TryGetComponent<Rigidbody>(out var rb))
                rb.AddForce((dropOrigin.forward + Vector3.up * 0.35f).normalized * dropForce, ForceMode.Impulse);
        }

        DecrementSlot(index, 1);
    }

    private void DecrementSlot(int index, int amount)
    {
        slots[index].quantity -= amount;
        if (slots[index].quantity <= 0) slots[index].Clear();
        OnInventoryChanged?.Invoke();
    }

    private bool IsValidSlot(int index) => index >= 0 && index < slots.Count;
}
