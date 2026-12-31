using System.Collections.Generic;
using UnityEngine;

public class LootSpawner : MonoBehaviour
{
    [Header("Loot")]
    [SerializeField] private GameObject[] lootPrefabs;
    [SerializeField] private int maxActiveLoot = 20;
    [SerializeField] private float spawnInterval = 4f;
    [SerializeField] private float spawnHeightOffset = 0.6f;

    [Header("Spawn Area")]
    [SerializeField] private float arenaHalfExtent = 22f;
    [SerializeField] private float clearanceRadius = 0.6f;
    [SerializeField] private int maxAttempts = 15;

    [Header("Terrain & Water Grounding")]
    [SerializeField] private MeshCollider terrainCollider; // Drag MapGenerator here
    [SerializeField] private LayerMask groundLayer = ~0;   // Used only if Terrain Collider is empty
    [SerializeField] private LayerMask obstacleLayer = ~0; // Ignores the terrain mesh automatically
    [SerializeField] private float rayStartHeight = 60f;
    [SerializeField] private float rayDistance = 120f;
    [Range(0f, 89f)] [SerializeField] private float maxSlopeAngle = 35f;
    [SerializeField] private bool avoidWater = true;
    [SerializeField] private float waterLevel = 1.8f;      // Fallback if GeneratedWater isn't found
    [SerializeField] private float minAboveWater = 0.4f;

    private readonly List<GameObject> _activeLoot = new List<GameObject>();
    private readonly Collider[] _overlapHits = new Collider[16];
    private float _nextSpawnTime;
    private Transform _waterTransform;

    private void Start()
    {
        // Delay the first spawn slightly so GenerateOnStart finishes building the mesh first
        _nextSpawnTime = Time.time + spawnInterval;
    }

    private void Update()
    {
        if (Time.time < _nextSpawnTime)
            return;

        _nextSpawnTime = Time.time + spawnInterval;

        PruneDestroyedLoot();
        if (_activeLoot.Count >= maxActiveLoot)
            return;

        TrySpawnLoot();
    }

    public bool TrySpawnLoot()
    {
        if (lootPrefabs == null || lootPrefabs.Length == 0)
            return false;

        if (!TryFindSpawnPoint(out Vector3 spawnPos))
            return false;

        GameObject prefab = lootPrefabs[Random.Range(0, lootPrefabs.Length)];
        if (prefab == null)
            return false;

        Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * prefab.transform.rotation;
        GameObject spawned = Instantiate(prefab, spawnPos, rot);

        if (spawned.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        _activeLoot.Add(spawned);
        return true;
    }

    private bool TryFindSpawnPoint(out Vector3 spawnPos)
    {
        spawnPos = Vector3.zero;

        float waterY = GetWaterLevel();
        float minNormalY = Mathf.Cos(maxSlopeAngle * Mathf.Deg2Rad);

        float rayTopY = terrainCollider != null
            ? terrainCollider.bounds.max.y + 5f
            : transform.position.y + rayStartHeight;

        float rayLen = terrainCollider != null
            ? terrainCollider.bounds.size.y + 20f
            : rayDistance;

        for (int i = 0; i < maxAttempts; i++)
        {
            float rx = transform.position.x + Random.Range(-arenaHalfExtent, arenaHalfExtent);
            float rz = transform.position.z + Random.Range(-arenaHalfExtent, arenaHalfExtent);

            Ray ray = new Ray(new Vector3(rx, rayTopY, rz), Vector3.down);
            bool hitGround = terrainCollider != null
                ? terrainCollider.Raycast(ray, out RaycastHit hit, rayLen)
                : Physics.Raycast(ray, out hit, rayLen, groundLayer, QueryTriggerInteraction.Ignore);

            if (!hitGround)
                continue;

            if (hit.normal.y < minNormalY)
                continue;

            if (avoidWater && hit.point.y < waterY + minAboveWater)
                continue;

            if (IsBlocked(hit))
                continue;

            spawnPos = hit.point + Vector3.up * spawnHeightOffset;
            return true;
        }

        return false;
    }

    private bool IsBlocked(RaycastHit groundHit)
    {
        if (clearanceRadius <= 0f)
            return false;

        Vector3 checkCenter = groundHit.point + Vector3.up * (clearanceRadius + 0.1f);
        int count = Physics.OverlapSphereNonAlloc(
            checkCenter,
            clearanceRadius,
            _overlapHits,
            obstacleLayer,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider col = _overlapHits[i];
            if (col == null || col == groundHit.collider || col == terrainCollider)
                continue;

            if (_waterTransform != null && col.transform == _waterTransform)
                continue;

            return true;
        }

        return false;
    }

    private float GetWaterLevel()
    {
        if (terrainCollider != null)
        {
            if (_waterTransform == null)
                _waterTransform = terrainCollider.transform.Find("GeneratedWater");

            if (_waterTransform != null && _waterTransform.gameObject.activeInHierarchy)
                return _waterTransform.position.y;
        }

        return waterLevel;
    }

    private void PruneDestroyedLoot()
    {
        for (int i = _activeLoot.Count - 1; i >= 0; i--)
        {
            if (_activeLoot[i] == null)
                _activeLoot.RemoveAt(i);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = transform.position;
        if (terrainCollider != null)
            center.y = terrainCollider.bounds.center.y;

        Gizmos.DrawWireCube(center, new Vector3(arenaHalfExtent * 2f, 0.5f, arenaHalfExtent * 2f));
    }
}
