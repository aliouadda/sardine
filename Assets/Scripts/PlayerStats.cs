using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerStats : MonoBehaviour
{
    [Header("Max Values")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float maxHunger = 100f;
    [SerializeField] private float maxThirst = 100f;

    [Header("Drain Rates (per second)")]
    [SerializeField] private DayNightCycle dayNightCycle;
    [SerializeField] private float nightDrainMultiplier = 1.5f;
    [SerializeField] private float hungerDrainPerSecond = 1.0f;
    [SerializeField] private float thirstDrainPerSecond = 1.5f;
    [SerializeField] private float starvationDamagePerSecond = 4f;
    [SerializeField] private float dehydrationDamagePerSecond = 6f;

    [Header("UI References")]
    [SerializeField] private Slider healthBar;
    [SerializeField] private Slider hungerBar;
    [SerializeField] private Slider thirstBar;
    [SerializeField] private GameObject gameOverPanel;

    public float Health { get; private set; }
    public float Hunger { get; private set; }
    public float Thirst { get; private set; }
    public bool IsDead { get; private set; }

    private PlayerController _playerController;

    private void Awake(){
        _playerController = GetComponent<PlayerController>();

        Health = maxHealth;
        Hunger = maxHunger;
        Thirst = maxThirst;

        SetupSlider(healthBar, maxHealth);
        SetupSlider(hungerBar, maxHunger);
        SetupSlider(thirstBar, maxThirst);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        UpdateUI();
    }

    private void Update(){
        if (IsDead){
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                RestartGame();
            return;
        }

        float drainMultiplier = (dayNightCycle != null && dayNightCycle.IsNight)
            ? nightDrainMultiplier
            : 1f;

        Hunger = Mathf.Max(0f, Hunger - hungerDrainPerSecond * drainMultiplier * Time.deltaTime);
        Thirst = Mathf.Max(0f, Thirst - thirstDrainPerSecond * drainMultiplier * Time.deltaTime);

        float damage = 0f;
        if (Hunger <= 0f) damage += starvationDamagePerSecond * Time.deltaTime;
        if (Thirst <= 0f) damage += dehydrationDamagePerSecond * Time.deltaTime;

        if (damage > 0f)
            TakeDamage(damage);

        UpdateUI();
    }

    public void TakeDamage(float amount){
        if (IsDead || amount <= 0f)
            return;

        Health = Mathf.Max(0f, Health - amount);
        if (Health <= 0f)
            Die();
    }


    public void RestoreHealth(float amount){
        if (IsDead || amount <= 0f) return;
        Health = Mathf.Min(maxHealth, Health + amount);
        UpdateUI();
    }

    public void RestoreHunger(float amount){
        if (IsDead || amount <= 0f) return;
        Hunger = Mathf.Min(maxHunger, Hunger + amount);
        UpdateUI();
    }

    public void RestoreThirst(float amount){
        if (IsDead || amount <= 0f) return;
        Thirst = Mathf.Min(maxThirst, Thirst + amount);
        UpdateUI();
    }

    private void Die(){
        IsDead = true;
        UpdateUI();

        if (_playerController != null)
            _playerController.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    public void RestartGame(){
        var menu = FindAnyObjectByType<GameMenuManager>();
        if (menu != null){
            menu.RestartGame();
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateUI(){
        if (healthBar != null) healthBar.value = Health;
        if (hungerBar != null) hungerBar.value = Hunger;
        if (thirstBar != null) thirstBar.value = Thirst;
    }

    private static void SetupSlider(Slider slider, float maxValue){
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = maxValue;
        slider.value = maxValue;
    }

    public void ApplyConsumable(float healthDelta, float hungerDelta, float thirstDelta){
    Health = Mathf.Clamp(Health + healthDelta, 0f, maxHealth);
    Hunger = Mathf.Clamp(Hunger + hungerDelta, 0f, maxHunger);
    Thirst = Mathf.Clamp(Thirst + thirstDelta, 0f, maxThirst);
    }

}

