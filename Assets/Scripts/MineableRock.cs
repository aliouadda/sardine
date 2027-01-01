using UnityEngine;

public class MineableRock : MonoBehaviour, IHittable
{
    [SerializeField] private float health = 100f;
    [SerializeField] private GameObject stonePrefab;
    [SerializeField] private int stoneCount = 3;
    [SerializeField] private AudioClip hitClip;

    private bool _broken;

    public void OnHit(float damage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (_broken) return;
        if (hitClip) AudioSource.PlayClipAtPoint(hitClip, hitPoint);

        health -= damage;
        if (health > 0f) return;

        _broken = true;
        for (int i = 0; i < stoneCount; i++)
        {
            Vector3 offset = Random.insideUnitSphere * 0.4f;
            offset.y = 0.8f;
            Instantiate(stonePrefab, transform.position + offset, Random.rotation);
        }
        Destroy(gameObject);
    }
}