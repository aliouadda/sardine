using UnityEngine;
using UnityEngine.InputSystem;

public class BoomerangThrower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoomerangProjectile boomerangPrefab;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private Transform catchTarget; // Optional hand/pivot transform; defaults to camera
    [SerializeField] private GameObject heldVisual; // Optional held boomerang mesh hidden while in flight
    [SerializeField] private Transform ownerRoot;   // Defaults to transform.root

    [Header("Input")]
    [SerializeField] private bool useRightClick = true;
    [SerializeField] private Key alternateThrowKey = Key.Q;
    [SerializeField] private bool requireLockedCursor = true;

    [Header("Throw Settings")]
    [SerializeField] private float damage = 30f;
    [SerializeField] private float maxDistance = 14f;
    [SerializeField] private float outboundSpeed = 18f;
    [SerializeField] private float returnSpeed = 21f;
    [SerializeField] private float curveWidth = 2.6f;
    [SerializeField] private float arcHeight = 0.6f;
    [SerializeField] private float spawnForwardOffset = 0.55f;
    [SerializeField] private float hitRadius = 0.35f;
    [SerializeField] private float catchRadius = 0.85f;
    [SerializeField] private float catchCooldown = 0.2f;

    [Header("Collision")]
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private bool bounceOffWalls = true;
    [SerializeField] private bool bounceOffHittables = false;

    public bool IsInFlight => _activeBoomerang != null;

    private BoomerangProjectile _activeBoomerang;
    private float _nextThrowTime;
    private bool _heldHidden;

    private void Awake()
    {
        if (aimCamera == null)
            aimCamera = Camera.main;

        if (ownerRoot == null)
            ownerRoot = transform.root;
    }

    private void Update()
    {
        // Safety restore if the projectile is ever destroyed externally
        if (_heldHidden && _activeBoomerang == null)
            RestoreHeldVisual();

        if (boomerangPrefab == null || IsInFlight || Time.time < _nextThrowTime)
            return;

        if (requireLockedCursor && Cursor.lockState != CursorLockMode.Locked)
            return;

        if (WasThrowPressed())
            Throw();
    }

    private bool WasThrowPressed()
    {
        bool pressed = false;

        if (useRightClick && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            pressed = true;

        if (alternateThrowKey != Key.None && Keyboard.current != null && Keyboard.current[alternateThrowKey].wasPressedThisFrame)
            pressed = true;

        return pressed;
    }

    private void Throw()
    {
        if (aimCamera == null)
        {
            aimCamera = Camera.main;
            if (aimCamera == null) return;
        }

        Transform camT = aimCamera.transform;
        Vector3 aimDir = camT.forward.normalized;
        Vector3 spawnPos = camT.position + aimDir * spawnForwardOffset;

        Vector3 sideDir = Vector3.Cross(Vector3.up, aimDir);
        if (sideDir.sqrMagnitude < 0.001f)
            sideDir = camT.right;
        sideDir.Normalize();

        _activeBoomerang = Instantiate(boomerangPrefab, spawnPos, Quaternion.LookRotation(aimDir, Vector3.up));

        if (heldVisual != null)
        {
            heldVisual.SetActive(false);
            _heldHidden = true;
        }

        _activeBoomerang.Launch(new BoomerangProjectile.LaunchSettings
        {
            OwnerRoot = ownerRoot,
            CatchTarget = catchTarget != null ? catchTarget : camT,
            StartPosition = spawnPos,
            AimDirection = aimDir,
            SideDirection = sideDir,
            Damage = damage,
            MaxDistance = maxDistance,
            OutboundSpeed = outboundSpeed,
            ReturnSpeed = returnSpeed,
            CurveWidth = curveWidth,
            ArcHeight = arcHeight,
            HitRadius = hitRadius,
            CatchRadius = catchRadius,
            HitLayers = hitLayers,
            BounceOffWalls = bounceOffWalls,
            BounceOffHittables = bounceOffHittables,
            OnCaught = HandleCaught
        });
    }

    private void HandleCaught()
    {
        _activeBoomerang = null;
        _nextThrowTime = Time.time + catchCooldown;
        RestoreHeldVisual();
    }

    private void RestoreHeldVisual()
    {
        if (heldVisual != null)
            heldVisual.SetActive(true);
        _heldHidden = false;
    }

    private void OnDisable()
    {
        if (_activeBoomerang != null)
        {
            Destroy(_activeBoomerang.gameObject);
            _activeBoomerang = null;
        }
        RestoreHeldVisual();
    }
}
