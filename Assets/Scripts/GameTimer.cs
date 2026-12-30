using TMPro;
using UnityEngine;

public class GameTimer : MonoBehaviour
{
    private const string BestTimeKey = "Sardine_BestSurvivalTime";

    [Header("References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI runSummaryText;

    public float ElapsedSeconds { get; private set; }
    public float BestSeconds { get; private set; }

    private bool _finalized;

    private void Awake()
    {
        BestSeconds = PlayerPrefs.GetFloat(BestTimeKey, 0f);
        UpdateTimerUI();
    }

    private void Update()
    {
        if (playerStats != null && playerStats.IsDead)
        {
            FinalizeRun();
            return;
        }

        ElapsedSeconds += Time.deltaTime;
        UpdateTimerUI();
    }

    private void FinalizeRun()
    {
        if (_finalized)
            return;

        _finalized = true;
        bool isNewBest = ElapsedSeconds > BestSeconds;
        if (isNewBest)
        {
            BestSeconds = ElapsedSeconds;
            PlayerPrefs.SetFloat(BestTimeKey, BestSeconds);
            PlayerPrefs.Save();
        }

        if (runSummaryText != null)
        {
            string badge = isNewBest ? " (NEW!)" : "";
            runSummaryText.text = $"Survived: {FormatTime(ElapsedSeconds)}\nBest: {FormatTime(BestSeconds)}{badge}";
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
            timerText.text = FormatTime(ElapsedSeconds);
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int hrs = total / 3600;
        int mins = (total % 3600) / 60;
        int secs = total % 60;

        return hrs > 0 ? $"{hrs:00}:{mins:00}:{secs:00}" : $"{mins:00}:{secs:00}";
    }

    [ContextMenu("Reset Best Time")]
    private void ResetBestTime()
    {
        BestSeconds = 0f;
        PlayerPrefs.DeleteKey(BestTimeKey);
        PlayerPrefs.Save();
    }
}