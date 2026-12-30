using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CraftingRowUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text ingredientsText;
    [SerializeField] private Button craftButton;

    private CraftingRecipe _recipe;
    private CraftingSystem _crafting;
    private InventorySystem _inventory;
    private readonly StringBuilder _sb = new();

    public void Setup(CraftingRecipe recipe, CraftingSystem crafting, InventorySystem inventory)
    {
        _recipe = recipe;
        _crafting = crafting;
        _inventory = inventory;

        if (iconImage != null)
        {
            iconImage.preserveAspect = true;
            Sprite icon = recipe != null && recipe.resultItem != null ? recipe.resultItem.icon : null;
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }

        if (nameText != null && recipe != null)
        {
            nameText.text = recipe.resultAmount > 1
                ? $"{recipe.DisplayName} (x{recipe.resultAmount})"
                : recipe.DisplayName;
        }

        if (craftButton != null)
        {
            craftButton.onClick.RemoveListener(OnCraftClicked);
            craftButton.onClick.AddListener(OnCraftClicked);
        }

        Refresh();
    }

    public void Refresh()
    {
        if (_recipe == null) return;

        if (ingredientsText != null)
        {
            _sb.Clear();
            for (int i = 0; i < _recipe.ingredients.Count; i++)
            {
                var ing = _recipe.ingredients[i];
                if (ing.item == null) continue;

                int have = _inventory != null ? _inventory.GetItemCount(ing.item) : 0;
                string color = have >= ing.amount ? "#7EE787" : "#F85149";

                if (_sb.Length > 0) _sb.Append("  •  ");
                _sb.Append($"<color={color}>{ing.item.itemName} {have}/{ing.amount}</color>");
            }

            ingredientsText.text = _sb.ToString();
        }

        if (craftButton != null)
            craftButton.interactable = _crafting != null && _crafting.CanCraft(_recipe);
    }

    private void OnCraftClicked()
    {
        if (_crafting == null || _recipe == null) return;
        _crafting.Craft(_recipe);
    }

    private void OnDestroy()
    {
        if (craftButton != null)
            craftButton.onClick.RemoveListener(OnCraftClicked);
    }
}
