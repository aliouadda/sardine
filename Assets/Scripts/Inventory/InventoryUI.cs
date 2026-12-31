using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private MonoBehaviour playerController; // Drag PlayerController here
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private InventorySlotUI slotPrefab;

    private PlayerStats _playerStats;

    public static bool IsOpen { get; private set; }
    public static bool ClosedThisFrame => Time.frameCount == _lastClosedFrame;

    private static int _lastClosedFrame = -1;
    private readonly List<InventorySlotUI> slotUIs = new();

    private void Awake()
    {
        IsOpen = false;
        _lastClosedFrame = -1;

        if (inventory == null) inventory = FindAnyObjectByType<InventorySystem>();
        if (inventoryPanel != null) inventoryPanel.SetActive(false);
        _playerStats = FindAnyObjectByType<PlayerStats>();
    }

    private void OnEnable()
    {
        if (inventory != null) inventory.OnInventoryChanged += RefreshUI;
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= RefreshUI;
        IsOpen = false;
        _lastClosedFrame = -1;
    }

    private void Start()
    {
        BuildSlots();
        RefreshUI();
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // No opening or closing after death: closing would re-enable movement
        if (_playerStats != null && _playerStats.IsDead)
        {
            if (IsOpen) Close(restoreGameplayState: false);
            return;
        }

        // If Pause or Game Over froze time while open, tuck the panel away cleanly
        if (Time.timeScale == 0f)
        {
            if (IsOpen) Close(restoreGameplayState: false);
            return;
        }

        if (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)
        {
            if (IsOpen) Close(true);
            else Open();
        }
        else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
        {
            Close(true);
        }
    }

    public void Open()
    {
        if (CraftingUI.IsOpen)
        {
            var craftingUI = FindAnyObjectByType<CraftingUI>();
            if (craftingUI != null) craftingUI.Close(restoreGameplayState: false);
        }

        if (inventoryPanel == null) return;

        IsOpen = true;
        inventoryPanel.SetActive(true);
        RefreshUI();

        if (playerController != null) playerController.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close(bool restoreGameplayState)
    {
        if (IsOpen) _lastClosedFrame = Time.frameCount;

        IsOpen = false;
        if (inventoryPanel != null) inventoryPanel.SetActive(false);

        if (restoreGameplayState)
        {
            if (playerController != null) playerController.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void BuildSlots()
    {
        if (inventory == null || slotContainer == null || slotPrefab == null) return;

        for (int i = 0; i < inventory.Slots.Count; i++)
        {
            var ui = Instantiate(slotPrefab, slotContainer);
            ui.Setup(i, inventory);
            slotUIs.Add(ui);
        }
    }

    private void RefreshUI()
    {
        if (inventory == null) return;

        for (int i = 0; i < slotUIs.Count && i < inventory.Slots.Count; i++)
            slotUIs[i].Refresh(inventory.Slots[i]);
    }
}
