using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class SettingsManager : MonoBehaviour
{
    [Header("Paneller")]
    public GameObject mainMenuPanel;
    public GameObject pausePanel;
    public GameObject settingsPanel;

    [Header("Görüntü Ayarlarý")]
    public TMP_Dropdown screenModeDropdown;
    public Button screenModeLeftButton;
    public Button screenModeRightButton;
    public TMP_Dropdown resolutionDropdown;
    public Toggle vsyncToggle;
    public Toggle damageNumbersToggle;

    [Header("FPS Ayarlarý")]
    public Button fpsLeftButton;
    public Button fpsRightButton;
    public TMP_Text fpsValueText;

    [Header("Ses Ayarlarý")]
    public AudioMixer gameAudioMixer;
    public Slider masterVolumeSlider;
    public Slider musicVolumeSlider;
    public Slider sfxVolumeSlider;

    [Header("Ses Yüzde Yazýlarý")]
    public TMP_Text masterVolumeText;
    public TMP_Text musicVolumeText;
    public TMP_Text sfxVolumeText;

    [Header("Kontrol Ayarlarý")]
    public Slider sensitivitySlider;

    [Header("Oyun Ayarlarý")]
    public Toggle screenShakeToggle;
    public Toggle autoPauseToggle;

    [Header("Kategori Sistemi")]
    public Image categoryImage;
    public Button categoryButton;
    public Button leftArrowButton;
    public Button rightArrowButton;
    public Sprite[] categorySprites;
    public GameObject[] categoryPanels;

    [Header("Göz Animasyonu")]
    public Animator eyeAnimator;
    public string blinkTrigger = "Blink";
    public float blinkSwapDelay = 0.22f;
    public float blinkTotalDuration = 0.50f;

    [Header("Ses Efektleri")]
    [SerializeField] private float settingsSoundVolume = 0.8f;
    [SerializeField] private float sliderSoundVolume = 0.4f;
    [SerializeField] private float sliderSoundInterval = 0.08f;

    [Header("Varsayýlan Ayarlar")]
    public float varsayilanHassasiyet = 1f;

    public static float mouseSensitivity = 1f;
    public static bool HasarSayilariAcik { get; private set; } = true;
    public static bool EkranSarsintisiAcik { get; private set; } = true;
    public static bool OtomatikDuraklatmaAcik { get; private set; } = true;

    private const string SCREEN_MODE_KEY = "Settings_ScreenMode";
    private const string RESOLUTION_WIDTH_KEY = "Settings_ResolutionWidth";
    private const string RESOLUTION_HEIGHT_KEY = "Settings_ResolutionHeight";
    private const string VSYNC_KEY = "Settings_VSync";
    private const string DAMAGE_NUMBERS_KEY = "Settings_DamageNumbers";
    private const string SCREEN_SHAKE_KEY = "Settings_ScreenShake";
    private const string AUTO_PAUSE_KEY = "Settings_AutoPause";
    private const string FPS_KEY = "Settings_FPS";

    private const string MASTER_VOLUME_KEY = "Settings_MasterVolume";
    private const string MUSIC_VOLUME_KEY = "Settings_MusicVolume";
    private const string SFX_VOLUME_KEY = "Settings_SFXVolume";
    private const string SENSITIVITY_KEY = "Settings_Sensitivity";

    private const string MASTER_PARAMETER = "MasterVolume";
    private const string MUSIC_PARAMETER = "MusicVolume";
    private const string SFX_PARAMETER = "SFXVolume";

    private readonly int[] fpsOptions = { 30, 60, 120, 144, -1 };

    private readonly List<Resolution> availableResolutions =
        new List<Resolution>();

    private readonly string[] screenModeNames =
    {
        "TAM EKRAN",
        "KENARLIKSIZ",
        "PENCERELÝ"
    };

    private bool ayarlarPauseEkranindanAcildi;
    private bool ayarlarMagazadanAcildi;

    private int currentCategoryIndex;

    private bool isCategoryTransitioning;
    private Coroutine categoryTransitionRoutine;

    private bool otomatikDuraklatildi;
    private float oncekiTimeScale = 1f;

    private float lastSliderSoundTime = -999f;
    private bool varsayilanlaraDonuluyor;

    private MainMenu mainMenuController;

    public bool IsSettingsOpen
    {
        get
        {
            return settingsPanel != null && settingsPanel.activeSelf;
        }
    }

    public bool IsCategoryOpen
    {
        get
        {
            if (categoryPanels == null)
                return false;

            foreach (GameObject panel in categoryPanels)
            {
                if (panel != null && panel.activeSelf)
                    return true;
            }

            return false;
        }
    }

    private void Start()
    {
        mainMenuController = FindFirstObjectByType<MainMenu>();

        // Göz animasyonu oyun duraklatýlsa bile çalýþabilsin.
        if (eyeAnimator != null)
        {
            eyeAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            eyeAnimator.gameObject.SetActive(false);
        }

        EkranModuSecenekleriniAyarla();
        CozunurlukleriYukle();
        AyarlariYukle();
        UIEventleriniBagla();

        KategoriyiGoster();
        TumKategoriPanelleriniKapat();
    }

    private void Update()
    {
        if (!IsSettingsOpen)
            return;

        // MainMenu zaten ESC iþlemini yönetiyorsa çift iþlem yapma.
        // Maðaza açýkken ise ESC kontrolünü bu script üstlenir.
        if (!ayarlarMagazadanAcildi && mainMenuController != null)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsCategoryOpen)
            {
                CloseCurrentCategory();
                return;
            }

            CloseSettings();
        }
    }

    private void OnDestroy()
    {
        if (screenModeDropdown != null)
            screenModeDropdown.onValueChanged.RemoveListener(SetScreenMode);

        if (screenModeLeftButton != null)
            screenModeLeftButton.onClick.RemoveListener(OncekiEkranModu);

        if (screenModeRightButton != null)
            screenModeRightButton.onClick.RemoveListener(SonrakiEkranModu);

        if (fpsLeftButton != null)
            fpsLeftButton.onClick.RemoveListener(OncekiFPS);

        if (fpsRightButton != null)
            fpsRightButton.onClick.RemoveListener(SonrakiFPS);

        if (resolutionDropdown != null)
            resolutionDropdown.onValueChanged.RemoveListener(SetResolution);

        if (vsyncToggle != null)
            vsyncToggle.onValueChanged.RemoveListener(SetVSync);

        if (damageNumbersToggle != null)
            damageNumbersToggle.onValueChanged.RemoveListener(SetDamageNumbers);

        if (screenShakeToggle != null)
            screenShakeToggle.onValueChanged.RemoveListener(SetScreenShake);

        if (autoPauseToggle != null)
            autoPauseToggle.onValueChanged.RemoveListener(SetAutoPause);

        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.RemoveListener(SetMasterVolume);

        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(SetMusicVolume);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(SetSFXVolume);

        if (sensitivitySlider != null)
            sensitivitySlider.onValueChanged.RemoveListener(SetSensitivity);

        if (leftArrowButton != null)
            leftArrowButton.onClick.RemoveListener(PreviousCategory);

        if (rightArrowButton != null)
            rightArrowButton.onClick.RemoveListener(NextCategory);

        if (categoryButton != null)
            categoryButton.onClick.RemoveListener(OpenCurrentCategory);
    }

    // ---------------------------------------------------------
    // SES SÝSTEMÝ
    // ---------------------------------------------------------

    private void SesCal(string clipName, float volume = -1f)
    {
        if (AudioManager.Instance == null)
            return;

        if (volume < 0f)
            volume = settingsSoundVolume;

        AudioManager.Instance.PlaySFX(clipName, volume);
    }

    private void SliderTikSesiCal()
    {
        if (varsayilanlaraDonuluyor)
            return;

        if (Time.unscaledTime - lastSliderSoundTime < sliderSoundInterval)
            return;

        lastSliderSoundTime = Time.unscaledTime;

        SesCal("slider_tik", sliderSoundVolume);
    }

    private void SecenekDegistirmeSesiCal()
    {
        if (!varsayilanlaraDonuluyor)
            SesCal("secenek_degistir", 0.55f);
    }

    private void OnaySesiCal(bool acik)
    {
        if (varsayilanlaraDonuluyor)
            return;

        SesCal(
            acik ? "onay_isaretle" : "onay_kaldir",
            0.55f
        );
    }

    // ---------------------------------------------------------
    // EKRAN VE ÇÖZÜNÜRLÜK
    // ---------------------------------------------------------

    private void EkranModuSecenekleriniAyarla()
    {
        if (screenModeDropdown == null)
            return;

        screenModeDropdown.ClearOptions();

        screenModeDropdown.AddOptions(
            new List<string>(screenModeNames)
        );

        screenModeDropdown.interactable = false;
    }

    private void CozunurlukleriYukle()
    {
        if (resolutionDropdown == null)
            return;

        availableResolutions.Clear();
        resolutionDropdown.ClearOptions();

        List<string> options = new List<string>();

        foreach (Resolution resolution in Screen.resolutions)
        {
            bool alreadyExists = false;

            foreach (Resolution existing in availableResolutions)
            {
                if (existing.width == resolution.width &&
                    existing.height == resolution.height)
                {
                    alreadyExists = true;
                    break;
                }
            }

            if (!alreadyExists)
            {
                availableResolutions.Add(resolution);

                options.Add(
                    resolution.width + " x " + resolution.height
                );
            }
        }

        if (availableResolutions.Count == 0)
        {
            availableResolutions.Add(Screen.currentResolution);

            options.Add(
                Screen.currentResolution.width + " x " +
                Screen.currentResolution.height
            );
        }

        resolutionDropdown.AddOptions(options);
    }

    private void AyarlariYukle()
    {
        int screenMode = PlayerPrefs.GetInt(SCREEN_MODE_KEY, 1);
        int savedFPS = PlayerPrefs.GetInt(FPS_KEY, 60);

        bool vsync = PlayerPrefs.GetInt(VSYNC_KEY, 1) == 1;
        bool damageNumbers = PlayerPrefs.GetInt(DAMAGE_NUMBERS_KEY, 1) == 1;
        bool screenShake = PlayerPrefs.GetInt(SCREEN_SHAKE_KEY, 1) == 1;
        bool autoPause = PlayerPrefs.GetInt(AUTO_PAUSE_KEY, 1) == 1;

        int savedWidth = PlayerPrefs.GetInt(
            RESOLUTION_WIDTH_KEY,
            Screen.currentResolution.width
        );

        int savedHeight = PlayerPrefs.GetInt(
            RESOLUTION_HEIGHT_KEY,
            Screen.currentResolution.height
        );

        float masterVolume = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);
        float musicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
        float sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);

        float sensitivity = PlayerPrefs.GetFloat(
            SENSITIVITY_KEY,
            varsayilanHassasiyet
        );

        screenMode = Mathf.Clamp(screenMode, 0, 2);

        if (screenModeDropdown != null)
            EkranModunuGoster(screenMode);

        if (vsyncToggle != null)
            vsyncToggle.SetIsOnWithoutNotify(vsync);

        if (damageNumbersToggle != null)
            damageNumbersToggle.SetIsOnWithoutNotify(damageNumbers);

        if (screenShakeToggle != null)
            screenShakeToggle.SetIsOnWithoutNotify(screenShake);

        if (autoPauseToggle != null)
            autoPauseToggle.SetIsOnWithoutNotify(autoPause);

        if (masterVolumeSlider != null)
            masterVolumeSlider.SetValueWithoutNotify(masterVolume);

        if (musicVolumeSlider != null)
            musicVolumeSlider.SetValueWithoutNotify(musicVolume);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.SetValueWithoutNotify(sfxVolume);

        if (sensitivitySlider != null)
            sensitivitySlider.SetValueWithoutNotify(sensitivity);

        int resolutionIndex = 0;

        for (int i = 0; i < availableResolutions.Count; i++)
        {
            if (availableResolutions[i].width == savedWidth &&
                availableResolutions[i].height == savedHeight)
            {
                resolutionIndex = i;
                break;
            }
        }

        if (resolutionDropdown != null)
            resolutionDropdown.SetValueWithoutNotify(resolutionIndex);

        ApplyScreenSettings(screenMode, resolutionIndex);

        QualitySettings.vSyncCount = vsync ? 1 : 0;

        HasarSayilariAcik = damageNumbers;
        EkranSarsintisiAcik = screenShake;
        OtomatikDuraklatmaAcik = autoPause;

        mouseSensitivity = sensitivity;

        SesMixerDegeriniAyarla(MASTER_PARAMETER, masterVolume);
        SesMixerDegeriniAyarla(MUSIC_PARAMETER, musicVolume);
        SesMixerDegeriniAyarla(SFX_PARAMETER, sfxVolume);

        FPSDegeriniAyarla(savedFPS, false);

        SesYuzdeleriniGuncelle();
    }

    private void UIEventleriniBagla()
    {
        if (screenModeDropdown != null)
            screenModeDropdown.onValueChanged.AddListener(SetScreenMode);

        if (screenModeLeftButton != null)
            screenModeLeftButton.onClick.AddListener(OncekiEkranModu);

        if (screenModeRightButton != null)
            screenModeRightButton.onClick.AddListener(SonrakiEkranModu);

        if (fpsLeftButton != null)
            fpsLeftButton.onClick.AddListener(OncekiFPS);

        if (fpsRightButton != null)
            fpsRightButton.onClick.AddListener(SonrakiFPS);

        if (resolutionDropdown != null)
            resolutionDropdown.onValueChanged.AddListener(SetResolution);

        if (vsyncToggle != null)
            vsyncToggle.onValueChanged.AddListener(SetVSync);

        if (damageNumbersToggle != null)
            damageNumbersToggle.onValueChanged.AddListener(SetDamageNumbers);

        if (screenShakeToggle != null)
            screenShakeToggle.onValueChanged.AddListener(SetScreenShake);

        if (autoPauseToggle != null)
            autoPauseToggle.onValueChanged.AddListener(SetAutoPause);

        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);

        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);

        if (sensitivitySlider != null)
            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);

        if (leftArrowButton != null)
            leftArrowButton.onClick.AddListener(PreviousCategory);

        if (rightArrowButton != null)
            rightArrowButton.onClick.AddListener(NextCategory);

        if (categoryButton != null)
            categoryButton.onClick.AddListener(OpenCurrentCategory);
    }

    // ---------------------------------------------------------
    // EKRAN MODU
    // ---------------------------------------------------------

    private void EkranModunuGoster(int index)
    {
        if (screenModeDropdown == null)
            return;

        index = Mathf.Clamp(index, 0, 2);

        screenModeDropdown.SetValueWithoutNotify(index);
        screenModeDropdown.RefreshShownValue();
    }

    public void OncekiEkranModu()
    {
        int currentMode = PlayerPrefs.GetInt(SCREEN_MODE_KEY, 1);
        int newMode = (currentMode - 1 + 3) % 3;

        SetScreenMode(newMode);
    }

    public void SonrakiEkranModu()
    {
        int currentMode = PlayerPrefs.GetInt(SCREEN_MODE_KEY, 1);
        int newMode = (currentMode + 1) % 3;

        SetScreenMode(newMode);
    }

    // ---------------------------------------------------------
    // FPS
    // ---------------------------------------------------------

    private void FPSDegeriniGoster(int fps)
    {
        if (fpsValueText == null)
            return;

        fpsValueText.text = fps == -1
            ? "SINIRSIZ"
            : fps + " FPS";
    }

    private void FPSDegeriniAyarla(int fps, bool kaydet)
    {
        bool gecerliDeger = false;

        foreach (int option in fpsOptions)
        {
            if (option == fps)
            {
                gecerliDeger = true;
                break;
            }
        }

        if (!gecerliDeger)
            fps = 60;

        Application.targetFrameRate = fps;
        FPSDegeriniGoster(fps);

        if (kaydet)
        {
            PlayerPrefs.SetInt(FPS_KEY, fps);
            PlayerPrefs.Save();
        }
    }

    public void OncekiFPS()
    {
        int currentFPS = PlayerPrefs.GetInt(FPS_KEY, 60);
        int currentIndex = System.Array.IndexOf(fpsOptions, currentFPS);

        if (currentIndex < 0)
            currentIndex = 1;

        currentIndex--;

        if (currentIndex < 0)
            currentIndex = fpsOptions.Length - 1;

        int newFPS = fpsOptions[currentIndex];

        if (newFPS != currentFPS)
            SecenekDegistirmeSesiCal();

        FPSDegeriniAyarla(newFPS, true);
    }

    public void SonrakiFPS()
    {
        int currentFPS = PlayerPrefs.GetInt(FPS_KEY, 60);
        int currentIndex = System.Array.IndexOf(fpsOptions, currentFPS);

        if (currentIndex < 0)
            currentIndex = 1;

        currentIndex++;

        if (currentIndex >= fpsOptions.Length)
            currentIndex = 0;

        int newFPS = fpsOptions[currentIndex];

        if (newFPS != currentFPS)
            SecenekDegistirmeSesiCal();

        FPSDegeriniAyarla(newFPS, true);
    }

    // ---------------------------------------------------------
    // SES YÜZDELERÝ
    // ---------------------------------------------------------

    private void SesYuzdesiniGoster(TMP_Text text, Slider slider)
    {
        if (text == null || slider == null)
            return;

        float oran = Mathf.InverseLerp(
            slider.minValue,
            slider.maxValue,
            slider.value
        );

        int yuzde = Mathf.RoundToInt(oran * 100f);
        text.text = yuzde + "%";
    }

    private void SesYuzdeleriniGuncelle()
    {
        SesYuzdesiniGoster(masterVolumeText, masterVolumeSlider);
        SesYuzdesiniGoster(musicVolumeText, musicVolumeSlider);
        SesYuzdesiniGoster(sfxVolumeText, sfxVolumeSlider);
    }

    // ---------------------------------------------------------
    // GÖRÜNTÜ UYGULAMA
    // ---------------------------------------------------------

    private void ApplyScreenSettings(int modeIndex, int resolutionIndex)
    {
        if (availableResolutions.Count == 0)
            return;

        resolutionIndex = Mathf.Clamp(
            resolutionIndex,
            0,
            availableResolutions.Count - 1
        );

        FullScreenMode mode;

        switch (modeIndex)
        {
            case 0:
                mode = FullScreenMode.ExclusiveFullScreen;
                break;

            case 1:
                mode = FullScreenMode.FullScreenWindow;
                break;

            default:
                mode = FullScreenMode.Windowed;
                break;
        }

        Resolution resolution = availableResolutions[resolutionIndex];

        Screen.SetResolution(
            resolution.width,
            resolution.height,
            mode
        );
    }

    public void SetScreenMode(int value)
    {
        value = Mathf.Clamp(value, 0, 2);

        int previousMode = PlayerPrefs.GetInt(SCREEN_MODE_KEY, 1);

        if (previousMode != value)
            SecenekDegistirmeSesiCal();

        int resolutionIndex = resolutionDropdown != null
            ? resolutionDropdown.value
            : 0;

        EkranModunuGoster(value);
        ApplyScreenSettings(value, resolutionIndex);

        PlayerPrefs.SetInt(SCREEN_MODE_KEY, value);
        PlayerPrefs.Save();
    }

    public void SetResolution(int value)
    {
        if (value < 0 || value >= availableResolutions.Count)
        {
            SesCal("gecersiz_islem", 0.7f);
            return;
        }

        Resolution resolution = availableResolutions[value];

        int previousWidth = PlayerPrefs.GetInt(
            RESOLUTION_WIDTH_KEY,
            Screen.currentResolution.width
        );

        int previousHeight = PlayerPrefs.GetInt(
            RESOLUTION_HEIGHT_KEY,
            Screen.currentResolution.height
        );

        if (previousWidth != resolution.width ||
            previousHeight != resolution.height)
        {
            SecenekDegistirmeSesiCal();
        }

        int modeIndex = PlayerPrefs.GetInt(SCREEN_MODE_KEY, 1);

        ApplyScreenSettings(modeIndex, value);

        PlayerPrefs.SetInt(RESOLUTION_WIDTH_KEY, resolution.width);
        PlayerPrefs.SetInt(RESOLUTION_HEIGHT_KEY, resolution.height);
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------
    // ONAY KUTULARI
    // ---------------------------------------------------------

    public void SetVSync(bool value)
    {
        bool previousValue = PlayerPrefs.GetInt(VSYNC_KEY, 1) == 1;

        if (previousValue != value)
            OnaySesiCal(value);

        QualitySettings.vSyncCount = value ? 1 : 0;

        PlayerPrefs.SetInt(VSYNC_KEY, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetDamageNumbers(bool value)
    {
        bool previousValue =
            PlayerPrefs.GetInt(DAMAGE_NUMBERS_KEY, 1) == 1;

        if (previousValue != value)
            OnaySesiCal(value);

        HasarSayilariAcik = value;

        PlayerPrefs.SetInt(DAMAGE_NUMBERS_KEY, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetScreenShake(bool value)
    {
        bool previousValue =
            PlayerPrefs.GetInt(SCREEN_SHAKE_KEY, 1) == 1;

        if (previousValue != value)
            OnaySesiCal(value);

        EkranSarsintisiAcik = value;

        PlayerPrefs.SetInt(SCREEN_SHAKE_KEY, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetAutoPause(bool value)
    {
        bool previousValue =
            PlayerPrefs.GetInt(AUTO_PAUSE_KEY, 1) == 1;

        if (previousValue != value)
            OnaySesiCal(value);

        OtomatikDuraklatmaAcik = value;

        PlayerPrefs.SetInt(AUTO_PAUSE_KEY, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------
    // AUDIO MIXER
    // ---------------------------------------------------------

    private void SesMixerDegeriniAyarla(
        string parameter,
        float value)
    {
        if (gameAudioMixer == null)
            return;

        value = Mathf.Clamp01(value);

        float decibel = value <= 0.0001f
            ? -80f
            : Mathf.Log10(value) * 20f;

        gameAudioMixer.SetFloat(parameter, decibel);
    }

    public void SetMasterVolume(float value)
    {
        float previousValue = PlayerPrefs.GetFloat(
            MASTER_VOLUME_KEY,
            1f
        );

        if (!Mathf.Approximately(previousValue, value))
            SliderTikSesiCal();

        SesMixerDegeriniAyarla(MASTER_PARAMETER, value);

        PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, value);
        PlayerPrefs.Save();

        SesYuzdesiniGoster(masterVolumeText, masterVolumeSlider);
    }

    public void SetMusicVolume(float value)
    {
        float previousValue = PlayerPrefs.GetFloat(
            MUSIC_VOLUME_KEY,
            1f
        );

        if (!Mathf.Approximately(previousValue, value))
            SliderTikSesiCal();

        SesMixerDegeriniAyarla(MUSIC_PARAMETER, value);

        PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, value);
        PlayerPrefs.Save();

        SesYuzdesiniGoster(musicVolumeText, musicVolumeSlider);
    }

    public void SetSFXVolume(float value)
    {
        float previousValue = PlayerPrefs.GetFloat(
            SFX_VOLUME_KEY,
            1f
        );

        if (!Mathf.Approximately(previousValue, value))
            SliderTikSesiCal();

        SesMixerDegeriniAyarla(SFX_PARAMETER, value);

        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, value);
        PlayerPrefs.Save();

        SesYuzdesiniGoster(sfxVolumeText, sfxVolumeSlider);
    }

    public void SetSensitivity(float value)
    {
        float previousValue = PlayerPrefs.GetFloat(
            SENSITIVITY_KEY,
            varsayilanHassasiyet
        );

        if (!Mathf.Approximately(previousValue, value))
            SliderTikSesiCal();

        mouseSensitivity = value;

        PlayerPrefs.SetFloat(SENSITIVITY_KEY, value);
        PlayerPrefs.Save();
    }

    public void SetVolume(float value)
    {
        SetMasterVolume(value);
    }

    // ---------------------------------------------------------
    // VARSAYILAN AYARLAR
    // ---------------------------------------------------------

    public void VarsayilanAyarlaraDon()
    {
        varsayilanlaraDonuluyor = true;

        if (resolutionDropdown != null)
        {
            int currentIndex = 0;

            for (int i = 0; i < availableResolutions.Count; i++)
            {
                if (availableResolutions[i].width == Screen.currentResolution.width &&
                    availableResolutions[i].height == Screen.currentResolution.height)
                {
                    currentIndex = i;
                    break;
                }
            }

            resolutionDropdown.value = currentIndex;
        }

        if (vsyncToggle != null)
            vsyncToggle.isOn = true;

        if (damageNumbersToggle != null)
            damageNumbersToggle.isOn = true;

        if (screenShakeToggle != null)
            screenShakeToggle.isOn = true;

        if (autoPauseToggle != null)
            autoPauseToggle.isOn = true;

        if (masterVolumeSlider != null)
            masterVolumeSlider.value = 1f;

        if (musicVolumeSlider != null)
            musicVolumeSlider.value = 1f;

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.value = 1f;

        if (sensitivitySlider != null)
            sensitivitySlider.value = varsayilanHassasiyet;

        SetScreenMode(1);
        SetVSync(true);
        SetDamageNumbers(true);
        SetScreenShake(true);
        SetAutoPause(true);

        SetMasterVolume(1f);
        SetMusicVolume(1f);
        SetSFXVolume(1f);
        SetSensitivity(varsayilanHassasiyet);

        FPSDegeriniAyarla(60, true);

        SesYuzdeleriniGuncelle();

        varsayilanlaraDonuluyor = false;
    }

    // ---------------------------------------------------------
    // UYGULAMA ODAK KONTROLÜ
    // ---------------------------------------------------------

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            if (!OtomatikDuraklatmaAcik || Time.timeScale <= 0f)
                return;

            oncekiTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            otomatikDuraklatildi = true;
        }
        else if (otomatikDuraklatildi)
        {
            Time.timeScale = oncekiTimeScale;
            otomatikDuraklatildi = false;
        }
    }

    // ---------------------------------------------------------
    // AYARLAR PANELÝNÝ AÇMA
    // ---------------------------------------------------------

    public void OpenSettingsFromMainMenu()
    {
        ayarlarPauseEkranindanAcildi = false;
        ayarlarMagazadanAcildi = false;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(true);

        SesCal("ayarlar_acilis");
    }

    public void OpenSettingsFromPause()
    {
        ayarlarPauseEkranindanAcildi = true;
        ayarlarMagazadanAcildi = false;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(true);

        SesCal("ayarlar_acilis");
    }

    public void OpenSettingsFromShop()
    {
        ayarlarPauseEkranindanAcildi = false;
        ayarlarMagazadanAcildi = true;

        // Maðaza açýk kalýr.
        // Ayarlar maðazanýn üzerinde açýlýr.
        if (settingsPanel != null)
            settingsPanel.SetActive(true);

        SesCal("ayarlar_acilis");
    }

    // ---------------------------------------------------------
    // AYARLAR PANELÝNÝ KAPATMA
    // ---------------------------------------------------------

    public void CloseSettings()
    {
        if (categoryTransitionRoutine != null)
        {
            StopCoroutine(categoryTransitionRoutine);
            categoryTransitionRoutine = null;
        }

        isCategoryTransitioning = false;
        SetCategoryNavigationInteractable(true);

        GozuGizle();
        TumKategoriPanelleriniKapat();

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        SesCal("geri_don");

        // Maðazadan açýldýysa maðaza açýk kalýr.
        if (ayarlarMagazadanAcildi)
            return;

        // Duraklatma ekranýndan açýldýysa oraya dön.
        if (ayarlarPauseEkranindanAcildi)
        {
            if (pausePanel != null)
                pausePanel.SetActive(true);
        }
        // Ana menüden açýldýysa ana menüye dön.
        else
        {
            if (mainMenuPanel != null)
                mainMenuPanel.SetActive(true);
        }
    }

    // ---------------------------------------------------------
    // KATEGORÝ DEÐÝÞTÝRME
    // ---------------------------------------------------------

    public void NextCategory()
    {
        if (isCategoryTransitioning ||
            categorySprites == null ||
            categorySprites.Length == 0)
            return;

        int nextIndex =
            (currentCategoryIndex + 1) % categorySprites.Length;

        SesCal("kemik_ok_tiklama", 0.6f);

        StartCategoryTransition(nextIndex);
    }

    public void PreviousCategory()
    {
        if (isCategoryTransitioning ||
            categorySprites == null ||
            categorySprites.Length == 0)
            return;

        int prevIndex =
            (currentCategoryIndex - 1 + categorySprites.Length) %
            categorySprites.Length;

        SesCal("kemik_ok_tiklama", 0.6f);

        StartCategoryTransition(prevIndex);
    }

    private void StartCategoryTransition(int targetIndex)
    {
        if (categoryTransitionRoutine != null)
            StopCoroutine(categoryTransitionRoutine);

        categoryTransitionRoutine =
            StartCoroutine(KategoriDegistirCoroutine(targetIndex));
    }

    private IEnumerator KategoriDegistirCoroutine(int targetIndex)
    {
        isCategoryTransitioning = true;
        SetCategoryNavigationInteractable(false);

        // Göz animasyonu ve göz kýrpma sesi.
        if (eyeAnimator != null)
        {
            eyeAnimator.gameObject.SetActive(true);

            eyeAnimator.ResetTrigger(blinkTrigger);
            eyeAnimator.SetTrigger(blinkTrigger);
        }

        SesCal("goz_kirpma_tam", 0.65f);

        // Göz kapanýrken bekle.
        if (blinkSwapDelay > 0f)
            yield return new WaitForSecondsRealtime(blinkSwapDelay);

        // Göz kapalýyken kategoriyi deðiþtir.
        currentCategoryIndex = targetIndex;

        KategoriyiGoster();
        TumKategoriPanelleriniKapat();

        float remaining =
            Mathf.Max(0f, blinkTotalDuration - blinkSwapDelay);

        if (remaining > 0f)
            yield return new WaitForSecondsRealtime(remaining);

        GozuGizle();

        SetCategoryNavigationInteractable(true);

        isCategoryTransitioning = false;
        categoryTransitionRoutine = null;
    }

    private void GozuGizle()
    {
        if (eyeAnimator != null)
            eyeAnimator.gameObject.SetActive(false);
    }

    private void SetCategoryNavigationInteractable(bool state)
    {
        if (leftArrowButton != null)
            leftArrowButton.interactable = state;

        if (rightArrowButton != null)
            rightArrowButton.interactable = state;

        if (categoryButton != null)
            categoryButton.interactable = state;
    }

    // ---------------------------------------------------------
    // KATEGORÝ PANELÝ AÇMA / KAPATMA
    // ---------------------------------------------------------

    private void KategoriyiGoster()
    {
        if (categoryImage == null)
            return;

        if (categorySprites == null ||
            categorySprites.Length == 0)
            return;

        if (currentCategoryIndex >= categorySprites.Length)
            currentCategoryIndex = 0;

        categoryImage.sprite = categorySprites[currentCategoryIndex];
    }

    public void OpenCurrentCategory()
    {
        if (isCategoryTransitioning)
            return;

        if (categoryPanels == null ||
            currentCategoryIndex >= categoryPanels.Length)
            return;

        if (categoryPanels[currentCategoryIndex] == null)
            return;

        TumKategoriPanelleriniKapat();

        categoryPanels[currentCategoryIndex].SetActive(true);

        SesCal("panel_acilis");
    }

    public void CloseCurrentCategory()
    {
        if (!IsCategoryOpen)
            return;

        TumKategoriPanelleriniKapat();

        SesCal("panel_kapanis");
    }

    private void TumKategoriPanelleriniKapat()
    {
        if (categoryPanels == null)
            return;

        for (int i = 0; i < categoryPanels.Length; i++)
        {
            if (categoryPanels[i] != null)
                categoryPanels[i].SetActive(false);
        }
    }
}