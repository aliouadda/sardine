using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct RecipeIngredient
{
    public ItemData item;
    [Min(1)] public int amount;
}

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Sardine/Crafting Recipe")]
public class CraftingRecipe : ScriptableObject
{
    [Header("Info")]
    public string recipeName;

    [Header("Ingredients")]
    public List<RecipeIngredient> ingredients = new();

    [Header("Output")]
    public ItemData resultItem;
    [Min(1)] public int resultAmount = 1;

    public string DisplayName =>
        !string.IsNullOrWhiteSpace(recipeName)
            ? recipeName
            : (resultItem != null ? resultItem.itemName : name);
}
