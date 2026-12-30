using TMPro;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private Light sunLight;
    [SerializeField] private TextMeshProUGUI dayText;

    [Header("Cycle Timing")]
    [SerializeField] private float dayLengthSeconds = 150f; // 2.5 minutes per full day
    [Range(0f, 1f)]
    [SerializeField] private float startTimeOfDay = 0.35f; // 0 = midnight, 0.25 = sunrise, 0.5 = noon, 0.75 = sunset
    [SerializeField] private float sunYaw = -30f;

    [Header("Sun Light")]
    [SerializeField] private Color daySunColor = new Color(1f, 0.96f, 0.88f);
    [SerializeField] private Color duskSunColor = new Color(1f, 0.52f, 0.22f);
    [SerializeField] private Color nightSunColor = new Color(0.45f, 0.55f, 0.85f);
    [SerializeField] private float daySunIntensity = 1.3f;
    [SerializeField] private float nightSunIntensity = 0.14f;

    [Header("Ambient & Fog")]
    [SerializeField] private float dayAmbientIntensity = 1.0f;
    [SerializeField] private float nightAmbientIntensity = 0.25f;
    [SerializeField] private bool enableFog = true;
    [SerializeField] private Color dayFogColor = new Color(0.72f, 0.8f, 0.9f);
    [SerializeField] private Color duskFogColor = new Color(0.55f, 0.38f, 0.35f);
    [SerializeField] private Color nightFogColor = new Color(0.05f, 0.07f, 0.13f);
    [SerializeField] private float dayFogDensity = 0.006f;
    [SerializeField] private float nightFogDensity = 0.025f;

    public int CurrentDay { get; private set; } = 1;
    public float TimeOfDay { get; private set; }
    public bool IsNight => TimeOfDay < 0.25f || TimeOfDay >= 0.75f;

    private void Awake()
    {
        if (sunLight == null)
            sunLight = RenderSettings.sun;

        TimeOfDay = Mathf.Repeat(startTimeOfDay, 1f);

        if (enableFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
        }

        ApplyLighting();
        UpdateDayUI();
    }

    private void Update()
    {
        if (playerStats != null && playerStats.IsDead)
            return;

        if (dayLengthSeconds > 0f)
        {
            TimeOfDay += Time.deltaTime / dayLengthSeconds;
            while (TimeOfDay >= 1f)
            {
                TimeOfDay -= 1f;
                CurrentDay++;
            }
        }

        ApplyLighting();
        UpdateDayUI();
    }

    private void ApplyLighting()
    {
        float sunAngle = (TimeOfDay * 360f) - 90f;
        float sunHeight = Mathf.Sin(sunAngle * Mathf.Deg2Rad);
        float dayFactor = Mathf.Clamp01(Mathf.InverseLerp(-0.15f, 0.35f, sunHeight));
        float horizonFactor = 1f - Mathf.Clamp01(Mathf.Abs(sunHeight) / 0.3f);

        if (sunLight != null)
        {
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, sunYaw, 0f);
            Color baseSun = Color.Lerp(nightSunColor, daySunColor, dayFactor);
            sunLight.color = Color.Lerp(baseSun, duskSunColor, horizonFactor * 0.75f);
            sunLight.intensity = Mathf.Lerp(nightSunIntensity, daySunIntensity, dayFactor);
        }

        RenderSettings.ambientIntensity = Mathf.Lerp(nightAmbientIntensity, dayAmbientIntensity, dayFactor);

        if (enableFog)
        {
            Color baseFog = Color.Lerp(nightFogColor, dayFogColor, dayFactor);
            RenderSettings.fogColor = Color.Lerp(baseFog, duskFogColor, horizonFactor * 0.65f);
            RenderSettings.fogDensity = Mathf.Lerp(nightFogDensity, dayFogDensity, dayFactor);
        }
    }

    private void UpdateDayUI()
    {
        if (dayText != null)
            dayText.text = IsNight ? $"Day {CurrentDay} • Night" : $"Day {CurrentDay}";
    }
}
