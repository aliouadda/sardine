using System.Collections.Generic;
using UnityEngine;

public class Campfire : MonoBehaviour
{
    [SerializeField] private float safeRadius = 8f;

    private static readonly List<Campfire> Fires = new();

    private void OnEnable() => Fires.Add(this);
    private void OnDisable() => Fires.Remove(this);

    private void Start()
    {
        // Snap to the ground (keep colliders off the campfire)
        if (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down,
                out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore))
            transform.position = hit.point;
        var lamp = new GameObject("FireLight").AddComponent<Light>();
        lamp.transform.SetParent(transform, false);
        lamp.transform.position = transform.position + Vector3.up * 1.2f;
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.55f, 0.2f);
        lamp.range = 14f;
        lamp.intensity = 30f;
        Debug.Log($"Campfire light created at {lamp.transform.position}");
    }

    public static bool Protects(Vector3 position)
    {
        foreach (var fire in Fires)
            if (Vector3.Distance(fire.transform.position, position) <= fire.safeRadius)
                return true;
        return false;
    }
}