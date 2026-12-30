using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameMenuManager : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject hudRoot; // Optional: your Health/Hunger/Thirst UI group

    [Header("Player References")]
    [SerializeField] private MonoBehaviour playerController;
    [SerializeField] private PlayerStats playerStats;

    public static bool IsInMainMenu { get; private set; }
    public static bool IsPaused { get; private set; }
    public static bool IsMenuOpen => IsInMainMenu || IsPaused;

    private static bool _skipMenuOnReload;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        IsInMainMenu = false;
        IsPaused = false;
        _skipMenuOnReload = false;
    }

    private void Awake()
    {
        IsInMainMenu = false;
        IsPaused = false;

        if (playerStats == null)
            playerStats = FindAnyObjectByType<PlayerStats>();
    }

    private void Start()
    {
        if (_skipMenuOnReload)
        {
            _skipMenuOnReload = false;
            StartGame();
        }
        else
        {
            ShowMainMenu();
        }
    }

    private void Update()
    {
        if (IsInMainMenu) return;
        if (playerStats != null && playerStats.IsDead) return;

        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            // Don't pause on the same Esc press that closed the inventory
            if (InventoryUI.IsOpen || InventoryUI.ClosedThisFrame || CraftingUI.IsOpen || CraftingUI.ClosedThisFrame) return;


            if (IsPaused) ResumeGame();
            else PauseGame();
        }
    }

    public void ShowMainMenu()
    {
        IsInMainMenu = true;
        IsPaused = false;

        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(false);

        Time.timeScale = 0f;
        SetGameplayInput(false);
    }

    public void StartGame()
    {
        IsInMainMenu = false;
        IsPaused = false;

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(true);

        Time.timeScale = 1f;
        SetGameplayInput(true);
    }

    public void PauseGame()
    {
        if (IsInMainMenu) return;

        IsPaused = true;

        if (pausePanel != null) pausePanel.SetActive(true);

        Time.timeScale = 0f;
        SetGameplayInput(false);
    }

    public void ResumeGame()
    {
        IsPaused = false;

        if (pausePanel != null) pausePanel.SetActive(false);

        Time.timeScale = 1f;
        SetGameplayInput(true);
    }

    public void RestartGame()
    {
        _skipMenuOnReload = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        _skipMenuOnReload = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetGameplayInput(bool enabledState)
    {
        if (playerController != null)
            playerController.enabled = enabledState;

        Cursor.lockState = enabledState ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabledState;
    }
}
