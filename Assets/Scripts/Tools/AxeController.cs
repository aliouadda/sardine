using UnityEngine;
using UnityEngine.InputSystem;

public interface IHittable
{
    void OnHit(float damage, Vector3 hitPoint, Vector3 hitNormal);
}

public class AxeController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform axePivot;   // Empty parent at the wrist/grip (animated)
    [SerializeField] private GameObject axeModel;  // Mesh child toggled on/off

    [Header("Item")]
    [SerializeField] private ItemData axeItem;     // Drag your WoodenAxe ItemData here
    [SerializeField] private bool autoEquipOnAcquire = true;

    [Header("Swing & Hit Settings")]
    [SerializeField] private float hitRange = 2.6f;
    [SerializeField] private float hitDamage = 25f;
    [SerializeField] private float swingDuration = 0.42f;
    [SerializeField] [Range(0.2f, 0.7f)] private float hitTiming = 0.42f; // Normalized point in swing
    [SerializeField] private float swingCooldown = 0.1f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Swing Pose (Local Offsets)")]
    [SerializeField] private Vector3 windupRotation = new Vector3(-28f, 18f, -12f);
    [SerializeField] private Vector3 windupPosition = new Vector3(0.03f, 0.06f, -0.05f);
    [SerializeField] private Vector3 chopRotation = new Vector3(58f, -32f, 24f);
    [SerializeField] private Vector3 chopPosition = new Vector3(-0.08f, -0.07f, 0.10f);

    public bool IsEquipped { get; private set; }
    public bool IsSwinging => _isSwinging;

    private Vector3 _restLocalPos;
    private Quaternion _restLocalRot;
    private bool _holstered;
    private bool _hadAxe;
    private bool _isSwinging;
    private bool _hitApplied;
    private float _swingElapsed;
    private float _cooldownTimer;

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<InventorySystem>();
        if (inventory == null) inventory = FindAnyObjectByType<InventorySystem>();

        if (playerStats == null) playerStats = GetComponent<PlayerStats>();
        if (playerStats == null) playerStats = FindAnyObjectByType<PlayerStats>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (axePivot != null)
        {
            _restLocalPos = axePivot.localPosition;
            _restLocalRot = axePivot.localRotation;
        }
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += SyncEquippedState;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= SyncEquippedState;

        CancelSwing();
    }

    private void Start()
    {
        SyncEquippedState();
    }

    private void Update()
    {
        if (_cooldownTimer > 0f)
            _cooldownTimer -= Time.deltaTime;

        if (_isSwinging)
            UpdateSwing();

        if (Time.timeScale == 0f || GameMenuManager.IsMenuOpen || InventoryUI.IsOpen || CraftingUI.IsOpen)
            return;

        if (playerStats != null && playerStats.IsDead)
        {
            if (IsEquipped) SetVisualEquipped(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        // Press 1 to draw/holster once you own an axe
        if (Keyboard.current != null && Keyboard.current.digit1Key.wasPressedThisFrame && HasAxe())
        {
            _holstered = !_holstered;
            SyncEquippedState();
        }

        // Left-click to swing
        if (IsEquipped && !_isSwinging && _cooldownTimer <= 0f &&
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            StartSwing();
        }
    }

    private bool HasAxe()
    {
        return inventory != null && axeItem != null && inventory.HasItem(axeItem, 1);
    }

    private void SyncEquippedState()
    {
        bool hasAxe = HasAxe();

        // Automatically pull the axe out the moment you craft or pick up your first one
        if (hasAxe && !_hadAxe && autoEquipOnAcquire)
            _holstered = false;

        _hadAxe = hasAxe;

        bool shouldEquip = hasAxe && !_holstered && (playerStats == null || !playerStats.IsDead);
        SetVisualEquipped(shouldEquip);
    }

    private void SetVisualEquipped(bool equipped)
    {
        IsEquipped = equipped;

        if (axeModel != null)
            axeModel.SetActive(equipped);

        if (!equipped)
            CancelSwing();
    }

    private void StartSwing()
    {
        _isSwinging = true;
        _hitApplied = false;
        _swingElapsed = 0f;
    }

    private void UpdateSwing()
    {
        if (axePivot == null)
        {
            _isSwinging = false;
            return;
        }

        _swingElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_swingElapsed / Mathf.Max(0.05f, swingDuration));

        if (t < 0.25f)
        {
            // Wind up
            float k = Smooth(t / 0.25f);
            axePivot.localPosition = Vector3.Lerp(_restLocalPos, _restLocalPos + windupPosition, k);
            axePivot.localRotation = _restLocalRot * Quaternion.Euler(Vector3.Lerp(Vector3.zero, windupRotation, k));
        }
        else if (t < 0.5f)
        {
            // Chop down
            float k = (t - 0.25f) / 0.25f;
            k = k * k; // Fast snap into the strike
            axePivot.localPosition = Vector3.Lerp(_restLocalPos + windupPosition, _restLocalPos + chopPosition, k);
            axePivot.localRotation = _restLocalRot * Quaternion.Euler(Vector3.Lerp(windupRotation, chopRotation, k));
        }
        else
        {
            // Return to rest
            float k = Smooth((t - 0.5f) / 0.5f);
            axePivot.localPosition = Vector3.Lerp(_restLocalPos + chopPosition, _restLocalPos, k);
            axePivot.localRotation = _restLocalRot * Quaternion.Euler(Vector3.Lerp(chopRotation, Vector3.zero, k));
        }

        if (!_hitApplied && t >= hitTiming)
        {
            _hitApplied = true;
            PerformHit();
        }

        if (t >= 1f)
        {
            CancelSwing();
            _cooldownTimer = swingCooldown;
        }
    }

    private void PerformHit()
    {
        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, hitRange, hitLayers, QueryTriggerInteraction.Ignore))
        {
            var target = hit.collider.GetComponentInParent<IHittable>();
            if (target != null)
            {
                target.OnHit(hitDamage, hit.point, hit.normal);
            }
            else
            {
                Debug.Log($"[Axe] Hit {hit.collider.name} at {hit.distance:F2}m");
            }
        }
    }

    private void CancelSwing()
    {
        _isSwinging = false;
        _hitApplied = false;
        _swingElapsed = 0f;

        if (axePivot != null)
        {
            axePivot.localPosition = _restLocalPos;
            axePivot.localRotation = _restLocalRot;
        }
    }

    private static float Smooth(float x) => x * x * (3f - 2f * x);
}
