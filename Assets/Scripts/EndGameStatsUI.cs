
using TMPro;
using UnityEngine;

public class EndGameStatsUI : MonoBehaviour
{
    [Header("Oyun Sonu Ýstatistikleri")]
    public TMP_Text ulasilanDalgaValue;
    public TMP_Text oldurulenDusmanValue;
    public TMP_Text toplananKanValue;

    private void OnEnable()
    {
        IstatistikleriGuncelle();
    }

    public void IstatistikleriGuncelle()
    {
        GameManager gameManager = GameManager.Instance;

        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();

        WaveManager waveManager = gameManager != null
            ? gameManager.waveManager
            : null;

        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        int dalga = waveManager != null
            ? waveManager.CurrentWave
            : 1;

        int oldurme = gameManager != null
            ? gameManager.KillCount
            : 0;

        int kan = gameManager != null
            ? gameManager.TotalGoldEarned
            : 0;

        if (ulasilanDalgaValue != null)
            ulasilanDalgaValue.text = dalga.ToString("00");

        if (oldurulenDusmanValue != null)
            oldurulenDusmanValue.text = oldurme.ToString();

        if (toplananKanValue != null)
            toplananKanValue.text = kan.ToString();
    }
}
