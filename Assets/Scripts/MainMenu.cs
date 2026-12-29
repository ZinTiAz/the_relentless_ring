using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Oyun İçi Paneller")]
    public GameObject pausePanel;
    public GameObject shopPanel;

    [Header("Ayar Yönetimi")]
    public SettingsManager settingsManager;

    [Header("Sahne Ayarları")]
    public string levelName = "Level1";

    [Header("Çıkış Ses Ayarı")]
    [SerializeField] private float quitSoundDelay = 1f;

    private bool quitStarted;

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        // Mağaza açıkken ESC çalışmasın.
        if (shopPanel != null && shopPanel.activeSelf)
            return;

        // Ayarlar açıksa önce ayarları yönet.
        if (settingsManager != null && settingsManager.IsSettingsOpen)
        {
            // Açık kategori varsa yalnızca onu kapat.
            if (settingsManager.IsCategoryOpen)
            {
                settingsManager.CloseCurrentCategory();
                return;
            }

            // Ayarları kapat.
            // SettingsManager nereden açıldığını kendisi yönetir.
            settingsManager.CloseSettings();
            return;
        }

        // Panelin gerçek durumuna göre devam et veya duraklat.
        if (pausePanel != null && pausePanel.activeSelf)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    // ---------------------------------------------------------
    // ANA MENÜ
    // ---------------------------------------------------------

    public void PlayGame()
    {
        SesCal("menu_basla");

        Time.timeScale = 1f;
        SceneManager.LoadScene(levelName);
    }

    public void QuitGame()
    {
        if (quitStarted)
            return;

        quitStarted = true;

        if (AudioManager.Instance != null)
        {
            SesCal("menu_cikis");
            StartCoroutine(CikisSesiniBekle());
        }
        else
        {
            OyundanCik();
        }
    }

    private IEnumerator CikisSesiniBekle()
    {
        yield return new WaitForSecondsRealtime(quitSoundDelay);

        OyundanCik();
    }

    private void OyundanCik()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------------------------------------------------
    // MENÜ SESLERİ
    // ---------------------------------------------------------

    public void PlayMenuClickSound()
    {
        SesCal("menu_tiklama");
    }

    private void SesCal(string clipName, float volume = 1f)
    {
        if (AudioManager.Instance == null)
        {
            Debug.LogWarning(
                "MainMenu: AudioManager bulunamadı. Ses: " + clipName
            );

            return;
        }

        AudioManager.Instance.PlaySFX(clipName, volume);
    }

    // ---------------------------------------------------------
    // DURAKLATMA
    // ---------------------------------------------------------

    public void Pause()
    {
        if (pausePanel == null)
            return;

        if (pausePanel.activeSelf && Time.timeScale <= 0f)
            return;

        pausePanel.SetActive(true);
        Time.timeScale = 0f;

        SesCal("duraklat");
    }

    public void Resume()
    {
        if (settingsManager != null && settingsManager.IsSettingsOpen)
            settingsManager.CloseSettings();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;

        SesCal("devam_et");
    }

    // ---------------------------------------------------------
    // ANA MENÜYE DÖNÜŞ
    // ---------------------------------------------------------

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }
}