
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public enum GameState
    {
        Playing,
        Paused,
        MenuOpen,
        Victory,
        GameOver
    }

    [Header("Sistem Referanslarý")]
    public PlayerMovement player;
    public WaveManager waveManager;

    [Header("UI Baðlantýlarý")]
    public TMP_Text killText;
    public TMP_Text enemyCountText;
    public TMP_Text summaryText;
    public GameObject pausePanel;
    public string mainMenuSceneName = "MainMenu";

    [Header("Performans Ayarý")]
    [Tooltip("Sahnede canlý Enemy sayma aralýðý (saniye)")]
    public float sayimAraligi = 0.2f;

    public int KillCount => killCount;
    public int TotalGoldEarned => totalGoldEarned;
    public GameState CurrentState => currentState;

    private int killCount = 0;
    private int totalGoldEarned = 0;

    private float nextScanTime = 0f;

    private GameState currentState = GameState.Playing;

    private Coroutine hitstopRoutine;

    private bool sahneDegisiyor = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();
    }

    private void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;

        SetState(GameState.Playing);

        UpdateKillUI();
        UpdateEnemyCountUI();
        UpdateSummaryUI();
    }

    private void Update()
    {
        if (sahneDegisiyor)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (currentState == GameState.Playing)
            {
                SetPaused(true);
            }
            else if (currentState == GameState.Paused)
            {
                SetPaused(false);
            }
        }

        if (enemyCountText != null &&
            Time.unscaledTime >= nextScanTime)
        {
            nextScanTime = Time.unscaledTime +
                Mathf.Max(0.05f, sayimAraligi);

            UpdateEnemyCountUI();
        }
    }

    public void AddKill()
    {
        killCount++;

        UpdateKillUI();
        UpdateSummaryUI();
    }

    public void RegisterGoldEarned(int amount)
    {
        if (amount <= 0)
            return;

        totalGoldEarned += amount;

        UpdateSummaryUI();
    }

    public void SetState(GameState newState)
    {
        if (sahneDegisiyor)
            return;

        currentState = newState;

        if (currentState == GameState.GameOver ||
            currentState == GameState.Victory)
        {
            HitstopDurdur();

            if (pausePanel != null)
                pausePanel.SetActive(false);

            Time.timeScale = 0f;
        }

        UpdateSummaryUI();
    }

    public void SetPaused(bool paused)
    {
        if (sahneDegisiyor ||
            currentState == GameState.GameOver ||
            currentState == GameState.Victory)
        {
            return;
        }

        if (paused)
        {
            HitstopDurdur();

            currentState = GameState.Paused;

            if (pausePanel != null)
                pausePanel.SetActive(true);

            Time.timeScale = 0f;
        }
        else
        {
            currentState = GameState.Playing;

            if (pausePanel != null)
                pausePanel.SetActive(false);

            Time.timeScale = 1f;
        }

        UpdateSummaryUI();
    }

    public void TriggerHitstop(
        float duration = 0.03f,
        float slowScale = 0.1f)
    {
        if (sahneDegisiyor ||
            currentState != GameState.Playing ||
            Time.timeScale <= 0.01f)
        {
            return;
        }

        HitstopDurdur();

        hitstopRoutine = StartCoroutine(
            HitstopRoutine(duration, slowScale)
        );
    }

    private IEnumerator HitstopRoutine(
        float duration,
        float slowScale)
    {
        float previousScale = Time.timeScale;

        Time.timeScale = Mathf.Clamp(
            slowScale,
            0.01f,
            1f
        );

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0.01f, duration)
        );

        if (currentState == GameState.Playing &&
            !sahneDegisiyor)
        {
            Time.timeScale = previousScale > 0.01f
                ? previousScale
                : 1f;
        }

        hitstopRoutine = null;
    }

    private void HitstopDurdur()
    {
        if (hitstopRoutine != null)
        {
            StopCoroutine(hitstopRoutine);
            hitstopRoutine = null;
        }
    }

    public string BuildRunSummary()
    {
        int dalga = waveManager != null
            ? waveManager.CurrentWave
            : 1;

        int maxDalga = waveManager != null
            ? waveManager.maxWave
            : 30;

        int seviye = player != null
            ? player.level
            : 1;

        int anlikAltin = player != null
            ? player.currentGold
            : 0;

        return $"Dalga: {dalga}/{maxDalga}  |  " +
               $"Öldürme: {killCount}  |  " +
               $"Seviye: {seviye}  |  " +
               $"Altýn: {anlikAltin}";
    }

    public void UpdateSummaryUI()
    {
        if (summaryText != null)
            summaryText.text = BuildRunSummary();
    }

    private void UpdateKillUI()
    {
        if (killText != null)
        {
            killText.text = killCount.ToString();
        }
    }

    private void UpdateEnemyCountUI()
    {
        if (enemyCountText == null)
            return;

        int canliDusmanSayisi = 0;

        try
        {
            GameObject[] dusmanlar =
                GameObject.FindGameObjectsWithTag("Enemy");

            for (int i = 0; i < dusmanlar.Length; i++)
            {
                GameObject dusman = dusmanlar[i];

                if (dusman != null &&
                    dusman.activeInHierarchy)
                {
                    canliDusmanSayisi++;
                }
            }
        }
        catch (UnityException)
        {
            Debug.LogWarning(
                "GameManager: Enemy etiketi tanýmlanmamýþ."
            );
        }

        enemyCountText.text =
            "Düþman Sayýsý : " + canliDusmanSayisi;
    }

    public void YenidenBasla()
    {
        if (sahneDegisiyor)
            return;

        sahneDegisiyor = true;

        StopAllCoroutines();
        hitstopRoutine = null;

        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    public void AnaMenuyeDon()
    {
        if (sahneDegisiyor)
            return;

        if (string.IsNullOrEmpty(mainMenuSceneName))
        {
            Debug.LogError(
                "GameManager: Ana menü sahne adý boþ!"
            );
            return;
        }

        sahneDegisiyor = true;

        StopAllCoroutines();
        hitstopRoutine = null;

        Time.timeScale = 1f;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1f;
        }
    }
}
