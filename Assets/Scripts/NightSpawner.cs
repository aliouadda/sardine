using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class NightSpawner : MonoBehaviour
{
    [SerializeField] private DayNightCycle dayNight;
    [SerializeField] private Transform player;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private int maxEnemies = 4;
    [SerializeField] private float interval = 8f;
    [SerializeField] private float minDistance = 25f;
    [SerializeField] private float maxDistance = 40f;

    private readonly List<GameObject> _spawned = new();
    private float _timer;

    private void Update()
    {
        _spawned.RemoveAll(e => e == null);

        if (!dayNight.IsNight)
        {
            foreach (var e in _spawned) Destroy(e);
            _spawned.Clear();
            _timer = 0f;
            return;
        }

        _timer += Time.deltaTime;
        if (_timer < interval || _spawned.Count >= maxEnemies) return;
        _timer = 0f;

        Vector2 dir = Random.insideUnitCircle.normalized;
        float dist = Random.Range(minDistance, maxDistance);
        Vector3 point = player.position + new Vector3(dir.x, 0f, dir.y) * dist;

        // 1.8 is your water level: don't spawn underwater
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, 10f, NavMesh.AllAreas) && hit.position.y > 2f)
            _spawned.Add(Instantiate(enemyPrefab, hit.position, Quaternion.identity));
    }
}