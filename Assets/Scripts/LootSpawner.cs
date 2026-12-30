using System.Collections.Generic;
using UnityEngine;

public class LootSpawner : MonoBehaviour
{
    [System.Serializable]
    public class LootEntry
    {
        public GameObject prefab;
        [Min(0.01f)] public float weight = 1f;
        public float spawnY = 0.25f;
    }

    [Header("References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private List<LootEntry> lootTable = new List<LootEntry>();

    [Header("Spawn Settings")]
    [SerializeField] private int initialSpawnCount = 6;
    [SerializeField] private int maxActiveItems = 15;
    [SerializeField] private float spawnInterval = 4f;
    [SerializeField] private float arenaHalfExtent = 22f;

    [Header("Overlap Check")]
    [SerializeField] private float clearanceRadius = 0.6f;
    [SerializeField] private int maxAttemptsPerSpawn = 12;
    // Defaults to everything except Layer 2 (Ignore Raycast, where Player lives)
    [SerializeField] private LayerMask obstacleMask = ~(1 << 2);

    private readonly List<GameObject> _activeItems = new List<GameObject>();
    private float _timer;

    private void Start()
    {
        for (int i = 0; i < initialSpawnCount; i++)
            TrySpawnOne();
    }

    private void Update()
    {
        if (playerStats != null && playerStats.IsDead)
            return;

        _timer += Time.deltaTime;
        if (_timer < spawnInterval)
            return;

        _timer = 0f;
        TrySpawnOne();
    }

    private void TrySpawnOne()
    {
        _activeItems.RemoveAll(item => item == null);

        if (_activeItems.Count >= maxActiveItems || lootTable.Count == 0)
            return;

        LootEntry entry = PickWeightedEntry();
        if (entry == null || entry.prefab == null)
            return;

        // Sphere bottom stays at y = 0.05 so it never collides with the flat Ground plane at y = 0
        float checkCenterY = clearanceRadius + 0.05f;

        for (int attempt = 0; attempt < maxAttemptsPerSpawn; attempt++)
        {
            float x = Random.Range(-arenaHalfExtent, arenaHalfExtent);
            float z = Random.Range(-arenaHalfExtent, arenaHalfExtent);
            Vector3 checkPos = new Vector3(x, checkCenterY, z);

            bool blocked = Physics.CheckSphere(
                checkPos,
                clearanceRadius,
                obstacleMask,
                QueryTriggerInteraction.Ignore
            );

            if (blocked)
                continue;

            Vector3 spawnPos = new Vector3(x, entry.spawnY, z);
            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            _activeItems.Add(Instantiate(entry.prefab, spawnPos, rot));
            return;
        }
    }

    private LootEntry PickWeightedEntry()
    {
        float totalWeight = 0f;
        foreach (LootEntry entry in lootTable)
        {
            if (entry != null && entry.prefab != null && entry.weight > 0f)
                totalWeight += entry.weight;
        }

        if (totalWeight <= 0f)
            return null;

        float roll = Random.Range(0f, totalWeight);
        foreach (LootEntry entry in lootTable)
        {
            if (entry == null || entry.prefab == null || entry.weight <= 0f)
                continue;

            roll -= entry.weight;
            if (roll <= 0f)
                return entry;
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        float size = arenaHalfExtent * 2f;
        Gizmos.DrawWireCube(new Vector3(0f, 0.5f, 0f), new Vector3(size, 1f, size));
    }
}
