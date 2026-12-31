using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private TextMeshProUGUI promptText;

    [Header("Interaction")]
    [SerializeField] private float interactDistance = 3.5f;
    [SerializeField] private LayerMask interactLayers = ~0;

    private PlayerStats _playerStats;
    private PickupItem _currentItem;
    private InventorySystem inventory;
    private InventorySystem _inventory;

    private void Awake()
    {
        _playerStats = GetComponent<PlayerStats>();
        SetPrompt(null);
        inventory = GetComponent<InventorySystem>();
        _inventory = GetComponent<InventorySystem>();
    }

    private void Update(){
        if (GameMenuManager.IsMenuOpen || InventoryUI.IsOpen || CraftingUI.IsOpen)
        {
            _currentItem = null;
            SetPrompt(null);
            return;
        }

        if (_playerStats != null && _playerStats.IsDead)
        {
            _currentItem = null;
            SetPrompt(null);
            return;
        }

        CheckForInteractable();

        if (_currentItem != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (_currentItem.Collect(_inventory))
            {
                // Trigger your pickup SFX here if you play it from PlayerInteractor
                _currentItem = null;
                SetPrompt(null);
            }
            else
            {
                Debug.Log("Inventory full!");
            }
        }
    }


    private void CheckForInteractable()
    {
        if (cameraTransform == null)
        {
            _currentItem = null;
            SetPrompt(null);
            return;
        }

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayers, QueryTriggerInteraction.Ignore))
        {
            PickupItem item = hit.collider.GetComponentInParent<PickupItem>();
            if (item != null)
            {
                _currentItem = item;
                string label = item.itemData != null ? item.itemData.itemName : "Item";
                string prompt = item.Amount > 1
                    ? $"[E] Pick up {label} (x{item.Amount})"
                    : $"[E] Pick up {label}";
                SetPrompt(prompt);
                return;
            }
        }


        _currentItem = null;
        SetPrompt(null);
    }

    private void SetPrompt(string message)
    {
        if (promptText == null) return;

        bool hasMessage = !string.IsNullOrEmpty(message);
        promptText.gameObject.SetActive(hasMessage);
        if (hasMessage)
            promptText.text = message;
    }
}