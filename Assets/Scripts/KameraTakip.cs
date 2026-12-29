
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class KameraTakip : MonoBehaviour
{
    public static KameraTakip Instance;

    [Header("Takip ve Sýnýrlar")]
    public Transform hedef;
    public float yumusaklikSuresi = 0.14f;
    public Vector3 mesafe = new Vector3(0f, 0f, -10f);
    public float onGorusMesafesi = 1.15f;
    public float onGorusHizi = 4.5f;
    public bool sinirlariKullan = true;
    public Vector2 minArenaSiniri = new Vector2(-45.12f, -45.5f);
    public Vector2 maxArenaSiniri = new Vector2(45.21f, 44.82f);

    [Header("Kenar Kararmasý (Koyu Kenar -> Açýk Merkez)")]
    public bool kenarKararmaAktif = true;
    [Range(0f, 1f)] public float tabanKenarKararmasi = 0.98f;
    [Range(0.05f, 1f)] public float vinyetYumusakligi = 0.45f;
    [Range(0.1f, 3f)] public float kararmaEgrisi = 0.85f;
    [Range(0.05f, 0.75f)] public float merkezAciklik = 0.34f;
    [Range(0.35f, 1.35f)] public float disKararmaSiniri = 0.86f;
    public int kararmaSortingOrder = 95;

    [Header("Kenardan Süzülen Kül")]
    public bool kenarKuluAktif = true;
    [Range(10, 140)] public int kulSayisi = 65;
    [Range(0.05f, 0.95f)] public float kulOpakligi = 0.65f;
    public Vector2 kulBoyutuAraligi = new Vector2(0.08f, 0.16f);
    public Color kulRengi = new Color(0.75f, 0.75f, 0.78f, 1f);
    [HideInInspector] public Color korRengi = new Color(1.0f, 0.42f, 0.12f, 1f); // Eski sahne uyumluluðu için tutulur; artýk kullanýlmaz.
    [HideInInspector, Range(0f, 0.6f)] public float korOrani = 0.25f; // Eski sahne uyumluluðu için tutulur; artýk kullanýlmaz.
    public int kulSortingOrder = 96;

    [Header("Göz Kapama Efekti")]
    public bool gozKapamaAktif = true;
    public Vector2 gozKapamaAraligi = new Vector2(7f, 14f);
    public float kapamaSuresi = 0.36f;
    [Range(0.25f, 1f)] public float kapakKapanmaOrani = 0.94f;
    public Color gozKapagiRengi = new Color(0.03f, 0.03f, 0.04f, 1f);
    public int kapakSortingOrder = 120;
    public bool testKisaYoluAktif = true;

    [Header("Düþman Baskýsý & Atmosfer Tepkisi")]
    public bool dusmanBaskisiAktif = true;
    public string dusmanTagi = "Enemy";
    [Range(1, 50)] public int yogunDusmanEsigi = 14;
    public float yakinTehlikeMesafesi = 4.2f;
    [Range(0f, 0.2f)] public float maxBaskiKararmasi = 0.08f;

    public Light2D globalIsik2D;
    [Range(0.05f, 1f)] public float normalIsikSiddeti = 0.56f;
    [Range(0.05f, 1f)] public float darbeIsikSiddeti = 0.32f;
    public Volume postProcessVolume;
    public float atmosferGecisHizi = 6.5f;

    [Header("Oyuncu Can (Opsiyonel)")]
    public MonoBehaviour canKaynagi;
    public string mevcutCanAlanAdi = "mevcutCan";
    public string maxCanAlanAdi = "maxCan";
    [Range(0f, 1f)] public float dusukCanEsigi = 0.30f;

    private Rigidbody2D hedefRb;
    private Camera cam;
    private Vignette vignette;
    private ColorAdjustments colorAdjustments;

    private SpriteRenderer kararmaRenderer;
    private Texture2D kararmaDokusu;
    private ParticleSystem kulSistemi;
    private Texture2D kulPartikulDokusu;

    private SpriteRenderer ustKapakRenderer;
    private SpriteRenderer altKapakRenderer;
    private Texture2D kapakDokusu;
    private Material kulMateryali;
    private Material kapakMateryali;

    private Sprite kararmaSprite;
    private Sprite ustKapakSprite;
    private Sprite altKapakSprite;

    private float sonAciklik;
    private float sonEgri;
    private float sonDisSinir;

    private Color sonKulRengi;
    private float sonKulOpakligi;
    private int sonKulSayisi;
    private Vector2 sonKulBoyutu;

    private FieldInfo mevcutCanField;
    private FieldInfo maxCanField;
    private bool canAlanlariHazir;

    private float darbeAtmosferEtki;
    private float ferahlamaEtki;
    private float dusukCanYogunlugu;
    private float dusmanBaskiYogunlugu;
    private float sonrakiDusmanTaramaZamani;
    private float sonrakiGozKapamaZamani;
    private bool gozKapaniyor;

    private Vector3 takipHiziReferansi = Vector3.zero;
    private Vector3 anlikOnGorus = Vector3.zero;
    private Vector3 sarsintiOfseti = Vector3.zero;

    private Coroutine aktifSarsinti;
    private Coroutine aktifGozKapama;

    private float sonNormalIsik;
    private bool oncekiIsikDegeriKaydedildi;

    // BrotatoDarknessMask etkin olduðunda eski ekran kararmasý/Vignette devreden çýkar.
    private bool hariciKaranlikMaskesiAktif;
    private int hariciKaranlikSortingOrder = 110;
    private string hariciKaranlikSortingLayer = "Default";

    private bool postProcessDurumuKaydedildi;
    private bool eskiVignetteColorOverride;
    private Color eskiVignetteColor;
    private bool eskiVignetteSmoothnessOverride;
    private float eskiVignetteSmoothness;
    private bool eskiVignetteIntensityOverride;
    private float eskiVignetteIntensity;
    private bool eskiSaturationOverride;
    private float eskiSaturation;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        cam = GetComponent<Camera>();

        if (globalIsik2D != null)
        {
            sonNormalIsik = globalIsik2D.intensity;
            oncekiIsikDegeriKaydedildi = true;
            normalIsikSiddeti = Mathf.Min(normalIsikSiddeti, globalIsik2D.intensity);
        }

        if (postProcessVolume != null && postProcessVolume.profile != null)
        {
            postProcessVolume.profile.TryGet(out vignette);
            postProcessVolume.profile.TryGet(out colorAdjustments);
        }

        KaydetPostProcessDurumu();

        HazirlaKararmaKatmani();
        HazirlaKenarKulu();
        HazirlaGozKapaklari();
        PlanlaSonrakiGozKapama();
    }

    /// <summary>
    /// Harici oyuncu-merkezli maske devreye girdiðinde eski radial kararmayý ve URP Vignette'i kapatýr.
    /// Kül parçacýklarýný da maskenin hemen üstüne taþýr.
    /// </summary>
    public void HariciKaranlikMaskesiniEtkinlestir(int sortingOrder, string sortingLayerName = "Default")
    {
        hariciKaranlikMaskesiAktif = true;
        hariciKaranlikSortingOrder = sortingOrder;
        hariciKaranlikSortingLayer = string.IsNullOrWhiteSpace(sortingLayerName) ? "Default" : sortingLayerName;

        if (kararmaRenderer != null)
            kararmaRenderer.enabled = false;

        // Maskenin renk katmanlarý görünür kalsýn diye eski Volume kararmasýný etkisizleþtir.
        RestorePostProcessSettings();
        if (vignette != null)
        {
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0f;
        }

        ParticleSystemRenderer particleRenderer = kulSistemi != null
            ? kulSistemi.GetComponent<ParticleSystemRenderer>()
            : null;

        if (particleRenderer != null)
        {
            if (SortingLayerExists(hariciKaranlikSortingLayer))
                particleRenderer.sortingLayerName = hariciKaranlikSortingLayer;
            particleRenderer.sortingOrder = Mathf.Max(kulSortingOrder, hariciKaranlikSortingOrder + 1);
        }
    }

    /// <summary>Harici maske kapatýlýrsa KameraTakip'in önceki görsel ayarlarýný geri yükler.</summary>
    public void HariciKaranlikMaskesiniDevreDisiBirak()
    {
        if (!hariciKaranlikMaskesiAktif)
            return;

        hariciKaranlikMaskesiAktif = false;
        RestorePostProcessSettings();

        if (kararmaRenderer != null && kenarKararmaAktif)
            KararmaKatmaniniHizala();

        ParticleSystemRenderer particleRenderer = kulSistemi != null
            ? kulSistemi.GetComponent<ParticleSystemRenderer>()
            : null;

        if (particleRenderer != null)
        {
            particleRenderer.sortingLayerName = "Default";
            particleRenderer.sortingOrder = kulSortingOrder;
        }
    }

    private static bool SortingLayerExists(string layerName)
    {
        if (string.IsNullOrWhiteSpace(layerName))
            return false;

        SortingLayer[] layers = SortingLayer.layers;
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].name == layerName)
                return true;
        }

        return false;
    }

    private void KaydetPostProcessDurumu()
    {
        if (postProcessDurumuKaydedildi)
            return;

        if (vignette != null)
        {
            eskiVignetteColorOverride = vignette.color.overrideState;
            eskiVignetteColor = vignette.color.value;
            eskiVignetteSmoothnessOverride = vignette.smoothness.overrideState;
            eskiVignetteSmoothness = vignette.smoothness.value;
            eskiVignetteIntensityOverride = vignette.intensity.overrideState;
            eskiVignetteIntensity = vignette.intensity.value;
        }

        if (colorAdjustments != null)
        {
            eskiSaturationOverride = colorAdjustments.saturation.overrideState;
            eskiSaturation = colorAdjustments.saturation.value;
        }

        postProcessDurumuKaydedildi = true;
    }

    private void RestorePostProcessSettings()
    {
        if (!postProcessDurumuKaydedildi)
            return;

        if (vignette != null)
        {
            vignette.color.overrideState = eskiVignetteColorOverride;
            vignette.color.value = eskiVignetteColor;
            vignette.smoothness.overrideState = eskiVignetteSmoothnessOverride;
            vignette.smoothness.value = eskiVignetteSmoothness;
            vignette.intensity.overrideState = eskiVignetteIntensityOverride;
            vignette.intensity.value = eskiVignetteIntensity;
        }

        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.overrideState = eskiSaturationOverride;
            colorAdjustments.saturation.value = eskiSaturation;
        }
    }

    void Start()
    {
        HedefiBul();

        if (hedef != null)
        {
            hedefRb = hedef.GetComponent<Rigidbody2D>();

            if (canKaynagi == null)
                canKaynagi = hedef.GetComponent<MonoBehaviour>();

            HazirlaCanAlanlari();

            transform.position = Sinirla(hedef.position + mesafe);
        }
    }

    void HedefiBul()
    {
        if (hedef != null) return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");

        if (p != null)
            hedef = p.transform;
    }

    void HazirlaCanAlanlari()
    {
        canAlanlariHazir = false;
        mevcutCanField = null;
        maxCanField = null;

        if (canKaynagi == null) return;

        System.Type type = canKaynagi.GetType();

        mevcutCanField = type.GetField(
            mevcutCanAlanAdi,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        maxCanField = type.GetField(
            maxCanAlanAdi,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        canAlanlariHazir =
            mevcutCanField != null &&
            maxCanField != null;
    }

    void HazirlaKararmaKatmani()
    {
        if (!kenarKararmaAktif || kararmaRenderer != null) return;

        GameObject go = new GameObject("KenarKararmaKatmani");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 1.5f);

        kararmaRenderer = go.AddComponent<SpriteRenderer>();
        kararmaRenderer.sortingOrder = kararmaSortingOrder;

        OlusturKararmaDokusu();
        KararmaKatmaniniHizala();
    }

    void OlusturKararmaDokusu()
    {
        const int size = 256;

        if (kararmaDokusu == null)
        {
            kararmaDokusu = new Texture2D(size, size, TextureFormat.RGBA32, false);
            kararmaDokusu.wrapMode = TextureWrapMode.Clamp;
            kararmaDokusu.filterMode = FilterMode.Bilinear;
            kararmaDokusu.name = "KenarKararmaDokusu";
        }

        float icSinir = Mathf.Clamp(merkezAciklik, 0.05f, 0.90f);
        float disSinir = Mathf.Max(icSinir + 0.10f, disKararmaSiniri);

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;

            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;

                float uzaklik = Mathf.Sqrt(
                    nx * nx * 0.85f +
                    ny * ny * 1.10f
                );

                float t = Mathf.Clamp01(
                    Mathf.InverseLerp(icSinir, disSinir, uzaklik)
                );

                float alfa = Mathf.Pow(t, kararmaEgrisi);
                alfa = Mathf.Clamp01(alfa * 1.35f);

                kararmaDokusu.SetPixel(
                    x,
                    y,
                    new Color(0f, 0f, 0f, alfa)
                );
            }
        }

        kararmaDokusu.Apply();

        if (kararmaSprite != null)
            Destroy(kararmaSprite);

        kararmaSprite = Sprite.Create(
            kararmaDokusu,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            size / 2f
        );

        if (kararmaRenderer != null)
            kararmaRenderer.sprite = kararmaSprite;

        sonAciklik = merkezAciklik;
        sonEgri = kararmaEgrisi;
        sonDisSinir = disKararmaSiniri;
    }

    void KararmaKatmaniniHizala()
    {
        if (kararmaRenderer == null || cam == null) return;

        if (!kenarKararmaAktif)
        {
            kararmaRenderer.enabled = false;
            return;
        }

        if (!Mathf.Approximately(sonAciklik, merkezAciklik) ||
            !Mathf.Approximately(sonEgri, kararmaEgrisi) ||
            !Mathf.Approximately(sonDisSinir, disKararmaSiniri))
        {
            OlusturKararmaDokusu();
        }

        kararmaRenderer.enabled = true;
        kararmaRenderer.sortingOrder = kararmaSortingOrder;

        float yukseklik = cam.orthographicSize * 2.25f;
        float genislik = yukseklik * cam.aspect * 1.05f;

        kararmaRenderer.transform.localScale =
            new Vector3(genislik, yukseklik, 1f);
    }

    void OlusturKulDokusu()
    {
        const int size = 32;

        if (kulPartikulDokusu != null) return;

        kulPartikulDokusu = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        kulPartikulDokusu.wrapMode = TextureWrapMode.Clamp;
        kulPartikulDokusu.filterMode = FilterMode.Bilinear;
        kulPartikulDokusu.name = "KenarKuluDokusu";

        float merkez = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - merkez) / merkez;
                float dy = (y - merkez) / merkez;

                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alfa = Mathf.Clamp01(1f - d);
                alfa *= alfa;

                kulPartikulDokusu.SetPixel(
                    x,
                    y,
                    new Color(1f, 1f, 1f, alfa)
                );
            }
        }

        kulPartikulDokusu.Apply();
    }

    void HazirlaKenarKulu()
    {
        if (cam == null || !kenarKuluAktif) return;

        if (kulSistemi == null)
        {
            OlusturKulDokusu();

            GameObject go = new GameObject("KenarKulu");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 1.2f);

            kulSistemi = go.AddComponent<ParticleSystem>();
            kulSistemi.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var renderer = go.GetComponent<ParticleSystemRenderer>();

            if (renderer != null)
            {
                kulMateryali = new Material(Shader.Find("Sprites/Default"));

                if (kulPartikulDokusu != null)
                    kulMateryali.mainTexture = kulPartikulDokusu;

                renderer.material = kulMateryali;
                renderer.sortingOrder = kulSortingOrder;
            }
        }

        KulAyarlariniUygula(true);

        if (!kulSistemi.isPlaying)
            kulSistemi.Play();
    }

    void KulAyarlariniUygula(bool zorla = false)
    {
        if (kulSistemi == null || cam == null) return;

        bool ayarDegisti = zorla ||
            sonKulRengi != kulRengi ||
            !Mathf.Approximately(sonKulOpakligi, kulOpakligi) ||
            sonKulSayisi != kulSayisi ||
            sonKulBoyutu != kulBoyutuAraligi;

        if (!ayarDegisti) return;

        int maxP = Mathf.Max(10, kulSayisi);

        float minBoy = Mathf.Max(
            0.02f,
            Mathf.Min(kulBoyutuAraligi.x, kulBoyutuAraligi.y)
        );

        float maxBoy = Mathf.Max(
            minBoy + 0.01f,
            Mathf.Max(kulBoyutuAraligi.x, kulBoyutuAraligi.y)
        );

        var main = kulSistemi.main;

        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
        main.startSize = new ParticleSystem.MinMaxCurve(minBoy, maxBoy);
        main.maxParticles = maxP;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startColor = Color.white;

        float h = cam.orthographicSize;
        float w = h * cam.aspect;

        var emission = kulSistemi.emission;
        emission.enabled = true;
        emission.rateOverTime = Mathf.Max(6f, maxP / 3.5f);

        var shape = kulSistemi.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Rectangle;
        shape.scale = new Vector3(w * 2f, h * 2f, 0.1f);

        var velocity = kulSistemi.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;

        velocity.x = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        float opak = Mathf.Clamp01(kulOpakligi);

        var colorOverLifetime = kulSistemi.colorOverLifetime;
        colorOverLifetime.enabled = true;

        Gradient grad = new Gradient();

        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(kulRengi, 0f),
                new GradientColorKey(kulRengi, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(opak, 0.20f),
                new GradientAlphaKey(opak * 0.75f, 0.72f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

        sonKulRengi = kulRengi;
        sonKulOpakligi = kulOpakligi;
        sonKulSayisi = kulSayisi;
        sonKulBoyutu = kulBoyutuAraligi;
    }

    void HazirlaGozKapaklari()
    {
        if (kapakDokusu == null)
        {
            const int texSize = 32;

            kapakDokusu = new Texture2D(
                texSize,
                texSize,
                TextureFormat.RGBA32,
                false
            );

            kapakDokusu.wrapMode = TextureWrapMode.Clamp;
            kapakDokusu.filterMode = FilterMode.Bilinear;
            kapakDokusu.name = "GozKapagiDokusu";

            for (int y = 0; y < texSize; y++)
            {
                float kenarT = Mathf.Clamp01(y / 6f);
                float alfa = Mathf.SmoothStep(0f, 1f, kenarT);

                for (int x = 0; x < texSize; x++)
                {
                    kapakDokusu.SetPixel(
                        x,
                        y,
                        new Color(
                            gozKapagiRengi.r,
                            gozKapagiRengi.g,
                            gozKapagiRengi.b,
                            alfa
                        )
                    );
                }
            }

            kapakDokusu.Apply();

            altKapakSprite = Sprite.Create(
                kapakDokusu,
                new Rect(0, 0, 32, 32),
                new Vector2(0.5f, 0f),
                32f
            );

            ustKapakSprite = Sprite.Create(
                kapakDokusu,
                new Rect(0, 0, 32, 32),
                new Vector2(0.5f, 1f),
                32f
            );
        }

        if (kapakMateryali == null)
            kapakMateryali = new Material(Shader.Find("Sprites/Default"));

        if (ustKapakRenderer == null)
        {
            GameObject ust = new GameObject("GozKapagi_Ust");
            ust.transform.SetParent(transform, false);

            ustKapakRenderer = ust.AddComponent<SpriteRenderer>();
            ustKapakRenderer.sprite = ustKapakSprite;
            ustKapakRenderer.material = kapakMateryali;
            ustKapakRenderer.sortingOrder = kapakSortingOrder;
            ustKapakRenderer.enabled = false;
        }

        if (altKapakRenderer == null)
        {
            GameObject alt = new GameObject("GozKapagi_Alt");
            alt.transform.SetParent(transform, false);

            altKapakRenderer = alt.AddComponent<SpriteRenderer>();
            altKapakRenderer.sprite = altKapakSprite;
            altKapakRenderer.material = kapakMateryali;
            altKapakRenderer.sortingOrder = kapakSortingOrder;
            altKapakRenderer.enabled = false;
        }
    }

    void PlanlaSonrakiGozKapama()
    {
        float minS = Mathf.Max(
            2f,
            Mathf.Min(gozKapamaAraligi.x, gozKapamaAraligi.y)
        );

        float maxS = Mathf.Max(
            minS + 1.5f,
            Mathf.Max(gozKapamaAraligi.x, gozKapamaAraligi.y)
        );

        float carpan =
            (dusukCanYogunlugu > 0.25f || dusmanBaskiYogunlugu > 0.55f)
            ? 0.65f
            : 1f;

        sonrakiGozKapamaZamani =
            Time.unscaledTime + Random.Range(minS, maxS) * carpan;
    }

    public void TetikleGozKapama()
    {
        if (!gozKapamaAktif || gozKapaniyor) return;

        if (aktifGozKapama != null)
            StopCoroutine(aktifGozKapama);

        aktifGozKapama = StartCoroutine(GozKapamaRoutini());
    }

    IEnumerator GozKapamaRoutini()
    {
        gozKapaniyor = true;

        HazirlaGozKapaklari();

        float toplamSure = Mathf.Max(0.14f, kapamaSuresi);
        float kapanmaSure = toplamSure * 0.44f;
        float acilmaSure = toplamSure * 0.56f;

        float t = 0f;

        while (t < kapanmaSure)
        {
            t += Time.unscaledDeltaTime;

            float oran = Mathf.SmoothStep(
                0f,
                kapakKapanmaOrani,
                Mathf.Clamp01(t / kapanmaSure)
            );

            GuncelleKapakPozisyonlari(oran);
            yield return null;
        }

        t = 0f;

        while (t < acilmaSure)
        {
            t += Time.unscaledDeltaTime;

            float oran = Mathf.SmoothStep(
                kapakKapanmaOrani,
                0f,
                Mathf.Clamp01(t / acilmaSure)
            );

            GuncelleKapakPozisyonlari(oran);
            yield return null;
        }

        GuncelleKapakPozisyonlari(0f);

        if (ustKapakRenderer != null)
            ustKapakRenderer.enabled = false;

        if (altKapakRenderer != null)
            altKapakRenderer.enabled = false;

        gozKapaniyor = false;
        aktifGozKapama = null;

        PlanlaSonrakiGozKapama();
    }

    void GuncelleKapakPozisyonlari(float kapanmaOrani)
    {
        if (cam == null ||
            ustKapakRenderer == null ||
            altKapakRenderer == null)
            return;

        bool aktif = kapanmaOrani > 0.005f;

        ustKapakRenderer.enabled = aktif;
        altKapakRenderer.enabled = aktif;

        if (!aktif) return;

        float orthoH = cam.orthographicSize;
        float ekranGenisligi = orthoH * 2f * cam.aspect * 1.4f;
        float tekKapakYuksekligi = orthoH * kapanmaOrani;

        ustKapakRenderer.sortingOrder = kapakSortingOrder;
        altKapakRenderer.sortingOrder = kapakSortingOrder;

        ustKapakRenderer.transform.localPosition =
            new Vector3(0f, orthoH + 0.05f, 1.2f);

        ustKapakRenderer.transform.localScale =
            new Vector3(ekranGenisligi, tekKapakYuksekligi, 1f);

        altKapakRenderer.transform.localPosition =
            new Vector3(0f, -orthoH - 0.05f, 1.2f);

        altKapakRenderer.transform.localScale =
            new Vector3(ekranGenisligi, tekKapakYuksekligi, 1f);
    }

    public void HasarTepkisi(float sure = 0.12f, float siddet = 0.14f)
    {
        darbeAtmosferEtki = 1f;
        ferahlamaEtki = 0f;
        Sars(sure, siddet);
    }

    public void FerahlamaTepkisi(float guc = 0.35f)
    {
        ferahlamaEtki = Mathf.Max(
            ferahlamaEtki,
            Mathf.Clamp01(guc)
        );
    }

    public void Sars(float sure = 0.16f, float siddet = 0.28f)
    {
        darbeAtmosferEtki = 1f;

        if (!SettingsManager.EkranSarsintisiAcik)
            return;

        if (aktifSarsinti != null)
            StopCoroutine(aktifSarsinti);

        aktifSarsinti = StartCoroutine(
            SarsintiRoutini(sure, siddet, Vector2.zero)
        );
    }

    public void YonluSars(
    Vector2 darbeYonu,
    float sure = 0.14f,
    float siddet = 0.32f)
    {
        darbeAtmosferEtki = 1f;

        if (!SettingsManager.EkranSarsintisiAcik)
            return;

        if (aktifSarsinti != null)
            StopCoroutine(aktifSarsinti);

        aktifSarsinti = StartCoroutine(
            SarsintiRoutini(sure, siddet, darbeYonu.normalized)
        );
    }

    IEnumerator SarsintiRoutini(float sure, float siddet, Vector2 yon)
    {
        sure = Mathf.Max(0.01f, sure);
        siddet = Mathf.Max(0f, siddet);

        float gecen = 0f;

        while (gecen < sure)
        {
            gecen += Time.unscaledDeltaTime;

            float azalma = 1f - Mathf.Clamp01(gecen / sure);
            azalma *= azalma;

            if (yon != Vector2.zero)
            {
                float salinim = Mathf.Sin(gecen * 65f);

                sarsintiOfseti =
                    (Vector3)(yon * salinim * siddet * azalma);
            }
            else
            {
                sarsintiOfseti =
                    (Vector3)(Random.insideUnitCircle * siddet * azalma);
            }

            yield return null;
        }

        sarsintiOfseti = Vector3.zero;
        aktifSarsinti = null;
    }

    void HesaplaDusukCan()
    {
        dusukCanYogunlugu = 0f;

        if (canKaynagi == null || !canAlanlariHazir)
            return;

        try
        {
            if (!canKaynagi || mevcutCanField == null || maxCanField == null)
                return;

            float mevcut = System.Convert.ToSingle(
                mevcutCanField.GetValue(canKaynagi)
            );

            float max = Mathf.Max(
                1f,
                System.Convert.ToSingle(maxCanField.GetValue(canKaynagi))
            );

            float oran = Mathf.Clamp01(mevcut / max);

            if (oran <= dusukCanEsigi && dusukCanEsigi > 0.001f)
            {
                float dalga =
                    0.5f + 0.5f * Mathf.Sin(
                        Time.unscaledTime * 3.2f * Mathf.PI
                    );

                dusukCanYogunlugu = Mathf.Clamp01(
                    (1f - oran / dusukCanEsigi) *
                    (0.45f + 0.55f * dalga)
                );
            }
        }
        catch
        {
            canAlanlariHazir = false;
            dusukCanYogunlugu = 0f;
        }
    }

    void HesaplaDusmanBaskisi()
    {
        if (!dusmanBaskisiAktif)
        {
            dusmanBaskiYogunlugu = 0f;
            return;
        }

        if (Time.unscaledTime < sonrakiDusmanTaramaZamani)
            return;

        sonrakiDusmanTaramaZamani = Time.unscaledTime + 0.35f;

        GameObject[] dusmanlar;

        try
        {
            dusmanlar = GameObject.FindGameObjectsWithTag(dusmanTagi);
        }
        catch (UnityException)
        {
            dusmanBaskiYogunlugu = 0f;
            return;
        }

        int sayi = dusmanlar != null ? dusmanlar.Length : 0;

        float kalabalikOrani = Mathf.Clamp01(
            (float)sayi / Mathf.Max(1, yogunDusmanEsigi)
        );

        float yakinlikOrani = 0f;

        if (hedef != null && sayi > 0)
        {
            float enYakinMesafe = float.MaxValue;
            Vector3 pPos = hedef.position;

            for (int i = 0; i < dusmanlar.Length; i++)
            {
                if (dusmanlar[i] == null) continue;

                float d = Vector2.Distance(
                    pPos,
                    dusmanlar[i].transform.position
                );

                if (d < enYakinMesafe)
                    enYakinMesafe = d;
            }

            if (enYakinMesafe < yakinTehlikeMesafesi &&
                yakinTehlikeMesafesi > 0.01f)
            {
                yakinlikOrani =
                    1f - (enYakinMesafe / yakinTehlikeMesafesi);
            }
        }

        dusmanBaskiYogunlugu = Mathf.Clamp01(
            kalabalikOrani * 0.55f +
            yakinlikOrani * 0.65f
        );
    }

    void GuncelleAtmosfer()
    {
        if (testKisaYoluAktif && Input.GetKeyDown(KeyCode.F9))
            TetikleGozKapama();

        HesaplaDusukCan();
        HesaplaDusmanBaskisi();

        if (gozKapamaAktif &&
            !gozKapaniyor &&
            Time.unscaledTime >= sonrakiGozKapamaZamani)
        {
            TetikleGozKapama();
        }

        darbeAtmosferEtki = Mathf.MoveTowards(
            darbeAtmosferEtki,
            0f,
            atmosferGecisHizi * Time.unscaledDeltaTime
        );

        ferahlamaEtki = Mathf.MoveTowards(
            ferahlamaEtki,
            0f,
            atmosferGecisHizi * 0.8f * Time.unscaledDeltaTime
        );

        float baskiKatkisi =
            dusmanBaskiYogunlugu * maxBaskiKararmasi;

        float toplamEtki = Mathf.Clamp01(
            darbeAtmosferEtki +
            dusukCanYogunlugu * 0.65f +
            dusmanBaskiYogunlugu * 0.35f -
            ferahlamaEtki * 0.25f
        );

        if (globalIsik2D != null)
        {
            float hedefIsik = Mathf.Lerp(
                normalIsikSiddeti,
                darbeIsikSiddeti,
                Mathf.Clamp01(toplamEtki - ferahlamaEtki * 0.2f)
            );

            globalIsik2D.intensity = Mathf.Lerp(
                globalIsik2D.intensity,
                hedefIsik,
                atmosferGecisHizi * 2f * Time.unscaledDeltaTime
            );
        }

        if (hariciKaranlikMaskesiAktif)
        {
            if (kararmaRenderer != null)
                kararmaRenderer.enabled = false;

            if (vignette != null)
            {
                vignette.intensity.overrideState = true;
                vignette.intensity.value = 0f;
            }
        }
        else
        {
            if (kararmaRenderer != null)
            {
                KararmaKatmaniniHizala();

                if (kararmaRenderer.enabled)
                {
                    float hedefAlfa = Mathf.Clamp01(
                        tabanKenarKararmasi +
                        baskiKatkisi +
                        darbeAtmosferEtki * 0.02f -
                        ferahlamaEtki * 0.05f
                    );

                    Color c = kararmaRenderer.color;

                    kararmaRenderer.color = new Color(
                        0f,
                        0f,
                        0f,
                        Mathf.Lerp(
                            c.a,
                            hedefAlfa,
                            atmosferGecisHizi * 2.5f * Time.unscaledDeltaTime
                        )
                    );
                }
            }

            if (vignette != null)
            {
                vignette.color.overrideState = true;
                vignette.color.value = Color.black;

                vignette.smoothness.overrideState = true;
                vignette.smoothness.value = vinyetYumusakligi;

                vignette.intensity.overrideState = true;

                float hedefVig = Mathf.Clamp01(
                    tabanKenarKararmasi * 0.95f +
                    baskiKatkisi +
                    toplamEtki * 0.05f
                );

                vignette.intensity.value = Mathf.Lerp(
                    vignette.intensity.value,
                    hedefVig,
                    atmosferGecisHizi * 2.5f * Time.unscaledDeltaTime
                );
            }

            if (colorAdjustments != null &&
                colorAdjustments.saturation.overrideState)
            {
                float hedefDoygunluk = Mathf.Lerp(
                    -20f,
                    -38f,
                    Mathf.Clamp01(toplamEtki - ferahlamaEtki * 0.3f)
                );

                colorAdjustments.saturation.value = Mathf.Lerp(
                    colorAdjustments.saturation.value,
                    hedefDoygunluk,
                    atmosferGecisHizi * Time.unscaledDeltaTime
                );
            }
        }

        if (kulSistemi != null)
        {
            if (kulSistemi.gameObject.activeSelf != kenarKuluAktif)
                kulSistemi.gameObject.SetActive(kenarKuluAktif);

            if (kenarKuluAktif)
            {
                KulAyarlariniUygula(false);

                if (!kulSistemi.isPlaying)
                    kulSistemi.Play();

                ParticleSystemRenderer renderer =
                    kulSistemi.GetComponent<ParticleSystemRenderer>();

                if (renderer != null)
                {
                    if (hariciKaranlikMaskesiAktif &&
                        SortingLayerExists(hariciKaranlikSortingLayer))
                        renderer.sortingLayerName = hariciKaranlikSortingLayer;
                    else if (!hariciKaranlikMaskesiAktif)
                        renderer.sortingLayerName = "Default";

                    renderer.sortingOrder = hariciKaranlikMaskesiAktif
                        ? Mathf.Max(kulSortingOrder, hariciKaranlikSortingOrder + 1)
                        : kulSortingOrder;
                }
            }
        }
        else if (kenarKuluAktif)
        {
            HazirlaKenarKulu();
        }

    }

    void LateUpdate()
    {
        if (!SettingsManager.EkranSarsintisiAcik &&
    aktifSarsinti != null)
        {
            StopCoroutine(aktifSarsinti);
            aktifSarsinti = null;
            sarsintiOfseti = Vector3.zero;
        }
        GuncelleAtmosfer();

        if (hedef == null)
        {
            HedefiBul();

            if (hedef == null)
                return;

            hedefRb = hedef.GetComponent<Rigidbody2D>();

            if (canKaynagi == null)
                canKaynagi = hedef.GetComponent<MonoBehaviour>();

            HazirlaCanAlanlari();
        }

        if (hedefRb == null)
            hedefRb = hedef.GetComponent<Rigidbody2D>();

        Vector3 hedefOnGorus = Vector3.zero;

        if (hedefRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            Vector2 hiz = hedefRb.linearVelocity;
#else
            Vector2 hiz = hedefRb.velocity;
#endif

            if (hiz.sqrMagnitude > 0.1f)
                hedefOnGorus = (Vector3)(hiz.normalized * onGorusMesafesi);
        }

        anlikOnGorus = Vector3.Lerp(
            anlikOnGorus,
            hedefOnGorus,
            onGorusHizi * Time.deltaTime
        );

        Vector3 hamHedefPos = Sinirla(
            hedef.position + mesafe + anlikOnGorus
        );

        Vector3 mevcutTemelPos = transform.position - sarsintiOfseti;

        Vector3 yeniPos = Vector3.SmoothDamp(
            mevcutTemelPos,
            hamHedefPos,
            ref takipHiziReferansi,
            Mathf.Max(0.001f, yumusaklikSuresi)
        );

        Vector3 finalPos = yeniPos + sarsintiOfseti;

        if (sinirlariKullan)
        {
            Vector3 sinirliFinal = Sinirla(finalPos);
            finalPos.x = sinirliFinal.x;
            finalPos.y = sinirliFinal.y;
        }

        transform.position = finalPos;
    }

    Vector3 Sinirla(Vector3 pozisyon)
    {
        if (!sinirlariKullan || cam == null)
            return pozisyon;

        float dikeyYariBoy = cam.orthographicSize;
        float yatayYariBoy = dikeyYariBoy * cam.aspect;

        float minX = minArenaSiniri.x + yatayYariBoy;
        float maxX = maxArenaSiniri.x - yatayYariBoy;

        float minY = minArenaSiniri.y + dikeyYariBoy;
        float maxY = maxArenaSiniri.y - dikeyYariBoy;

        pozisyon.x = minX > maxX
            ? (minArenaSiniri.x + maxArenaSiniri.x) * 0.5f
            : Mathf.Clamp(pozisyon.x, minX, maxX);

        pozisyon.y = minY > maxY
            ? (minArenaSiniri.y + maxArenaSiniri.y) * 0.5f
            : Mathf.Clamp(pozisyon.y, minY, maxY);

        return pozisyon;
    }

    void OnDisable()
    {
        if (aktifSarsinti != null)
        {
            StopCoroutine(aktifSarsinti);
            aktifSarsinti = null;
        }

        if (aktifGozKapama != null)
        {
            StopCoroutine(aktifGozKapama);
            aktifGozKapama = null;
        }

        sarsintiOfseti = Vector3.zero;
        gozKapaniyor = false;
    }

    void OnDestroy()
    {
        if (hariciKaranlikMaskesiAktif)
            HariciKaranlikMaskesiniDevreDisiBirak();

        if (Instance == this)
            Instance = null;

        if (oncekiIsikDegeriKaydedildi && globalIsik2D != null)
            globalIsik2D.intensity = sonNormalIsik;

        if (kararmaSprite != null)
            Destroy(kararmaSprite);

        if (ustKapakSprite != null)
            Destroy(ustKapakSprite);

        if (altKapakSprite != null)
            Destroy(altKapakSprite);

        if (kararmaDokusu != null)
            Destroy(kararmaDokusu);

        if (kulPartikulDokusu != null)
            Destroy(kulPartikulDokusu);

        if (kapakDokusu != null)
            Destroy(kapakDokusu);

        if (kulMateryali != null)
            Destroy(kulMateryali);

        if (kapakMateryali != null)
            Destroy(kapakMateryali);
    }

    private void OnDrawGizmosSelected()
    {
        if (!sinirlariKullan) return;

        Gizmos.color = Color.yellow;

        Vector3 merkez = new Vector3(
            (minArenaSiniri.x + maxArenaSiniri.x) * 0.5f,
            (minArenaSiniri.y + maxArenaSiniri.y) * 0.5f,
            0f
        );

        Vector3 boyut = new Vector3(
            maxArenaSiniri.x - minArenaSiniri.x,
            maxArenaSiniri.y - minArenaSiniri.y,
            0f
        );

        Gizmos.DrawWireCube(merkez, boyut);
    }
}
