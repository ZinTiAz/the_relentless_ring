using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("AudioMixer Gruplarý")]
    [SerializeField] private AudioMixerGroup musicMixerGroup;
    [SerializeField] private AudioMixerGroup sfxMixerGroup;
    [SerializeField] private AudioMixerGroup ambienceMixerGroup;

    [Header("Baþlangýç Müziði")]
    [SerializeField] private bool playMainMenuMusicOnStart = true;
    [SerializeField] private string mainMenuMusicName = "muzik_01_ana_menu";
    [SerializeField] private float defaultMusicVolume = 0.5f;
    [SerializeField] private float defaultMusicFadeDuration = 1.5f;

    [Header("Ses Efekti Kaynaklarý")]
    [SerializeField] private int initialSfxSources = 8;
    [SerializeField] private int maxSfxSources = 24;

    private readonly string[] resourceFolders =
    {
        "Audio/00_Muzik",
        "Audio/01_Arayuz_Menu",
        "Audio/02_Karakter",

        "Audio/03_Dusmanlar/00_Ortak",
        "Audio/03_Dusmanlar/01_Yarasa",
        "Audio/03_Dusmanlar/02_MinikEnemy_Balcik",
        "Audio/03_Dusmanlar/03_DashEnemy_Kopek",
        "Audio/03_Dusmanlar/04_TankEnemy",
        "Audio/03_Dusmanlar/05_MinikEnemy2_Cakal",
        "Audio/03_Dusmanlar/06_PatlayanBitki",
        "Audio/03_Dusmanlar/07_AtanBitki",
        "Audio/03_Dusmanlar/08_Kopekbaligi",
        "Audio/03_Dusmanlar/09_Okcu",

        "Audio/04_MiniBoss",
        "Audio/05_FinalBoss",
        "Audio/06_Magaza_Esyalar",
        "Audio/07_Ortam",
        "Audio/08_Oyun_Olaylari"
    };

    private readonly Dictionary<string, List<AudioClip>> loadedClips =
        new Dictionary<string, List<AudioClip>>(StringComparer.OrdinalIgnoreCase);

    private readonly List<AudioSource> sfxSources =
        new List<AudioSource>();

    private readonly Dictionary<AudioSource, float> sfxStartTimes =
        new Dictionary<AudioSource, float>();

    private readonly Dictionary<string, AudioSource> loopSources =
        new Dictionary<string, AudioSource>(StringComparer.OrdinalIgnoreCase);

    private AudioSource musicSourceA;
    private AudioSource musicSourceB;
    private AudioSource activeMusicSource;

    private Coroutine musicFadeRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // AudioManager sahneler arasýnda korunur.
        if (transform.parent != null)
            transform.SetParent(null);

        DontDestroyOnLoad(gameObject);

        SesleriYukle();
        KaynaklariOlustur();
    }

    private void Start()
    {
        if (playMainMenuMusicOnStart)
        {
            PlayMusic(
                mainMenuMusicName,
                true,
                defaultMusicFadeDuration,
                defaultMusicVolume
            );
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ---------------------------------------------------------
    // SES DOSYALARINI YÜKLEME
    // ---------------------------------------------------------

    private void SesleriYukle()
    {
        loadedClips.Clear();

        int toplamSes = 0;

        foreach (string folderPath in resourceFolders)
        {
            AudioClip[] clips =
                Resources.LoadAll<AudioClip>(folderPath);

            foreach (AudioClip clip in clips)
            {
                if (clip == null)
                    continue;

                if (!loadedClips.ContainsKey(clip.name))
                {
                    loadedClips.Add(
                        clip.name,
                        new List<AudioClip>()
                    );
                }

                loadedClips[clip.name].Add(clip);
                toplamSes++;
            }
        }

        Debug.Log(
            "AudioManager: " + toplamSes +
            " ses dosyasý yüklendi."
        );

        if (toplamSes == 0)
        {
            Debug.LogError(
                "AudioManager: Ses bulunamadý! " +
                "Audio klasörünün Assets/Resources/Audio altýnda " +
                "olduðunu kontrol et."
            );
        }
    }

    private List<AudioClip> EslesenSesleriBul(string clipName)
    {
        if (string.IsNullOrWhiteSpace(clipName))
            return new List<AudioClip>();

        clipName = clipName.Trim();

        // Uzantý yazýlmýþsa kaldýr.
        int extensionIndex = clipName.LastIndexOf('.');

        if (extensionIndex >= 0)
            clipName = clipName.Substring(0, extensionIndex);

        // Önce tam isim eþleþmesi aranýr.
        if (loadedClips.TryGetValue(clipName, out List<AudioClip> exactClips))
            return exactClips;

        // Tam eþleþme yoksa _1, _2, _3 gibi çeþitleri aranýr.
        List<AudioClip> variants = new List<AudioClip>();

        string prefix = clipName + "_";

        foreach (KeyValuePair<string, List<AudioClip>> entry in loadedClips)
        {
            if (!entry.Key.StartsWith(
                    prefix,
                    StringComparison.OrdinalIgnoreCase))
                continue;

            string suffix = entry.Key.Substring(prefix.Length);

            if (int.TryParse(suffix, out _))
                variants.AddRange(entry.Value);
        }

        return variants;
    }

    private AudioClip RastgeleSesSec(string clipName)
    {
        List<AudioClip> matches = EslesenSesleriBul(clipName);

        if (matches.Count == 0)
        {
            Debug.LogWarning(
                "AudioManager: '" + clipName +
                "' isimli ses bulunamadý."
            );

            return null;
        }

        int index = UnityEngine.Random.Range(0, matches.Count);

        return matches[index];
    }

    // ---------------------------------------------------------
    // AUDIO SOURCE OLUÞTURMA
    // ---------------------------------------------------------

    private AudioSource YeniAudioSourceOlustur(
        string sourceName,
        AudioMixerGroup mixerGroup)
    {
        GameObject sourceObject = new GameObject(sourceName);

        sourceObject.transform.SetParent(transform, false);

        AudioSource source =
            sourceObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = mixerGroup;

        return source;
    }

    private void KaynaklariOlustur()
    {
        musicSourceA = YeniAudioSourceOlustur(
            "Music Source A",
            musicMixerGroup
        );

        musicSourceB = YeniAudioSourceOlustur(
            "Music Source B",
            musicMixerGroup
        );

        activeMusicSource = musicSourceA;

        initialSfxSources = Mathf.Max(1, initialSfxSources);
        maxSfxSources = Mathf.Max(initialSfxSources, maxSfxSources);

        for (int i = 0; i < initialSfxSources; i++)
        {
            AudioSource source = YeniAudioSourceOlustur(
                "SFX Source " + i,
                sfxMixerGroup
            );

            sfxSources.Add(source);
            sfxStartTimes[source] = 0f;
        }
    }

    private AudioSource BosSFXKaynakSec()
    {
        // Önce boþta olan bir kaynak aranýr.
        foreach (AudioSource source in sfxSources)
        {
            if (source != null && !source.isPlaying)
                return source;
        }

        // Havuz dolu deðilse yeni kaynak oluþturulur.
        if (sfxSources.Count < maxSfxSources)
        {
            AudioSource newSource = YeniAudioSourceOlustur(
                "SFX Source " + sfxSources.Count,
                sfxMixerGroup
            );

            sfxSources.Add(newSource);
            sfxStartTimes[newSource] = 0f;

            return newSource;
        }

        // Bütün kaynaklar doluysa en eski ses yeniden kullanýlýr.
        AudioSource oldestSource = null;
        float oldestTime = float.MaxValue;

        foreach (AudioSource source in sfxSources)
        {
            if (source == null)
                continue;

            float startTime = sfxStartTimes.TryGetValue(
                source,
                out float savedTime
            ) ? savedTime : 0f;

            if (startTime < oldestTime)
            {
                oldestTime = startTime;
                oldestSource = source;
            }
        }

        if (oldestSource != null)
            oldestSource.Stop();

        return oldestSource;
    }

    // ---------------------------------------------------------
    // MÜZÝK SÝSTEMÝ
    // ---------------------------------------------------------

    public void PlayMusic(
        string clipName,
        bool loop = true,
        float fadeDuration = 1.5f,
        float volume = 0.5f)
    {
        AudioClip clip = RastgeleSesSec(clipName);

        if (clip == null)
            return;

        if (activeMusicSource != null &&
            activeMusicSource.clip == clip &&
            activeMusicSource.isPlaying &&
            musicFadeRoutine == null)
        {
            return;
        }

        if (musicFadeRoutine != null)
        {
            StopCoroutine(musicFadeRoutine);
            musicFadeRoutine = null;
        }

        AudioSource outgoingSource = activeMusicSource;

        AudioSource incomingSource =
            activeMusicSource == musicSourceA
                ? musicSourceB
                : musicSourceA;

        // Yeni müzik için kullanýlacak kaynak temizlenir.
        incomingSource.Stop();

        incomingSource.clip = clip;
        incomingSource.loop = loop;
        incomingSource.pitch = 1f;
        incomingSource.volume = 0f;
        incomingSource.outputAudioMixerGroup = musicMixerGroup;

        volume = Mathf.Clamp01(volume);

        incomingSource.Play();

        musicFadeRoutine = StartCoroutine(
            MuzikGecisi(
                outgoingSource,
                incomingSource,
                fadeDuration,
                volume
            )
        );
    }

    private IEnumerator MuzikGecisi(
        AudioSource outgoingSource,
        AudioSource incomingSource,
        float duration,
        float targetVolume)
    {
        float outgoingStartVolume =
            outgoingSource != null && outgoingSource.isPlaying
                ? outgoingSource.volume
                : 0f;

        if (duration <= 0f)
        {
            if (outgoingSource != null)
            {
                outgoingSource.Stop();
                outgoingSource.clip = null;
                outgoingSource.volume = 0f;
            }

            incomingSource.volume = targetVolume;
            activeMusicSource = incomingSource;

            musicFadeRoutine = null;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            incomingSource.volume =
                Mathf.Lerp(0f, targetVolume, t);

            if (outgoingSource != null)
            {
                outgoingSource.volume =
                    Mathf.Lerp(outgoingStartVolume, 0f, t);
            }

            yield return null;
        }

        incomingSource.volume = targetVolume;

        if (outgoingSource != null)
        {
            outgoingSource.Stop();
            outgoingSource.clip = null;
            outgoingSource.volume = 0f;
        }

        activeMusicSource = incomingSource;
        musicFadeRoutine = null;
    }

    public void StopMusic(float fadeDuration = 0.5f)
    {
        if (musicFadeRoutine != null)
        {
            StopCoroutine(musicFadeRoutine);
            musicFadeRoutine = null;
        }

        if (fadeDuration <= 0f)
        {
            musicSourceA.Stop();
            musicSourceB.Stop();

            musicSourceA.clip = null;
            musicSourceB.clip = null;

            musicSourceA.volume = 0f;
            musicSourceB.volume = 0f;

            activeMusicSource = musicSourceA;
            return;
        }

        musicFadeRoutine = StartCoroutine(
            TumMuzikleriKapat(fadeDuration)
        );
    }

    private IEnumerator TumMuzikleriKapat(float duration)
    {
        float startA = musicSourceA.volume;
        float startB = musicSourceB.volume;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            musicSourceA.volume = Mathf.Lerp(startA, 0f, t);
            musicSourceB.volume = Mathf.Lerp(startB, 0f, t);

            yield return null;
        }

        musicSourceA.Stop();
        musicSourceB.Stop();

        musicSourceA.clip = null;
        musicSourceB.clip = null;

        musicSourceA.volume = 0f;
        musicSourceB.volume = 0f;

        activeMusicSource = musicSourceA;
        musicFadeRoutine = null;
    }

    // ---------------------------------------------------------
    // TEK SEFERLÝK SES EFEKTLERÝ
    // ---------------------------------------------------------

    public void PlaySFX(
        string clipName,
        float volume = 1f,
        bool randomizePitch = true)
    {
        List<AudioClip> matches = EslesenSesleriBul(clipName);

        if (matches.Count == 0)
        {
            Debug.LogWarning(
                "AudioManager: '" + clipName +
                "' isimli efekt bulunamadý."
            );

            return;
        }

        int index = UnityEngine.Random.Range(0, matches.Count);
        AudioClip clip = matches[index];

        AudioSource source = BosSFXKaynakSec();

        if (source == null)
            return;

        source.outputAudioMixerGroup = sfxMixerGroup;
        source.clip = clip;
        source.loop = false;
        source.volume = Mathf.Clamp01(volume);

        // Yalnýzca birden fazla ses çeþidi varsa pitch rastgeleleþir.
        source.pitch = randomizePitch && matches.Count > 1
            ? UnityEngine.Random.Range(0.95f, 1.05f)
            : 1f;

        source.Play();

        sfxStartTimes[source] = Time.unscaledTime;
    }

    // ---------------------------------------------------------
    // DÖNGÜLÜ SESLER
    // ---------------------------------------------------------

    public void PlayLoop(
        string clipName,
        float volume = 0.4f,
        bool randomizePitch = false)
    {
        string key = clipName.Trim();

        // Ayný döngü zaten çalýyorsa tekrar baþlatýlmaz.
        if (loopSources.TryGetValue(key, out AudioSource existingSource))
        {
            if (existingSource != null && existingSource.isPlaying)
                return;

            loopSources.Remove(key);

            if (existingSource != null)
                Destroy(existingSource.gameObject);
        }

        List<AudioClip> matches = EslesenSesleriBul(clipName);

        if (matches.Count == 0)
        {
            Debug.LogWarning(
                "AudioManager: '" + clipName +
                "' isimli döngü sesi bulunamadý."
            );

            return;
        }

        int index = UnityEngine.Random.Range(0, matches.Count);
        AudioClip clip = matches[index];

        AudioMixerGroup outputGroup =
            ambienceMixerGroup != null
                ? ambienceMixerGroup
                : sfxMixerGroup;

        AudioSource source = YeniAudioSourceOlustur(
            "Loop - " + clipName,
            outputGroup
        );

        source.clip = clip;
        source.loop = true;
        source.volume = Mathf.Clamp01(volume);

        source.pitch = randomizePitch && matches.Count > 1
            ? UnityEngine.Random.Range(0.95f, 1.05f)
            : 1f;

        loopSources[key] = source;

        source.Play();
    }

    public void StopLoop(
        string clipName,
        float fadeDuration = 0.2f)
    {
        string key = clipName.Trim();

        if (!loopSources.TryGetValue(key, out AudioSource source))
            return;

        loopSources.Remove(key);

        if (source == null)
            return;

        if (fadeDuration <= 0f)
        {
            source.Stop();
            Destroy(source.gameObject);
            return;
        }

        StartCoroutine(
            DonguyuYumusakKapat(source, fadeDuration)
        );
    }

    private IEnumerator DonguyuYumusakKapat(
        AudioSource source,
        float duration)
    {
        if (source == null)
            yield break;

        float startVolume = source.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (source == null)
                yield break;

            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            source.volume = Mathf.Lerp(startVolume, 0f, t);

            yield return null;
        }

        if (source != null)
        {
            source.Stop();
            Destroy(source.gameObject);
        }
    }

    public void StopAllLoops(float fadeDuration = 0.2f)
    {
        List<AudioSource> sources =
            new List<AudioSource>(loopSources.Values);

        loopSources.Clear();

        foreach (AudioSource source in sources)
        {
            if (source == null)
                continue;

            if (fadeDuration <= 0f)
            {
                source.Stop();
                Destroy(source.gameObject);
            }
            else
            {
                StartCoroutine(
                    DonguyuYumusakKapat(source, fadeDuration)
                );
            }
        }
    }
}