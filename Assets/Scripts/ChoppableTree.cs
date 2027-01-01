using System.Collections;
using UnityEngine;

public class ChoppableTree : MonoBehaviour, IHittable
{
    [SerializeField] private AudioClip chopClip;
    [Header("Health")]
    [SerializeField] private float maxHealth = 75f; // 3 hits at 25 axe damage

    [Header("Drops")]
    [SerializeField] private GameObject logPrefab;
    [SerializeField] private int logCount = 3;
    [SerializeField] private float spawnHeight = 0.9f;
    [SerializeField] private float spawnRadius = 0.45f;
    [SerializeField] private float popForce = 2.2f;
    [SerializeField] private float popUpwardForce = 2.5f;

    [Header("Stump (Optional)")]
    [SerializeField] private GameObject stumpPrefab;
    [SerializeField] private float stumpYOffset = -0.04f; // Slightly sunk for slopes

    [Header("Hit Feedback")]
    [SerializeField] private float shakeDuration = 0.14f;
    [SerializeField] private float shakeAngle = 3.5f;

    private float _currentHealth;
    private bool _isFelled;
    private Quaternion _baseLocalRotation;
    private Coroutine _shakeRoutine;

    private void Awake()
    {
        _currentHealth = maxHealth;
        _baseLocalRotation = transform.localRotation;
    }

    public void OnHit(float damage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (_isFelled) return;
        if (chopClip) AudioSource.PlayClipAtPoint(chopClip, hitPoint);

        _currentHealth -= damage;

        if (_shakeRoutine != null)
            StopCoroutine(_shakeRoutine);

        if (_currentHealth <= 0f)
        {
            FellTree();
            return;
        }

        _shakeRoutine = StartCoroutine(ShakeRoutine(hitPoint));
    }

    private IEnumerator ShakeRoutine(Vector3 hitPoint)
    {
        Vector3 away = transform.position - hitPoint;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f)
            away = transform.forward;
        away.Normalize();

        Vector3 tiltAxis = Vector3.Cross(Vector3.up, away).normalized;
        Quaternion baseWorldRot = transform.parent != null
            ? transform.parent.rotation * _baseLocalRotation
            : _baseLocalRotation;

        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, shakeDuration));
            float angle = Mathf.Sin(t * Mathf.PI * 3f) * (1f - t) * shakeAngle;
            transform.rotation = Quaternion.AngleAxis(angle, tiltAxis) * baseWorldRot;
            yield return null;
        }

        transform.localRotation = _baseLocalRotation;
        _shakeRoutine = null;
    }

    private void FellTree()
    {
        _isFelled = true;

        // Disable colliders first so newly spawned logs never launch off the trunk
        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        if (stumpPrefab != null)
        {
            Vector3 stumpPos = transform.position + Vector3.up * stumpYOffset;
            Quaternion stumpRot = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Instantiate(stumpPrefab, stumpPos, stumpRot);

        }

        if (logPrefab != null)
        {
            int count = Mathf.Max(1, logCount);
            for (int i = 0; i < count; i++)
            {
                float angle = (360f / count) * i + Random.Range(-25f, 25f);
                Vector3 radialDir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 spawnPos = transform.position
                                   + Vector3.up * (spawnHeight + i * 0.22f)
                                   + radialDir * spawnRadius;

                Quaternion spawnRot = Quaternion.Euler(
                    Random.Range(0f, 360f),
                    Random.Range(0f, 360f),
                    Random.Range(0f, 360f));

                GameObject log = Instantiate(logPrefab, spawnPos, spawnRot);
                if (log.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.AddForce(radialDir * popForce + Vector3.up * popUpwardForce, ForceMode.Impulse);
                    rb.AddTorque(Random.insideUnitSphere * 2f, ForceMode.Impulse);
                }
            }
        }

        Destroy(gameObject);
    }
}
