using System;
using System.Collections.Generic;
using UnityEngine;

public class CraftingSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private Transform dropOrigin; // Optional: leave blank to use player transform

    [Header("Available Recipes")]
    [SerializeField] private List<CraftingRecipe> recipes = new();

    public IReadOnlyList<CraftingRecipe> Recipes => recipes;
    public event Action<CraftingRecipe> OnItemCrafted;

    private readonly Dictionary<ItemData, int> _requiredCounts = new();

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<InventorySystem>();
        if (inventory == null)
            inventory = FindAnyObjectByType<InventorySystem>();
    }

    public bool CanCraft(CraftingRecipe recipe)
    {
        if (inventory == null || !BuildRequirementMap(recipe))
            return false;

        foreach (var entry in _requiredCounts)
        {
            if (!inventory.HasItem(entry.Key, entry.Value))
                return false;
        }

        return true;
    }

        public bool Craft(CraftingRecipe recipe)
    {
        if (!CanCraft(recipe))
            return false;

        // Snapshot into a local list so RemoveItem -> OnInventoryChanged -> CanCraft -> _requiredCounts.Clear()
        // never mutates the collection we're looping over.
        var toRemove = new List<RecipeIngredient>(_requiredCounts.Count);
        foreach (var entry in _requiredCounts)
            toRemove.Add(new RecipeIngredient { item = entry.Key, amount = entry.Value });

        var removed = new List<RecipeIngredient>(toRemove.Count);
        for (int i = 0; i < toRemove.Count; i++)
        {
            RecipeIngredient req = toRemove[i];
            if (!inventory.RemoveItem(req.item, req.amount))
            {
                Refund(removed);
                return false;
            }

            removed.Add(req);
        }

        int leftover = inventory.AddItem(recipe.resultItem, recipe.resultAmount);
        if (leftover > 0)
        {
            if (recipe.resultItem.worldPrefab != null)
            {
                DropLeftover(recipe.resultItem, leftover);
            }
            else if (leftover == recipe.resultAmount)
            {
                Refund(removed);
                Debug.LogWarning($"[Crafting] Inventory full and '{recipe.resultItem.itemName}' has no World Prefab. Craft cancelled.");
                return false;
            }
            else
            {
                Debug.LogWarning($"[Crafting] Could not fit {leftover}x '{recipe.resultItem.itemName}' and it has no World Prefab.");
            }
        }

        OnItemCrafted?.Invoke(recipe);
        return true;
    }

    private bool BuildRequirementMap(CraftingRecipe recipe)
    {
        _requiredCounts.Clear();

        if (recipe == null || recipe.resultItem == null || recipe.ingredients == null || recipe.ingredients.Count == 0)
            return false;

        foreach (var ing in recipe.ingredients)
        {
            if (ing.item == null || ing.amount <= 0)
                return false;

            if (_requiredCounts.ContainsKey(ing.item))
                _requiredCounts[ing.item] += ing.amount;
            else
                _requiredCounts[ing.item] = ing.amount;
        }

        return true;
    }

    private void Refund(List<RecipeIngredient> items)
    {
        foreach (var entry in items)
            inventory.AddItem(entry.item, entry.amount);
    }

    private void DropLeftover(ItemData item, int amount)
    {
        Transform origin = dropOrigin != null ? dropOrigin : transform;
        Vector3 spawnPos = origin.position + origin.forward * 1.2f + Vector3.up * 0.5f;

        GameObject dropped = Instantiate(item.worldPrefab, spawnPos, Quaternion.identity);
        if (dropped.TryGetComponent<PickupItem>(out var pickup))
            pickup.SetAmount(amount);
    }
}
