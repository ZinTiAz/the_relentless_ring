using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MiniBossProjectile : MonoBehaviour
{
    public enum GorselTuru
    {
        AgirGolgeOrb,
        KeskinDiken,
        KanIgnesi,
        KanDamla,
        YarikKuresi,
        RuhParcasi
    }

    public enum HareketTuru
    {
        Duz,
        Takipli,
        PatronEtrafindaDonupFirla,
        Gezgin
    }

    [Header("Mermi Ayarlarý")]
    public float speed = 10.5f;
    public float damage = 18f;
    public float knockbackForce = 2.5f;
    public float maxLifeTime = 4.5f;
    public float impactDestroyDelay = 0.35f;

    [Tooltip("Mermi sprite'ý varsayýlan olarak sola bakýyorsa true yapýn")]
    public bool spriteSolaDonuk = false;


    // =========================================================
    // GORSEL AYARLARI
    // =========================================================

    [Header("Gölge Enerjisi - Uçuþ Görselleri")]
    public bool gelismisGorselAktif = true;

    [Tooltip("Boþ býrakýlýrsa prefabýn mevcut Sorting Layer'ý korunur.")]
    public string gorselSortingLayerAdi = "";

    public int minimumSortingOrder = 12;

    public Color enerjiAnaRengi =
        new Color(0.34f, 0.20f, 0.48f, 0.88f);

    public Color enerjiVurguRengi =
        new Color(0.72f, 0.34f, 0.57f, 0.92f);

    public Color enerjiPariltiRengi =
        new Color(0.62f, 0.42f, 0.78f, 0.26f);

    [Range(0f, 4f)]
    public int orbitParcaSayisi = 3;

    public float orbitYaricapi = 0.24f;
    public float enerjiHalkasiYaricapi = 0.32f;
    public float enerjiHalkasiDonusHizi = 190f;
    public float izSuresi = 0.16f;
    public float izKalinligi = 0.22f;


    // =========================================================
    // CARPMA EFEKTI
    // =========================================================

    [Header("Çarpma Efekti")]
    public bool carpismaHalkasiAktif = true;
    public float carpismaEfektiSuresi = 0.24f;
    public float carpismaHalkasiMaxYaricap = 0.62f;

    public Color carpismaDisRengi =
        new Color(0.69f, 0.43f, 0.76f, 0.78f);

    public Color carpismaIcRengi =
        new Color(0.76f, 0.30f, 0.54f, 0.72f);


    // =========================================================
    // DOGAL CARPMA SACILMASI
    // =========================================================

    [Header("Doðal Çarpma Saçýlmasý")]
    public bool dogalSacilmaAktif = true;

    [Range(0, 24)]
    public int sacilmaAdedi = 8;

    [Range(0f, 1f)]
    public float sacilmaGeriSekme = 0.65f;

    public float minSacilmaHizi = 2.2f;
    public float maxSacilmaHizi = 6.8f;
    public float sacilmaSuruklenme = 11f;
    public float sacilmaOmru = 0.24f;
    public float minParcacikBoyutu = 0.05f;
    public float maxParcacikBoyutu = 0.13f;
    public float merkezPariltiSuresi = 0.07f;

    public Color sacilmaAnaRenk =
        new Color(0.76f, 0.28f, 0.54f, 0.92f);

    public Color sacilmaIkinciRenk =
        new Color(0.48f, 0.34f, 0.72f, 0.88f);

    public Sprite sacilmaSprite;
    public GameObject ozelSacilmaPrefab;


    // =========================================================
    // SESLER
    // =========================================================

    [Header("Mini Boss Mermi Sesleri")]

    [Tooltip("Normal mermi çarpma sesi.")]
    public string carpmaSesAdi = "miniboss_mermi_isabet";

    [Tooltip("Patlayýcý mermi patlama sesi.")]
    public string patlamaSesAdi = "miniboss_mermi_patlama";

    [Tooltip("Patlayýcý merminin parçalanma sesi.")]
    public string parcalanmaSesAdi = "miniboss_mermi_parcalanma";


    [Header("Mermi Ses Seviyeleri")]

    [Range(0f, 1f)]
    public float carpmaSesSeviyesi = 0.55f;

    [Range(0f, 1f)]
    public float patlamaSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float parcalanmaSesSeviyesi = 0.55f;


    [Header("Mermi Ses Tekrar Kontrolü")]

    [Tooltip("Ayný anda çarpan mermilerin seslerini sýnýrlar.")]
    [Min(0f)]
    public float carpmaSesTekrarAraligi = 0.075f;

    [Tooltip("Ayný anda patlayan mermilerin seslerini sýnýrlar.")]
    [Min(0f)]
    public float patlamaSesTekrarAraligi = 0.10f;

    [Tooltip("Parçalanma sesini yalnýzca ana patlayýcý mermi çalar.")]
    public bool parcalanmaSesiAktif = true;


    // =========================================================
    // DAHILI VERILER
    // =========================================================

    private Vector2 moveDir = Vector2.right;

    private bool launched;
    private float lifeTimer;
    private bool hasHit;
    private bool hasImpact;

    private Animator anim;
    private Rigidbody2D rb;

    private Collider2D[] projectileColliders;
    private SpriteRenderer projRenderer;

    // Mermiye ait ek görsel katmanlar.
    private Transform visualRoot;
    private SpriteRenderer glowRenderer;
    private SpriteRenderer coreRenderer;
    private SpriteRenderer styleGlyphRenderer;

    private LineRenderer energyRing;
    private TrailRenderer trailRenderer;

    private Transform[] orbitTransforms;
    private SpriteRenderer[] orbitRenderers;

    private float visualTimer;

    private GorselTuru activeVisualStyle =
        GorselTuru.AgirGolgeOrb;

    private int activeSortingLayer;
    private int activeSortingOrder;

    private Color originalProjectileColor = Color.white;


    // =========================================================
    // SES ZAMANLAMASI
    // =========================================================

    // Tüm MiniBossProjectile örnekleri arasýnda ortak ses sýnýrý.
    private static float sonrakiCarpmaSesZamani;
    private static float sonrakiPatlamaSesZamani;
    private static float sonrakiParcalanmaSesZamani;


    // =========================================================
    // TAKIP VE YORUNGE HAREKETI
    // =========================================================

    [Header("Takip ve Yörünge Hareketi")]
    public float varsayilanTakipDonusHizi = 62f;

    [Tooltip("Takipli mermiler bu süre sonunda düz uçuþa geçer.")]
    public float takipAktifSuresi = 1.10f;

    private HareketTuru activeMovement =
        HareketTuru.Duz;

    private Transform homingTarget;

    private float homingTurnSpeed;
    private float homingDelay;
    private float homingTimer;

    private Transform orbitCenter;

    private float orbitDuration;
    private float orbitElapsed;
    private float orbitRadius;
    private float orbitAngle;
    private float orbitAngularSpeed;

    private Vector2 orbitReleaseDirection = Vector2.right;

    private bool orbiting;


    // =========================================================
    // PATLAMA / PARCALANMA / GEZGIN HAREKET
    // =========================================================

    [Header("Patlama / Parçalanma / Gezgin Hareket")]
    public float varsayilanPatlamaYaricapi = 1.55f;
    public float varsayilanPatlamaHasarCarpani = 0.82f;
    public int varsayilanParcaSayisi = 4;

    private bool explosiveOnImpact;
    private bool detonateOnExpiry;
    private bool splitOnImpact;
    private bool explosionDamageApplied;
    private bool fragmentChild;

    private float explosionRadius;
    private float explosionDamageMultiplier;

    private int explosionFragmentCount;

    private float fuseTime = -1f;
    private float fuseTimer;

    private float wanderAmplitude;
    private float wanderFrequency;
    private float wanderTimer;
    private float wanderPhase;

    private Vector2 wanderBaseDirection = Vector2.right;


    // =========================================================
    // STATIK GORSELLER
    // =========================================================

    private static Sprite cachedFallbackSprite;
    private static Sprite cachedGlowSprite;
    private static Sprite cachedCoreSprite;
    private static Material cachedFallbackMat;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        projectileColliders =
            GetComponentsInChildren<Collider2D>(true);

        projRenderer = GetComponent<SpriteRenderer>();

        if (projRenderer == null)
        {
            projRenderer =
                GetComponentInChildren<SpriteRenderer>(true);
        }

        if (projRenderer != null)
            originalProjectileColor = projRenderer.color;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            rb.interpolation =
                RigidbodyInterpolation2D.Interpolate;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;
        }

        EnsureFallbackAssets();

        CacheAnimatorParameters();

        if (gelismisGorselAktif)
            SetupProjectileVisuals();
    }


    // =========================================================
    // SES CALMA
    // =========================================================

    private void MermiSesiCal(
        string sesAdi,
        float sesSeviyesi,
        ref float sonrakiSesZamani,
        float tekrarAraligi)
    {
        if (
            AudioManager.Instance == null ||
            string.IsNullOrEmpty(sesAdi) ||
            sesSeviyesi <= 0f
        )
            return;

        if (Time.time < sonrakiSesZamani)
            return;

        AudioManager.Instance.PlaySFX(
            sesAdi,
            Mathf.Clamp01(sesSeviyesi)
        );

        sonrakiSesZamani =
            Time.time + Mathf.Max(0f, tekrarAraligi);
    }


    private void CarpmaSesiniCal()
    {
        // Parçalar çok sayýda olduðunda tek tek çarpma sesi çýkarmaz.
        if (fragmentChild)
            return;

        MermiSesiCal(
            carpmaSesAdi,
            carpmaSesSeviyesi,
            ref sonrakiCarpmaSesZamani,
            carpmaSesTekrarAraligi
        );
    }


    private void PatlamaSesiniCal()
    {
        if (fragmentChild)
            return;

        MermiSesiCal(
            patlamaSesAdi,
            patlamaSesSeviyesi,
            ref sonrakiPatlamaSesZamani,
            patlamaSesTekrarAraligi
        );
    }


    private void ParcalanmaSesiniCal()
    {
        if (!parcalanmaSesiAktif || fragmentChild)
            return;

        MermiSesiCal(
            parcalanmaSesAdi,
            parcalanmaSesSeviyesi,
            ref sonrakiParcalanmaSesZamani,
            0.08f
        );
    }


    // =========================================================
    // YEDEK GORSEL KAYNAKLAR
    // =========================================================

    private static void EnsureFallbackAssets()
    {
        if (cachedFallbackSprite == null)
            cachedFallbackSprite = CreateShardSprite();

        if (cachedGlowSprite == null)
            cachedGlowSprite = CreateGlowSprite();

        if (cachedCoreSprite == null)
            cachedCoreSprite = CreateCoreSprite();

        if (cachedFallbackMat == null)
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
                cachedFallbackMat = new Material(shader);
        }
    }


    private static Sprite CreateGlowSprite()
    {
        const int size = 64;

        Texture2D texture =
            new Texture2D(
                size,
                size,
                TextureFormat.RGBA32,
                false
            );

        texture.name = "MiniBossProjectile_SoftGlow";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;

        Color[] pixels = new Color[size * size];

        float center = (size - 1) * 0.5f;
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - center) / half;
                float ny = (y - center) / half;

                float distance =
                    Mathf.Sqrt(nx * nx + ny * ny);

                float alpha =
                    Mathf.Pow(
                        Mathf.Clamp01(1f - distance),
                        2.1f
                    ) * 0.9f;

                pixels[y * size + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);

        Sprite result = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            32f
        );

        result.name = "MiniBossProjectile_SoftGlowSprite";

        return result;
    }


    private static Sprite CreateCoreSprite()
    {
        const int size = 32;

        Texture2D texture =
            new Texture2D(
                size,
                size,
                TextureFormat.RGBA32,
                false
            );

        texture.name = "MiniBossProjectile_Core";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;

        Color[] pixels = new Color[size * size];

        float center = (size - 1) * 0.5f;
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - center) / half;
                float ny = (y - center) / half;

                float distance =
                    Mathf.Sqrt(nx * nx + ny * ny);

                float alpha =
                    Mathf.Clamp01((1f - distance) * 9f);

                pixels[y * size + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);

        Sprite result = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            32f
        );

        result.name = "MiniBossProjectile_CoreSprite";

        return result;
    }


    private static Sprite CreateShardSprite()
    {
        const int width = 32;
        const int height = 48;

        Texture2D texture =
            new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false
            );

        texture.name = "MiniBossProjectile_EnergyShard";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;

        Color[] pixels = new Color[width * height];

        float cx = (width - 1) * 0.5f;
        float cy = (height - 1) * 0.5f;

        float hx = width * 0.5f;
        float hy = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float nx = Mathf.Abs((x - cx) / hx);
                float ny = Mathf.Abs((y - cy) / hy);

                float shape =
                    1f - (nx * 1.25f + ny * 0.92f);

                float alpha =
                    Mathf.Clamp01(shape * 7f);

                alpha *= Mathf.Lerp(0.7f, 1f, 1f - ny);

                pixels[y * width + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);

        Sprite result = Sprite.Create(
            texture,
            new Rect(0, 0, width, height),
            new Vector2(0.5f, 0.5f),
            32f
        );

        result.name = "MiniBossProjectile_EnergyShardSprite";

        return result;
    }


    // =========================================================
    // ANIMATOR PARAMETRELERI
    // =========================================================

    private void CacheAnimatorParameters()
    {
        hasImpact = false;

        if (
            anim == null ||
            anim.runtimeAnimatorController == null
        )
            return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (
                param.name == "Impact" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
            {
                hasImpact = true;
                break;
            }
        }
    }


    // =========================================================
    // MERMI GORSELLERINI HAZIRLA
    // =========================================================

    private void SetupProjectileVisuals()
    {
        int sortingLayer =
            projRenderer != null
            ? projRenderer.sortingLayerID
            : 0;

        if (!string.IsNullOrWhiteSpace(gorselSortingLayerAdi))
        {
            foreach (SortingLayer layer in SortingLayer.layers)
            {
                if (layer.name == gorselSortingLayerAdi)
                {
                    sortingLayer = layer.id;
                    break;
                }
            }
        }

        int sortingOrder =
            Mathf.Max(
                minimumSortingOrder,
                projRenderer != null
                    ? projRenderer.sortingOrder
                    : 0
            );

        activeSortingLayer = sortingLayer;
        activeSortingOrder = sortingOrder;

        // Prefabýn gerçek SpriteRenderer'ý kapatýlmaz.
        if (projRenderer != null)
        {
            projRenderer.enabled = true;
            projRenderer.sortingLayerID = sortingLayer;
            projRenderer.sortingOrder = sortingOrder + 2;
        }

        GameObject root =
            new GameObject("Projectile_EnergyVisuals");

        visualRoot = root.transform;

        visualRoot.SetParent(transform, false);
        visualRoot.localPosition = Vector3.zero;
        visualRoot.localRotation = Quaternion.identity;
        visualRoot.localScale = Vector3.one;

        GameObject glowObject =
            new GameObject("Soft_Purple_Aura");

        glowObject.transform.SetParent(visualRoot, false);

        glowRenderer =
            glowObject.AddComponent<SpriteRenderer>();

        glowRenderer.sprite = cachedGlowSprite;
        glowRenderer.color = enerjiPariltiRengi;
        glowRenderer.sortingLayerID = sortingLayer;
        glowRenderer.sortingOrder = sortingOrder - 3;

        if (cachedFallbackMat != null)
            glowRenderer.sharedMaterial = cachedFallbackMat;

        glowObject.transform.localScale =
            Vector3.one * 0.72f;

        if (projRenderer == null || projRenderer.sprite == null)
        {
            GameObject coreObject =
                new GameObject("Energy_Core");

            coreObject.transform.SetParent(visualRoot, false);

            coreRenderer =
                coreObject.AddComponent<SpriteRenderer>();

            coreRenderer.sprite = cachedCoreSprite;
            coreRenderer.color = enerjiVurguRengi;
            coreRenderer.sortingLayerID = sortingLayer;
            coreRenderer.sortingOrder = sortingOrder + 2;

            if (cachedFallbackMat != null)
                coreRenderer.sharedMaterial = cachedFallbackMat;

            coreObject.transform.localScale =
                Vector3.one * 0.22f;
        }

        GameObject glyphObject =
            new GameObject("Procedural_Shard_Overlay");

        glyphObject.transform.SetParent(visualRoot, false);

        styleGlyphRenderer =
            glyphObject.AddComponent<SpriteRenderer>();

        styleGlyphRenderer.sprite = cachedFallbackSprite;
        styleGlyphRenderer.enabled = false;
        styleGlyphRenderer.sortingLayerID = sortingLayer;
        styleGlyphRenderer.sortingOrder = sortingOrder + 3;

        styleGlyphRenderer.color =
            new Color(0.72f, 0.56f, 0.90f, 0.92f);

        if (cachedFallbackMat != null)
            styleGlyphRenderer.sharedMaterial = cachedFallbackMat;

        glyphObject.transform.localScale =
            new Vector3(0.12f, 0.25f, 1f);

        GameObject ringObject =
            new GameObject("Rotating_Energy_Ring");

        ringObject.transform.SetParent(visualRoot, false);

        energyRing =
            ringObject.AddComponent<LineRenderer>();

        energyRing.useWorldSpace = false;
        energyRing.loop = true;
        energyRing.positionCount = 36;
        energyRing.startWidth = 0.025f;
        energyRing.endWidth = 0.025f;
        energyRing.startColor = enerjiAnaRengi;
        energyRing.endColor = enerjiAnaRengi;
        energyRing.sortingLayerID = sortingLayer;
        energyRing.sortingOrder = sortingOrder - 1;

        if (cachedFallbackMat != null)
            energyRing.sharedMaterial = cachedFallbackMat;

        UpdateLocalRing(
            energyRing,
            enerjiHalkasiYaricapi,
            0.72f
        );

        trailRenderer = GetComponent<TrailRenderer>();

        if (trailRenderer == null)
            trailRenderer = gameObject.AddComponent<TrailRenderer>();

        trailRenderer.time = Mathf.Max(0.04f, izSuresi);
        trailRenderer.minVertexDistance = 0.025f;
        trailRenderer.startWidth = Mathf.Max(0.04f, izKalinligi);
        trailRenderer.endWidth = 0.008f;

        trailRenderer.widthCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(1f, 0f)
        );

        trailRenderer.sortingLayerID = sortingLayer;
        trailRenderer.sortingOrder = sortingOrder - 2;

        if (cachedFallbackMat != null)
            trailRenderer.sharedMaterial = cachedFallbackMat;

        trailRenderer.emitting = false;
        trailRenderer.Clear();

        int shardCount =
            Mathf.Clamp(orbitParcaSayisi, 0, 4);

        orbitTransforms = new Transform[shardCount];
        orbitRenderers = new SpriteRenderer[shardCount];

        for (int i = 0; i < shardCount; i++)
        {
            GameObject shardObject =
                new GameObject("Orbit_Energy_Shard_" + i);

            shardObject.transform.SetParent(visualRoot, false);

            SpriteRenderer shardRenderer =
                shardObject.AddComponent<SpriteRenderer>();

            shardRenderer.sprite = cachedFallbackSprite;

            shardRenderer.color =
                (i % 2 == 0)
                ? enerjiVurguRengi
                : enerjiAnaRengi;

            shardRenderer.sortingLayerID = sortingLayer;
            shardRenderer.sortingOrder = sortingOrder + 1;

            if (cachedFallbackMat != null)
                shardRenderer.sharedMaterial = cachedFallbackMat;

            shardObject.transform.localScale =
                new Vector3(0.065f, 0.12f, 1f);

            orbitTransforms[i] = shardObject.transform;
            orbitRenderers[i] = shardRenderer;
        }

        visualTimer = Random.Range(0f, 3f);
    }


    // =========================================================
    // HALKA GORSELI
    // =========================================================

    private void UpdateLocalRing(
        LineRenderer line,
        float radius,
        float yScale)
    {
        if (line == null)
            return;

        int count = line.positionCount;

        for (int i = 0; i < count; i++)
        {
            float angle =
                i / (float)count * Mathf.PI * 2f;

            line.SetPosition(
                i,
                new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * yScale,
                    0f
                )
            );
        }
    }


    // =========================================================
    // NORMAL FIRLATMA
    // =========================================================

    public void Launch(
        Vector2 direction,
        float customDamage = -1f)
    {
        LaunchWithStyle(
            direction,
            customDamage,
            GorselTuru.AgirGolgeOrb
        );
    }


    public void LaunchWithStyle(
        Vector2 direction,
        float customDamage,
        GorselTuru style)
    {
        if (hasHit || launched)
            return;

        activeVisualStyle = style;

        activeMovement = HareketTuru.Duz;

        orbiting = false;
        homingTarget = null;
        orbitCenter = null;

        ApplyVisualStyle();

        moveDir =
            direction.sqrMagnitude > 0.001f
            ? direction.normalized
            : Vector2.right;

        if (customDamage > 0f)
            damage = customDamage;

        launched = true;
        lifeTimer = 0f;

        float angle =
            Mathf.Atan2(moveDir.y, moveDir.x) *
            Mathf.Rad2Deg;

        if (spriteSolaDonuk)
            angle += 180f;

        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);

        if (projRenderer != null)
        {
            projRenderer.enabled = true;

            if (
                activeSortingLayer != 0 ||
                !string.IsNullOrWhiteSpace(gorselSortingLayerAdi)
            )
            {
                projRenderer.sortingLayerID =
                    activeSortingLayer;
            }

            projRenderer.sortingOrder =
                Mathf.Max(
                    projRenderer.sortingOrder,
                    activeSortingOrder + 2
                );
        }

        SetProjectileColliders(true);

        if (rb != null)
        {
            rb.simulated = true;
            rb.WakeUp();

#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = moveDir * speed;
#else
            rb.velocity = moveDir * speed;
#endif
        }

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = true;
        }
    }


    // =========================================================
    // TAKIPLI FIRLATMA
    // =========================================================

    public void LaunchHoming(
        Vector2 initialDirection,
        float customDamage,
        GorselTuru style,
        Transform target,
        float turnSpeed = 110f,
        float delay = 0.35f,
        float speedOverride = -1f)
    {
        if (speedOverride > 0f)
            speed = speedOverride;

        LaunchWithStyle(
            initialDirection,
            customDamage,
            style
        );

        activeMovement = HareketTuru.Takipli;

        homingTarget = target;

        homingTurnSpeed =
            Mathf.Clamp(turnSpeed, 20f, 220f);

        homingDelay = Mathf.Max(0f, delay);
        homingTimer = 0f;
    }


    // =========================================================
    // YORUNGE SONRASI FIRLATMA
    // =========================================================

    public void LaunchOrbitThenRelease(
        Vector2 releaseDirection,
        float customDamage,
        GorselTuru style,
        Transform center,
        float startAngle,
        float radius,
        float duration,
        float angularSpeed)
    {
        LaunchWithStyle(
            releaseDirection,
            customDamage,
            style
        );

        if (hasHit || !launched)
            return;

        activeMovement =
            HareketTuru.PatronEtrafindaDonupFirla;

        orbitCenter = center;
        orbitAngle = startAngle;

        orbitRadius =
            Mathf.Max(0.25f, radius);

        orbitDuration =
            Mathf.Clamp(duration, 0.20f, 2.5f);

        orbitAngularSpeed =
            Mathf.Clamp(angularSpeed, 45f, 420f);

        orbitElapsed = 0f;

        orbitReleaseDirection =
            releaseDirection.sqrMagnitude > 0.001f
            ? releaseDirection.normalized
            : Vector2.right;

        orbiting = true;

        SetVelocity(Vector2.zero);
        SetProjectileColliders(false);

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = false;
        }
    }


    // =========================================================
    // GEZGIN FIRLATMA
    // =========================================================

    public void LaunchWandering(
        Vector2 initialDirection,
        float customDamage,
        GorselTuru style,
        float amplitude = 0.45f,
        float frequency = 2.5f,
        float speedOverride = -1f)
    {
        if (speedOverride > 0f)
            speed = speedOverride;

        LaunchWithStyle(
            initialDirection,
            customDamage,
            style
        );

        if (hasHit || !launched)
            return;

        activeMovement = HareketTuru.Gezgin;

        wanderBaseDirection =
            initialDirection.sqrMagnitude > 0.001f
            ? initialDirection.normalized
            : Vector2.right;

        moveDir = wanderBaseDirection;

        wanderAmplitude =
            Mathf.Clamp(amplitude, 0.05f, 1.10f);

        wanderFrequency =
            Mathf.Clamp(frequency, 0.4f, 5f);

        wanderTimer = 0f;

        wanderPhase =
            Random.Range(0f, Mathf.PI * 2f);
    }


    // =========================================================
    // PATLAYICI FIRLATMA
    // =========================================================

    public void LaunchExplosive(
        Vector2 initialDirection,
        float customDamage,
        GorselTuru style,
        float radius = 1.55f,
        int fragmentCount = 4,
        float fuse = 2.2f,
        float explosionDamageScale = 0.82f)
    {
        explosiveOnImpact = true;
        detonateOnExpiry = true;

        splitOnImpact =
            !fragmentChild && fragmentCount > 0;

        explosionRadius =
            Mathf.Clamp(radius, 0.65f, 3.2f);

        explosionDamageMultiplier =
            Mathf.Clamp(explosionDamageScale, 0.25f, 1.2f);

        explosionFragmentCount =
            Mathf.Clamp(fragmentCount, 0, 8);

        fuseTime =
            Mathf.Clamp(fuse, 0.65f, 4.0f);

        fuseTimer = 0f;
        explosionDamageApplied = false;

        LaunchWithStyle(
            initialDirection,
            customDamage,
            style
        );
    }


    // =========================================================
    // HIZ OKUMA
    // =========================================================

    private Vector2 GetVelocity()
    {
        if (rb == null)
            return moveDir * speed;

#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }


    private void SetVelocity(Vector2 velocity)
    {
        if (rb == null)
            return;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }


    // =========================================================
    // COLLIDER KONTROLU
    // =========================================================

    private void SetProjectileColliders(bool enabled)
    {
        if (projectileColliders == null)
            return;

        for (int i = 0; i < projectileColliders.Length; i++)
        {
            if (projectileColliders[i] != null)
                projectileColliders[i].enabled = enabled;
        }
    }


    // =========================================================
    // OZEL HAREKET
    // =========================================================

    private void UpdateSpecialMovement()
    {
        if (
            activeMovement ==
            HareketTuru.PatronEtrafindaDonupFirla &&
            orbiting
        )
        {
            UpdateOrbitMovement();
            return;
        }

        if (activeMovement == HareketTuru.Gezgin)
        {
            wanderTimer += Time.deltaTime;

            Vector2 side =
                new Vector2(
                    -wanderBaseDirection.y,
                    wanderBaseDirection.x
                );

            float sway =
                Mathf.Sin(
                    wanderTimer * wanderFrequency + wanderPhase
                ) * wanderAmplitude;

            Vector2 desired =
                (wanderBaseDirection + side * sway).normalized;

            Vector2 current = GetVelocity();

            if (current.sqrMagnitude < 0.001f)
                current = wanderBaseDirection * speed;

            Vector3 rotated =
                Vector3.RotateTowards(
                    current.normalized,
                    desired,
                    2.6f * Time.deltaTime,
                    0f
                );

            Vector2 nextDirection =
                new Vector2(rotated.x, rotated.y).normalized;

            moveDir = nextDirection;

            SetVelocity(nextDirection * speed);

            float wanderAngle =
                Mathf.Atan2(nextDirection.y, nextDirection.x) *
                Mathf.Rad2Deg;

            if (spriteSolaDonuk)
                wanderAngle += 180f;

            transform.rotation =
                Quaternion.Euler(0f, 0f, wanderAngle);

            return;
        }

        if (
            activeMovement != HareketTuru.Takipli ||
            homingTarget == null
        )
            return;

        homingTimer += Time.deltaTime;

        if (homingTimer < homingDelay)
            return;

        if (
            homingTimer >=
            homingDelay + Mathf.Max(0.25f, takipAktifSuresi)
        )
        {
            activeMovement = HareketTuru.Duz;
            homingTarget = null;
            return;
        }

        Vector2 currentVelocity = GetVelocity();

        if (currentVelocity.sqrMagnitude < 0.001f)
            currentVelocity = moveDir * speed;

        Vector2 toTarget =
            (Vector2)homingTarget.position -
            (Vector2)transform.position;

        if (toTarget.sqrMagnitude < 0.04f)
            return;

        Vector3 rotatedDirection =
            Vector3.RotateTowards(
                currentVelocity.normalized,
                toTarget.normalized,
                homingTurnSpeed * Mathf.Deg2Rad * Time.deltaTime,
                0f
            );

        Vector2 newDirection =
            new Vector2(
                rotatedDirection.x,
                rotatedDirection.y
            ).normalized;

        moveDir = newDirection;

        SetVelocity(newDirection * speed);

        float angle =
            Mathf.Atan2(newDirection.y, newDirection.x) *
            Mathf.Rad2Deg;

        if (spriteSolaDonuk)
            angle += 180f;

        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);
    }


    // =========================================================
    // YORUNGE HAREKETI
    // =========================================================

    private void UpdateOrbitMovement()
    {
        if (orbitCenter == null)
        {
            ReleaseOrbitProjectile();
            return;
        }

        orbitElapsed += Time.deltaTime;

        orbitAngle +=
            orbitAngularSpeed * Time.deltaTime;

        float radians = orbitAngle * Mathf.Deg2Rad;

        Vector2 offset =
            new Vector2(
                Mathf.Cos(radians),
                Mathf.Sin(radians)
            ) * orbitRadius;

        Vector2 orbitPosition =
            (Vector2)orbitCenter.position + offset;

        if (rb != null)
            rb.position = orbitPosition;
        else
            transform.position = orbitPosition;

        SetVelocity(Vector2.zero);

        Vector2 tangent =
            orbitAngularSpeed >= 0f
            ? new Vector2(-offset.y, offset.x).normalized
            : new Vector2(offset.y, -offset.x).normalized;

        float tangentAngle =
            Mathf.Atan2(tangent.y, tangent.x) *
            Mathf.Rad2Deg;

        if (spriteSolaDonuk)
            tangentAngle += 180f;

        transform.rotation =
            Quaternion.Euler(0f, 0f, tangentAngle);

        if (orbitElapsed >= orbitDuration)
            ReleaseOrbitProjectile();
    }


    // =========================================================
    // YORUNGE SONRASI SERBEST BIRAKMA
    // =========================================================

    private void ReleaseOrbitProjectile()
    {
        Vector2 direction = orbitReleaseDirection;

        if (orbitCenter != null)
        {
            Vector2 radial =
                (
                    (Vector2)transform.position -
                    (Vector2)orbitCenter.position
                ).normalized;

            if (radial.sqrMagnitude > 0.001f)
                direction = radial;
        }

        orbiting = false;
        orbitCenter = null;

        activeMovement = HareketTuru.Duz;

        SetProjectileColliders(true);

        direction =
            direction.sqrMagnitude > 0.001f
            ? direction.normalized
            : moveDir;

        moveDir = direction;

        float angle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg;

        if (spriteSolaDonuk)
            angle += 180f;

        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);

        SetVelocity(direction * speed);

        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = true;
        }
    }


    // =========================================================
    // GORSEL STIL
    // =========================================================

    private void ApplyVisualStyle()
    {
        bool heavyOrb =
            activeVisualStyle == GorselTuru.AgirGolgeOrb;

        bool shard =
            activeVisualStyle == GorselTuru.KeskinDiken;

        bool needle =
            activeVisualStyle == GorselTuru.KanIgnesi;

        bool bloodDrop =
            activeVisualStyle == GorselTuru.KanDamla;

        bool riftOrb =
            activeVisualStyle == GorselTuru.YarikKuresi;

        bool spirit =
            activeVisualStyle == GorselTuru.RuhParcasi;

        bool orbLike = heavyOrb || riftOrb;

        if (energyRing != null)
        {
            energyRing.enabled = orbLike;

            energyRing.startWidth =
                riftOrb ? 0.042f : 0.025f;

            energyRing.endWidth =
                riftOrb ? 0.026f : 0.025f;

            Color ringColor = riftOrb
                ? new Color(0.94f, 0.28f, 0.52f, 0.92f)
                : enerjiAnaRengi;

            energyRing.startColor = ringColor;
            energyRing.endColor = ringColor;
        }

        if (styleGlyphRenderer != null)
        {
            styleGlyphRenderer.enabled = !orbLike;

            if (shard)
            {
                styleGlyphRenderer.color =
                    new Color(0.70f, 0.55f, 0.90f, 0.94f);

                styleGlyphRenderer.transform.localScale =
                    new Vector3(0.13f, 0.28f, 1f);

                styleGlyphRenderer.transform.localRotation =
                    Quaternion.Euler(0f, 0f, -90f);
            }
            else if (needle)
            {
                styleGlyphRenderer.color =
                    new Color(0.95f, 0.34f, 0.52f, 0.96f);

                styleGlyphRenderer.transform.localScale =
                    new Vector3(0.075f, 0.34f, 1f);

                styleGlyphRenderer.transform.localRotation =
                    Quaternion.Euler(0f, 0f, -90f);
            }
            else if (bloodDrop)
            {
                styleGlyphRenderer.color =
                    new Color(0.78f, 0.16f, 0.34f, 0.98f);

                styleGlyphRenderer.transform.localScale =
                    new Vector3(0.19f, 0.24f, 1f);

                styleGlyphRenderer.transform.localRotation =
                    Quaternion.Euler(0f, 0f, 18f);
            }
            else if (spirit)
            {
                styleGlyphRenderer.color =
                    new Color(0.75f, 0.68f, 0.92f, 0.94f);

                styleGlyphRenderer.transform.localScale =
                    new Vector3(0.11f, 0.23f, 1f);

                styleGlyphRenderer.transform.localRotation =
                    Quaternion.Euler(0f, 0f, -65f);
            }
        }

        if (orbitRenderers != null)
        {
            for (int i = 0; i < orbitRenderers.Length; i++)
            {
                if (orbitRenderers[i] == null)
                    continue;

                orbitRenderers[i].enabled = orbLike;

                if (riftOrb)
                {
                    orbitRenderers[i].color =
                        (i % 2 == 0)
                        ? new Color(1f, 0.30f, 0.53f, 0.95f)
                        : new Color(0.56f, 0.24f, 0.72f, 0.95f);
                }
            }
        }

        if (glowRenderer != null)
        {
            if (heavyOrb)
            {
                glowRenderer.color = enerjiPariltiRengi;

                glowRenderer.transform.localScale =
                    Vector3.one * 0.76f;
            }
            else if (riftOrb)
            {
                glowRenderer.color =
                    new Color(0.90f, 0.18f, 0.44f, 0.32f);

                glowRenderer.transform.localScale =
                    Vector3.one * 0.88f;
            }
            else if (shard)
            {
                glowRenderer.color =
                    new Color(0.54f, 0.34f, 0.76f, 0.18f);

                glowRenderer.transform.localScale =
                    Vector3.one * 0.48f;
            }
            else if (needle)
            {
                glowRenderer.color =
                    new Color(0.82f, 0.20f, 0.42f, 0.22f);

                glowRenderer.transform.localScale =
                    Vector3.one * 0.36f;
            }
            else if (bloodDrop)
            {
                glowRenderer.color =
                    new Color(0.88f, 0.12f, 0.34f, 0.28f);

                glowRenderer.transform.localScale =
                    Vector3.one * 0.58f;
            }
            else
            {
                glowRenderer.color =
                    new Color(0.68f, 0.58f, 0.90f, 0.20f);

                glowRenderer.transform.localScale =
                    Vector3.one * 0.42f;
            }
        }

        if (trailRenderer != null)
        {
            trailRenderer.time =
                heavyOrb
                ? Mathf.Max(0.13f, izSuresi)
                : (
                    riftOrb
                    ? 0.19f
                    : (
                        shard
                        ? 0.14f
                        : (
                            bloodDrop
                            ? 0.16f
                            : 0.10f
                        )
                    )
                );

            trailRenderer.startWidth =
                heavyOrb
                ? Mathf.Max(0.09f, izKalinligi)
                : (
                    riftOrb
                    ? 0.19f
                    : (
                        shard
                        ? 0.12f
                        : (
                            bloodDrop
                            ? 0.15f
                            : 0.075f
                        )
                    )
                );

            trailRenderer.endWidth =
                orbLike ? 0.010f : 0.004f;
        }

        if (projRenderer != null)
        {
            Color target = originalProjectileColor;

            if (shard)
            {
                target = new Color(
                    0.74f,
                    0.66f,
                    0.90f,
                    originalProjectileColor.a
                );
            }
            else if (needle)
            {
                target = new Color(
                    0.90f,
                    0.34f,
                    0.52f,
                    originalProjectileColor.a
                );
            }
            else if (bloodDrop)
            {
                target = new Color(
                    0.62f,
                    0.10f,
                    0.26f,
                    originalProjectileColor.a
                );
            }
            else if (riftOrb)
            {
                target = new Color(
                    0.72f,
                    0.18f,
                    0.46f,
                    originalProjectileColor.a
                );
            }
            else if (spirit)
            {
                target = new Color(
                    0.64f,
                    0.58f,
                    0.82f,
                    originalProjectileColor.a
                );
            }

            projRenderer.color =
                Color.Lerp(
                    originalProjectileColor,
                    target,
                    heavyOrb ? 0f : 0.48f
                );
        }

        if (shard || spirit)
        {
            carpismaDisRengi =
                new Color(0.60f, 0.39f, 0.82f, 0.72f);

            carpismaIcRengi =
                new Color(0.82f, 0.67f, 0.96f, 0.68f);

            sacilmaAnaRenk =
                new Color(0.62f, 0.42f, 0.86f, 0.92f);

            sacilmaIkinciRenk =
                new Color(0.30f, 0.20f, 0.48f, 0.88f);
        }
        else if (needle || bloodDrop || riftOrb)
        {
            carpismaDisRengi =
                new Color(0.85f, 0.20f, 0.42f, 0.72f);

            carpismaIcRengi =
                new Color(1f, 0.54f, 0.62f, 0.68f);

            sacilmaAnaRenk =
                new Color(0.92f, 0.24f, 0.42f, 0.92f);

            sacilmaIkinciRenk =
                new Color(0.52f, 0.17f, 0.35f, 0.88f);
        }
        else
        {
            carpismaDisRengi =
                new Color(0.69f, 0.43f, 0.76f, 0.78f);

            carpismaIcRengi =
                new Color(0.76f, 0.30f, 0.54f, 0.72f);

            sacilmaAnaRenk =
                new Color(0.76f, 0.28f, 0.54f, 0.92f);

            sacilmaIkinciRenk =
                new Color(0.48f, 0.34f, 0.72f, 0.88f);
        }
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!launched || hasHit || Time.timeScale == 0f)
            return;

        lifeTimer += Time.deltaTime;

        if (fuseTime > 0f)
        {
            fuseTimer += Time.deltaTime;

            if (fuseTimer >= fuseTime && !hasHit)
            {
                TriggerImpact(transform.position);
                return;
            }
        }

        if (lifeTimer >= Mathf.Max(0.1f, maxLifeTime))
        {
            if (detonateOnExpiry && !hasHit)
                TriggerImpact(transform.position);
            else
                Destroy(gameObject);

            return;
        }

        UpdateSpecialMovement();
        UpdateProjectileVisuals();
    }


    // =========================================================
    // UCUS GORSELLERI
    // =========================================================

    private void UpdateProjectileVisuals()
    {
        if (!gelismisGorselAktif || visualRoot == null)
            return;

        visualTimer += Time.deltaTime;

        if (glowRenderer != null)
        {
            float pulse =
                1f + Mathf.Sin(visualTimer * 9f) * 0.08f;

            glowRenderer.transform.localScale =
                Vector3.one * (0.72f * pulse);
        }

        if (energyRing != null)
        {
            energyRing.transform.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    visualTimer * enerjiHalkasiDonusHizi
                );
        }

        if (orbitTransforms == null)
            return;

        for (int i = 0; i < orbitTransforms.Length; i++)
        {
            Transform shard = orbitTransforms[i];

            if (shard == null)
                continue;

            float direction =
                (i % 2 == 0) ? 1f : -1f;

            float angle =
                visualTimer * (150f + i * 24f) *
                direction +
                i * 120f;

            float radians = angle * Mathf.Deg2Rad;

            Vector3 localPosition = new Vector3(
                Mathf.Cos(radians) * orbitYaricapi,
                Mathf.Sin(radians) * orbitYaricapi * 0.72f,
                0f
            );

            shard.localPosition = localPosition;

            shard.localRotation =
                Quaternion.Euler(0f, 0f, angle + 90f);
        }
    }


    // =========================================================
    // TAG ANCESTOR BULMA
    // =========================================================

    private Transform FindTaggedAncestor(
        Transform start,
        string wantedTag)
    {
        Transform current = start;

        while (current != null)
        {
            if (current.tag == wantedTag)
                return current;

            current = current.parent;
        }

        return null;
    }


    // =========================================================
    // DUSMAN KONTROLU
    // =========================================================

    private bool IsEnemyOrBoss(GameObject targetObject)
    {
        if (targetObject == null)
            return false;

        if (
            targetObject.GetComponentInParent<MiniBossAI>() != null ||
            targetObject.GetComponentInParent<MiniBossProjectile>() != null
        )
        {
            return true;
        }

        return
            FindTaggedAncestor(targetObject.transform, "Enemy") != null;
    }


    // =========================================================
    // CARPMA NOKTASI
    // =========================================================

    private Vector3 GetImpactPoint(GameObject otherObject)
    {
        if (otherObject == null)
            return transform.position;

        Collider2D otherCollider =
            otherObject.GetComponent<Collider2D>();

        if (otherCollider == null)
        {
            otherCollider =
                otherObject.GetComponentInParent<Collider2D>();
        }

        if (otherCollider != null)
            return otherCollider.ClosestPoint(transform.position);

        return transform.position;
    }


    // =========================================================
    // TEMAS KONTROLU
    // =========================================================

    private void TemasIsle(
        GameObject otherObject,
        Vector3 hitPoint)
    {
        if (hasHit || otherObject == null)
            return;

        if (IsEnemyOrBoss(otherObject))
            return;

        Transform playerTransform =
            FindTaggedAncestor(otherObject.transform, "Player");

        if (playerTransform != null)
        {
            GameObject playerObject =
                playerTransform.gameObject;

            IDamageable target =
                playerObject.GetComponentInParent<IDamageable>();

            if (target == null)
                target = playerObject.GetComponent<IDamageable>();

            if (!explosiveOnImpact)
            {
                if (target != null)
                {
                    target.TakeDamage(
                        damage,
                        moveDir * knockbackForce
                    );
                }
                else
                {
                    PlayerMovement playerScript =
                        playerObject.GetComponentInParent<PlayerMovement>();

                    if (playerScript == null)
                    {
                        playerScript =
                            playerObject.GetComponent<PlayerMovement>();
                    }

                    if (playerScript != null)
                    {
                        playerScript.TakeDamage(
                            Mathf.RoundToInt(damage),
                            moveDir * knockbackForce
                        );
                    }
                }
            }

            TriggerImpact(hitPoint);

            return;
        }

        bool wallHit =
            FindTaggedAncestor(otherObject.transform, "Wall") != null ||
            FindTaggedAncestor(otherObject.transform, "Ground") != null;

        if (wallHit)
            TriggerImpact(hitPoint);
    }


    // =========================================================
    // COLLISION CALLBACKS
    // =========================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != null)
        {
            TemasIsle(
                other.gameObject,
                GetImpactPoint(other.gameObject)
            );
        }
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null)
            return;

        Vector3 hitPoint = transform.position;

        if (collision.contactCount > 0)
            hitPoint = collision.GetContact(0).point;

        TemasIsle(
            collision.gameObject,
            hitPoint
        );
    }


    // =========================================================
    // CARPMA / PATLAMA
    // =========================================================

    private void TriggerImpact(Vector3 impactPosition)
    {
        if (hasHit)
            return;

        hasHit = true;

        // Patlayýcý mermi patlama sesi, diðerleri normal çarpma sesi.
        if (explosiveOnImpact)
        {
            PatlamaSesiniCal();
        }
        else
        {
            CarpmaSesiniCal();
        }

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector2.zero;
#else
            rb.velocity = Vector2.zero;
#endif

            rb.simulated = false;
        }

        if (projectileColliders != null)
        {
            for (int i = 0; i < projectileColliders.Length; i++)
            {
                if (projectileColliders[i] != null)
                    projectileColliders[i].enabled = false;
            }
        }

        if (trailRenderer != null)
            trailRenderer.emitting = false;

        if (explosiveOnImpact && !explosionDamageApplied)
        {
            explosionDamageApplied = true;
            ApplyExplosionDamage(impactPosition);
        }

        if (splitOnImpact && !fragmentChild)
        {
            SpawnFragmentProjectiles(impactPosition);
        }

        if (carpismaHalkasiAktif)
            SpawnImpactRings(impactPosition);

        if (dogalSacilmaAktif)
            SpawnNaturalScatter(impactPosition);

        DisableFlightVisuals();

        if (anim != null && hasImpact)
        {
            anim.ResetTrigger("Impact");
            anim.SetTrigger("Impact");
            anim.Update(0f);

            float effectTime =
                Mathf.Max(
                    carpismaEfektiSuresi,
                    Mathf.Max(
                        sacilmaOmru * 1.3f + 0.10f,
                        merkezPariltiSuresi
                    )
                );

            float waitTime =
                Mathf.Max(
                    impactDestroyDelay,
                    Mathf.Max(0.25f, effectTime + 0.08f)
                );

            StartCoroutine(
                GecikmeliYokEt(waitTime)
            );
        }
        else
        {
            if (projRenderer != null)
                projRenderer.enabled = false;

            if (anim != null)
                anim.enabled = false;

            float waitTime =
                Mathf.Max(
                    0.25f,
                    Mathf.Max(
                        carpismaEfektiSuresi,
                        sacilmaOmru * 1.3f
                    ) + 0.08f
                );

            StartCoroutine(
                GecikmeliYokEt(waitTime)
            );
        }
    }


    // =========================================================
    // PATLAMA HASARI
    // =========================================================

    private void ApplyExplosionDamage(Vector2 center)
    {
        if (explosionRadius <= 0.01f)
            return;

        Collider2D[] hits =
            Physics2D.OverlapCircleAll(
                center,
                explosionRadius
            );

        HashSet<int> damagedPlayers =
            new HashSet<int>();

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];

            if (hit == null)
                continue;

            Transform playerTransform =
                FindTaggedAncestor(hit.transform, "Player");

            if (playerTransform == null)
                continue;

            int playerId =
                playerTransform.gameObject.GetInstanceID();

            if (!damagedPlayers.Add(playerId))
                continue;

            IDamageable target =
                hit.GetComponentInParent<IDamageable>();

            if (target == null)
            {
                target =
                    playerTransform.GetComponentInParent<IDamageable>();
            }

            if (target == null)
            {
                target =
                    playerTransform.GetComponent<IDamageable>();
            }

            Vector2 direction =
                ((Vector2)playerTransform.position - center).normalized;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.up;

            float distance =
                Vector2.Distance(playerTransform.position, center);

            float falloff =
                Mathf.Lerp(
                    1f,
                    0.62f,
                    Mathf.Clamp01(distance / explosionRadius)
                );

            float finalDamage =
                damage * explosionDamageMultiplier * falloff;

            if (target != null)
            {
                target.TakeDamage(
                    finalDamage,
                    direction * knockbackForce
                );
            }
            else
            {
                PlayerMovement playerScript =
                    hit.GetComponentInParent<PlayerMovement>();

                if (playerScript == null)
                {
                    playerScript =
                        playerTransform.GetComponentInParent<PlayerMovement>();
                }

                if (playerScript == null)
                {
                    playerScript =
                        playerTransform.GetComponent<PlayerMovement>();
                }

                if (playerScript != null)
                {
                    playerScript.TakeDamage(
                        Mathf.RoundToInt(finalDamage),
                        direction * knockbackForce
                    );
                }
            }
        }
    }


    // =========================================================
    // PARCA MERMILERINI OLUSTUR
    // =========================================================

    private void SpawnFragmentProjectiles(Vector3 origin)
    {
        int count =
            Mathf.Clamp(explosionFragmentCount, 0, 8);

        if (count <= 0 || fragmentChild)
            return;

        // Parçalanma sesi bir kez çalar; her parçaya ayrý ses verilmez.
        ParcalanmaSesiniCal();

        Vector2 forward =
            moveDir.sqrMagnitude > 0.001f
            ? moveDir.normalized
            : Vector2.right;

        float spread =
            count <= 1 ? 0f : 88f;

        for (int i = 0; i < count; i++)
        {
            float angle =
                count == 1
                ? 0f
                : -spread * 0.5f +
                spread * i / (count - 1f);

            Vector2 direction =
                (
                    Quaternion.Euler(0f, 0f, angle) *
                    forward
                ).normalized;

            GameObject fragment =
                new GameObject("MiniBoss_Explosive_Fragment");

            fragment.layer = gameObject.layer;

            fragment.transform.position = origin;

            fragment.transform.localScale =
                Vector3.one * 0.68f;

            Rigidbody2D fragmentBody =
                fragment.AddComponent<Rigidbody2D>();

            fragmentBody.gravityScale = 0f;
            fragmentBody.freezeRotation = true;

            fragmentBody.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            CircleCollider2D fragmentCollider =
                fragment.AddComponent<CircleCollider2D>();

            fragmentCollider.isTrigger = true;
            fragmentCollider.radius = 0.20f;

            SpriteRenderer fragmentRenderer =
                fragment.AddComponent<SpriteRenderer>();

            fragmentRenderer.sprite = cachedFallbackSprite;

            fragmentRenderer.color =
                (i % 2 == 0)
                ? new Color(0.78f, 0.30f, 0.60f, 0.96f)
                : new Color(0.54f, 0.36f, 0.78f, 0.96f);

            fragmentRenderer.sortingLayerID =
                activeSortingLayer;

            fragmentRenderer.sortingOrder =
                activeSortingOrder + 3;

            MiniBossProjectile child =
                fragment.AddComponent<MiniBossProjectile>();

            child.fragmentChild = true;

            child.gelismisGorselAktif = true;
            child.dogalSacilmaAktif = false;
            child.carpismaHalkasiAktif = false;

            child.speed =
                Mathf.Max(7.0f, speed * 1.12f);

            child.damage = damage * 0.28f;

            child.knockbackForce =
                knockbackForce * 0.55f;

            child.maxLifeTime = 1.6f;

            child.LaunchWithStyle(
                direction,
                child.damage,
                i % 2 == 0
                    ? GorselTuru.KeskinDiken
                    : GorselTuru.KanIgnesi
            );
        }
    }


    // =========================================================
    // UCUS GORSELLERINI KAPAT
    // =========================================================

    private void DisableFlightVisuals()
    {
        if (glowRenderer != null)
            glowRenderer.enabled = false;

        if (energyRing != null)
            energyRing.enabled = false;

        if (coreRenderer != null)
            coreRenderer.enabled = false;

        if (styleGlyphRenderer != null)
            styleGlyphRenderer.enabled = false;

        if (orbitRenderers != null)
        {
            for (int i = 0; i < orbitRenderers.Length; i++)
            {
                if (orbitRenderers[i] != null)
                    orbitRenderers[i].enabled = false;
            }
        }
    }


    // =========================================================
    // GECIKMELI YOK ETME
    // =========================================================

    private IEnumerator GecikmeliYokEt(float waitTime)
    {
        float timer = 0f;

        while (timer < waitTime && this != null)
        {
            if (Time.timeScale > 0f)
                timer += Time.deltaTime;

            yield return null;
        }

        if (this != null && gameObject != null)
            Destroy(gameObject);
    }


    // =========================================================
    // CARPMA HALKALARI
    // =========================================================

    private void SpawnImpactRings(Vector3 origin)
    {
        int sortingLayer = activeSortingLayer;

        int sortingOrder =
            Mathf.Max(
                activeSortingOrder + 4,
                projRenderer != null
                    ? projRenderer.sortingOrder + 1
                    : 16
            );

        GameObject outerObject =
            new GameObject("MiniBoss_Impact_OuterRing");

        GameObject innerObject =
            new GameObject("MiniBoss_Impact_InnerRing");

        LineRenderer outer =
            CreateImpactLine(
                outerObject,
                sortingLayer,
                sortingOrder,
                0.045f,
                carpismaDisRengi
            );

        LineRenderer inner =
            CreateImpactLine(
                innerObject,
                sortingLayer,
                sortingOrder + 1,
                0.025f,
                carpismaIcRengi
            );

        StartCoroutine(
            AnimateImpactRings(
                outerObject,
                innerObject,
                outer,
                inner,
                origin
            )
        );
    }


    private LineRenderer CreateImpactLine(
        GameObject owner,
        int sortingLayer,
        int sortingOrder,
        float width,
        Color color)
    {
        LineRenderer line =
            owner.AddComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = 36;

        line.startWidth = width;
        line.endWidth = width;

        line.startColor = color;
        line.endColor = color;

        line.sortingLayerID = sortingLayer;
        line.sortingOrder = sortingOrder;

        if (cachedFallbackMat != null)
            line.sharedMaterial = cachedFallbackMat;

        return line;
    }


    private IEnumerator AnimateImpactRings(
        GameObject outerObject,
        GameObject innerObject,
        LineRenderer outer,
        LineRenderer inner,
        Vector3 origin)
    {
        float duration =
            Mathf.Max(0.08f, carpismaEfektiSuresi);

        float timer = 0f;

        int segments = 36;

        while (
            timer < duration &&
            (outer != null || inner != null)
        )
        {
            if (Time.timeScale > 0f)
            {
                timer += Time.deltaTime;

                float t =
                    Mathf.Clamp01(timer / duration);

                float eased =
                    1f - Mathf.Pow(1f - t, 2f);

                if (outer != null)
                {
                    float radius =
                        Mathf.Lerp(
                            0.10f,
                            carpismaHalkasiMaxYaricap,
                            eased
                        );

                    float alpha =
                        Mathf.Lerp(carpismaDisRengi.a, 0f, t);

                    outer.startColor =
                        new Color(
                            carpismaDisRengi.r,
                            carpismaDisRengi.g,
                            carpismaDisRengi.b,
                            alpha
                        );

                    outer.endColor = outer.startColor;

                    outer.startWidth =
                        Mathf.Lerp(0.05f, 0.008f, t);

                    outer.endWidth = outer.startWidth;

                    SetWorldRing(
                        outer,
                        origin,
                        radius,
                        0.72f,
                        segments
                    );
                }

                if (inner != null)
                {
                    float radius =
                        Mathf.Lerp(
                            0.06f,
                            carpismaHalkasiMaxYaricap * 0.58f,
                            eased
                        );

                    float alpha =
                        Mathf.Lerp(carpismaIcRengi.a, 0f, t);

                    inner.startColor =
                        new Color(
                            carpismaIcRengi.r,
                            carpismaIcRengi.g,
                            carpismaIcRengi.b,
                            alpha
                        );

                    inner.endColor = inner.startColor;

                    inner.startWidth =
                        Mathf.Lerp(0.035f, 0.006f, t);

                    inner.endWidth = inner.startWidth;

                    SetWorldRing(
                        inner,
                        origin,
                        radius,
                        0.72f,
                        segments
                    );
                }
            }

            yield return null;
        }

        if (outerObject != null)
            Destroy(outerObject);

        if (innerObject != null)
            Destroy(innerObject);
    }


    // =========================================================
    // DUNYA HALKASI
    // =========================================================

    private void SetWorldRing(
        LineRenderer line,
        Vector3 center,
        float radius,
        float yScale,
        int segments)
    {
        if (line == null)
            return;

        for (int i = 0; i < segments; i++)
        {
            float angle =
                i / (float)segments * Mathf.PI * 2f;

            line.SetPosition(
                i,
                new Vector3(
                    center.x + Mathf.Cos(angle) * radius,
                    center.y + Mathf.Sin(angle) * radius * yScale,
                    center.z
                )
            );
        }
    }


    // =========================================================
    // DOGAL SACILMA
    // =========================================================

    private void SpawnNaturalScatter(Vector3 origin)
    {
        if (ozelSacilmaPrefab != null)
        {
            Instantiate(
                ozelSacilmaPrefab,
                origin,
                Quaternion.identity
            );

            return;
        }

        int sortingLayer = activeSortingLayer;

        int sortingOrder =
            Mathf.Max(
                activeSortingOrder + 3,
                projRenderer != null
                    ? projRenderer.sortingOrder + 1
                    : 15
            );

        Sprite activeSprite =
            sacilmaSprite != null
            ? sacilmaSprite
            : cachedFallbackSprite;

        if (
            merkezPariltiSuresi > 0.005f &&
            cachedGlowSprite != null
        )
        {
            GameObject flashObject =
                new GameObject("MiniBoss_Impact_CoreFlash");

            flashObject.transform.position = origin;

            SpriteRenderer flashRenderer =
                flashObject.AddComponent<SpriteRenderer>();

            flashRenderer.sprite = cachedGlowSprite;

            flashRenderer.sortingLayerID = sortingLayer;
            flashRenderer.sortingOrder = sortingOrder + 1;

            flashRenderer.color =
                new Color(0.82f, 0.60f, 0.88f, 0.68f);

            if (cachedFallbackMat != null)
                flashRenderer.sharedMaterial = cachedFallbackMat;

            flashObject.transform.localScale =
                Vector3.one * 0.28f;

            StartCoroutine(
                AnimateFlash(
                    flashObject,
                    flashRenderer,
                    merkezPariltiSuresi
                )
            );
        }

        int count = Mathf.Max(0, sacilmaAdedi);

        if (count == 0 || activeSprite == null)
            return;

        Vector2 bounceDirection =
            (-moveDir).normalized;

        float bounceAngle =
            Mathf.Atan2(
                bounceDirection.y,
                bounceDirection.x
            ) * Mathf.Rad2Deg;

        for (int i = 0; i < count; i++)
        {
            float randomAngle =
                Random.Range(-180f, 180f);

            float finalAngle =
                Mathf.LerpAngle(
                    randomAngle,
                    bounceAngle + Random.Range(-48f, 48f),
                    sacilmaGeriSekme
                );

            float radians =
                finalAngle * Mathf.Deg2Rad;

            Vector2 direction =
                new Vector2(
                    Mathf.Cos(radians),
                    Mathf.Sin(radians)
                ).normalized;

            float particleSpeed =
                Random.Range(minSacilmaHizi, maxSacilmaHizi);

            float size =
                Random.Range(minParcacikBoyutu, maxParcacikBoyutu);

            float life =
                Mathf.Max(
                    0.06f,
                    sacilmaOmru * Random.Range(0.8f, 1.2f)
                );

            Color startColor =
                Color.Lerp(
                    sacilmaAnaRenk,
                    sacilmaIkinciRenk,
                    Random.value
                );

            GameObject particleObject =
                new GameObject("MiniBoss_Energy_Fragment");

            particleObject.transform.position = origin;

            particleObject.transform.rotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    finalAngle - 90f
                );

            particleObject.transform.localScale =
                new Vector3(size * 0.85f, size * 1.8f, 1f);

            SpriteRenderer particleRenderer =
                particleObject.AddComponent<SpriteRenderer>();

            particleRenderer.sprite = activeSprite;

            particleRenderer.sortingLayerID = sortingLayer;
            particleRenderer.sortingOrder = sortingOrder;

            particleRenderer.color = startColor;

            if (cachedFallbackMat != null)
                particleRenderer.sharedMaterial = cachedFallbackMat;

            StartCoroutine(
                AnimateSpark(
                    particleObject,
                    particleRenderer,
                    direction * particleSpeed,
                    life
                )
            );
        }
    }


    // =========================================================
    // MERKEZ PARILTI ANIMASYONU
    // =========================================================

    private IEnumerator AnimateFlash(
        GameObject obj,
        SpriteRenderer renderer,
        float duration)
    {
        if (obj == null || renderer == null)
            yield break;

        float timer = 0f;

        Vector3 startScale =
            obj.transform.localScale;

        Color startColor = renderer.color;

        while (
            timer < duration &&
            obj != null &&
            renderer != null
        )
        {
            if (Time.timeScale > 0f)
            {
                timer += Time.deltaTime;

                float t =
                    Mathf.Clamp01(timer / duration);

                float eased =
                    1f - Mathf.Pow(1f - t, 2f);

                obj.transform.localScale =
                    Vector3.Lerp(
                        startScale,
                        startScale * 2.1f,
                        eased
                    );

                renderer.color =
                    new Color(
                        startColor.r,
                        startColor.g,
                        startColor.b,
                        Mathf.Lerp(startColor.a, 0f, t)
                    );
            }

            yield return null;
        }

        if (obj != null)
            Destroy(obj);
    }


    // =========================================================
    // SACILMA PARCACIGI ANIMASYONU
    // =========================================================

    private IEnumerator AnimateSpark(
        GameObject obj,
        SpriteRenderer renderer,
        Vector2 velocity,
        float life)
    {
        if (obj == null || renderer == null)
            yield break;

        float timer = 0f;

        Vector2 currentVelocity = velocity;

        Vector3 startScale =
            obj.transform.localScale;

        Color startColor = renderer.color;

        float rotationSpeed =
            Random.Range(-520f, 520f);

        while (
            timer < life &&
            obj != null &&
            renderer != null
        )
        {
            if (Time.timeScale > 0f)
            {
                float delta = Time.deltaTime;

                timer += delta;

                float t =
                    Mathf.Clamp01(timer / life);

                currentVelocity *=
                    Mathf.Exp(
                        -Mathf.Max(0f, sacilmaSuruklenme) *
                        delta
                    );

                obj.transform.position +=
                    (Vector3)(currentVelocity * delta);

                obj.transform.Rotate(
                    0f,
                    0f,
                    rotationSpeed * delta
                );

                float scale =
                    Mathf.Lerp(1f, 0.08f, t);

                obj.transform.localScale =
                    startScale * scale;

                float alpha =
                    Mathf.Lerp(startColor.a, 0f, t * t);

                renderer.color =
                    new Color(
                        startColor.r,
                        startColor.g,
                        startColor.b,
                        alpha
                    );
            }

            yield return null;
        }

        if (obj != null)
            Destroy(obj);
    }


    // =========================================================
    // DESTROY
    // =========================================================

    private void OnDestroy()
    {
        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
            trailRenderer.Clear();
        }
    }
}