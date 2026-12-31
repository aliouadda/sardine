using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CraftingUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CraftingSystem craftingSystem;
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private MonoBehaviour playerController; // Drag PlayerController here
    [SerializeField] private GameObject craftingPanel;
    [SerializeField] private Transform rowContainer;
    [SerializeField] private CraftingRowUI rowPrefab;

    private PlayerStats _playerStats;

    public static bool IsOpen { get; private set; }
    public static bool ClosedThisFrame => Time.frameCount == _lastClosedFrame;

    private static int _lastClosedFrame = -1;
    private readonly List<CraftingRowUI> _rows = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        IsOpen = false;
        _lastClosedFrame = -1;
    }

    private void Awake()
    {
        IsOpen = false;
        _lastClosedFrame = -1;

        if (craftingSystem == null) craftingSystem = FindAnyObjectByType<CraftingSystem>();
        if (inventory == null) inventory = FindAnyObjectByType<InventorySystem>();
        if (craftingPanel != null) craftingPanel.SetActive(false);
        _playerStats = FindAnyObjectByType<PlayerStats>();
    }

    private void OnEnable()
    {
        if (inventory != null) inventory.OnInventoryChanged += RefreshAll;
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= RefreshAll;
        IsOpen = false;
        _lastClosedFrame = -1;
    }

    private void Start()
    {
        BuildRows();
        RefreshAll();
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

        // Tuck away automatically if Main Menu, Pause, or Death froze time
        if (Time.timeScale == 0f)
        {
            if (IsOpen) Close(restoreGameplayState: false);
            return;
        }

        if (kb.cKey.wasPressedThisFrame)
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
        if (craftingPanel == null) return;

        // Seamlessly swap out Inventory if it was open
        if (InventoryUI.IsOpen)
        {
            var invUI = FindAnyObjectByType<InventoryUI>();
            if (invUI != null) invUI.Close(restoreGameplayState: false);
        }

        IsOpen = true;
        craftingPanel.SetActive(true);
        RefreshAll();

        if (playerController != null) playerController.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close(bool restoreGameplayState)
    {
        if (IsOpen) _lastClosedFrame = Time.frameCount;

        IsOpen = false;
        if (craftingPanel != null) craftingPanel.SetActive(false);

        if (restoreGameplayState)
        {
            if (playerController != null) playerController.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void BuildRows()
    {
        if (craftingSystem == null || rowContainer == null || rowPrefab == null) return;

        for (int i = rowContainer.childCount - 1; i >= 0; i--)
            Destroy(rowContainer.GetChild(i).gameObject);

        _rows.Clear();

        for (int i = 0; i < craftingSystem.Recipes.Count; i++)
        {
            CraftingRecipe recipe = craftingSystem.Recipes[i];
            if (recipe == null) continue;

            CraftingRowUI row = Instantiate(rowPrefab, rowContainer);
            row.Setup(recipe, craftingSystem, inventory);
            _rows.Add(row);
        }
    }

    private void RefreshAll()
    {
        for (int i = 0; i < _rows.Count; i++)
            _rows[i].Refresh();
    }
}
