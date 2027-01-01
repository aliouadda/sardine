using UnityEngine;

public class PlayerFeedback : MonoBehaviour
{
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip stepClip;

    private PlayerStats _stats;
    private CharacterController _controller;
    private AudioSource _audio;
    private float _lastHealth, _flash, _stepTimer;

    private void Start()
    {
        _stats = GetComponent<PlayerStats>();
        _controller = GetComponent<CharacterController>();
        _audio = gameObject.AddComponent<AudioSource>();
        _lastHealth = _stats.Health;
    }

    private void Update()
    {
        // A sudden drop is a hit; hunger and thirst drain too slowly to count
        if (_lastHealth - _stats.Health > 1f)
        {
            _flash = 0.5f;
            if (hurtClip) _audio.PlayOneShot(hurtClip);
        }
        _lastHealth = _stats.Health;
        _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime);

        Vector3 v = _controller.velocity;
        float speed = new Vector2(v.x, v.z).magnitude;
        if (_stats.IsDead || !_controller.isGrounded || speed < 1f) return;

        _stepTimer -= Time.deltaTime;
        if (_stepTimer <= 0f)
        {
            if (stepClip) _audio.PlayOneShot(stepClip, 0.4f);
            _stepTimer = 2.2f / speed; // faster steps when sprinting
        }
    }

    private void OnGUI()
    {
        if (_flash <= 0f) return;
        GUI.color = new Color(1f, 0f, 0f, _flash);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}