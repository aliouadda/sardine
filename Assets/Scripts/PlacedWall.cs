using UnityEngine;

public class PlacedWall : MonoBehaviour
{
    [SerializeField] private float distance = 2.5f;
    [SerializeField] private float yawOffset = 0f;

    private void Start()
    {
        var player = FindAnyObjectByType<PlayerStats>().transform;
        Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
        Vector3 pos = player.position + forward * distance;

        transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0f, yawOffset, 0f);

        // Ignore our own colliders while looking for the ground
        var colliders = GetComponentsInChildren<Collider>();
        foreach (var c in colliders) c.enabled = false;

        if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore))
            pos = hit.point;

        foreach (var c in colliders) c.enabled = true;

        transform.position = pos;

        // Sit the bottom of the model on the ground, whatever its pivot
        var rend = GetComponentInChildren<Renderer>();
        if (rend) transform.position += Vector3.up * (pos.y - rend.bounds.min.y);
    }
}