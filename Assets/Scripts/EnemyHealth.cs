using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;


public class EnemyHealth : MonoBehaviour, IHittable
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f; // 4 hits at 25 axe damage

    [Header("Hit Feedback")]
    [SerializeField] private Color hitFlashColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private float hitFlashDuration = 0.12f;
    [SerializeField] private float knockbackDistance = 0.25f;

    [Header("Death")]
    [SerializeField] private MonoBehaviour[] disableOnDeath; // Drag EnemyAI here
    [SerializeField] private float destroyDelay = 0.25f;
    [SerializeField] private GameObject dropPrefab;
    [SerializeField] private int dropCount = 1;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    public event Action<float, float> OnDamaged;
    public event Action OnDied;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Renderer[] _renderers;
    private MaterialPropertyBlock _propBlock;
    private NavMeshAgent _agent;
    private Coroutine _flashRoutine;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        _renderers = GetComponentsInChildren<Renderer>(true);
        _propBlock = new MaterialPropertyBlock();
        _agent = GetComponent<NavMeshAgent>();
    }

    public void OnHit(float damage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (IsDead) return;

        ApplyKnockback(hitPoint, hitNormal);
        TakeDamage(damage);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        OnDamaged?.Invoke(CurrentHealth, maxHealth);

        if (destroyDelay > 0f || CurrentHealth > 0f)
        {
            if (_flashRoutine != null)
                StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        if (CurrentHealth <= 0f)
            Die();
    }

    private void ApplyKnockback(Vector3 hitPoint, Vector3 hitNormal)
    {
        if (knockbackDistance <= 0f) return;

        Vector3 push = transform.position - hitPoint;
        push.y = 0f;
        if (push.sqrMagnitude < 0.0001f)
        {
            push = -hitNormal;
            push.y = 0f;
        }
        if (push.sqrMagnitude < 0.0001f) return;
        push.Normalize();

        if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            _agent.Move(push * knockbackDistance);
        else if (TryGetComponent<Rigidbody>(out var rb) && !rb.isKinematic)
            rb.AddForce(push * (knockbackDistance * 12f), ForceMode.Impulse);
        else
            transform.position += push * knockbackDistance;
    }

    private IEnumerator FlashRoutine()
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer r = _renderers[i];
            if (r == null || r is ParticleSystemRenderer || r.sharedMaterial == null) continue;

            _propBlock.Clear();
            if (r.sharedMaterial.HasProperty(BaseColorId))
                _propBlock.SetColor(BaseColorId, hitFlashColor);
            else if (r.sharedMaterial.HasProperty(ColorId))
                _propBlock.SetColor(ColorId, hitFlashColor);

            r.SetPropertyBlock(_propBlock);
        }

        yield return new WaitForSeconds(hitFlashDuration);

        // Clearing the block restores original colors and SRP Batcher support
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
                _renderers[i].SetPropertyBlock(null);
        }
        _flashRoutine = null;
    }

    private void Die()
    {
        IsDead = true;

        if (disableOnDeath != null)
        {
            for (int i = 0; i < disableOnDeath.Length; i++)
            {
                if (disableOnDeath[i] != null)
                    disableOnDeath[i].enabled = false;
            }
        }

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.enabled = false;
        }

        if (TryGetComponent<Rigidbody>(out var rb) && !rb.isKinematic)
            rb.linearVelocity = Vector3.zero;

        if (dropPrefab != null)
        {
            for (int i = 0; i < Mathf.Max(1, dropCount); i++)
            {
                Vector3 offset = new Vector3(Random.Range(-0.25f, 0.25f), 0.5f, Random.Range(-0.25f, 0.25f));
                Instantiate(dropPrefab, transform.position + offset, Quaternion.identity);
            }
        }

        OnDied?.Invoke();
        Destroy(gameObject, destroyDelay);
    }
}
