using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Rigidbody2D))]
public class MiniBossAI : MonoBehaviour, IDamageable
{
    public enum SaldiriTuru
    {
        Claw = 0,
        Ranged = 1,
        LeapSlam = 2,
        ChainDash = 3,
        SpikeRain = 4,
        VoidPulse = 5,
        SpikeTrail = 6,
        SpikeWall = 7,
        VoidBeam = 8,
        ExplosiveVolley = 9
    }

    private sealed class TehlikeIsaretCifti
    {
        public GameObject disHalkaObj;
        public LineRenderer disHalka;
        public GameObject icDolguObj;
        public LineRenderer icDolgu;

        public void Guncelle(Vector2 merkez, float yaricap, float oran)
        {
            float icYaricap = Mathf.Max(0.12f, yaricap * Mathf.Clamp01(oran));

            CemberCiz(
                disHalka,
                merkez,
                yaricap,
                32,
                0.075f,
                new Color(0.72f, 0.38f, 0.86f, 0.82f)
            );

            CemberCiz(
                icDolgu,
                merkez,
                icYaricap,
                28,
                0.11f,
                new Color(0.92f, 0.42f, 0.62f, 0.88f)
            );
        }

        private static void CemberCiz(
            LineRenderer lr,
            Vector2 merkez,
            float yaricap,
            int segment,
            float kalinlik,
            Color renk)
        {
            if (lr == null) return;

            lr.startWidth = kalinlik;
            lr.endWidth = kalinlik;
            lr.startColor = renk;
            lr.endColor = renk;

            for (int i = 0; i < segment; i++)
            {
                float aci = (i / (float)segment) * Mathf.PI * 2f;

                lr.SetPosition(
                    i,
                    new Vector3(
                        merkez.x + Mathf.Cos(aci) * yaricap,
                        merkez.y + Mathf.Sin(aci) * yaricap,
                        0f
                    )
                );
            }
        }

        public void YokEt()
        {
            if (disHalkaObj != null)
                Object.Destroy(disHalkaObj);

            if (icDolguObj != null)
                Object.Destroy(icDolguObj);

            disHalkaObj = null;
            icDolguObj = null;
            disHalka = null;
            icDolgu = null;
        }
    }

    private sealed class DikenVurusu
    {
        public Vector2 position;
        public float delay;
        public float radius;
        public float height;
        public float damageMultiplier;
        public int visualVariant;
        public TehlikeIsaretCifti marker;

        public DikenVurusu(
            Vector2 p,
            float d,
            float r,
            float h,
            float damage,
            int variant)
        {
            position = p;
            delay = d;
            radius = r;
            height = h;
            damageMultiplier = damage;
            visualVariant = variant;
        }
    }

    // =========================================================
    // TEMEL OZELLIKLER
    // =========================================================

    [Header("Temel Özellikler (Wave 10/20)")]
    public string bossAdi = "GÖLGE KÝTMÝRÝ";
    public float maxHealth = 2200f;
    public float moveSpeed = 3.8f;
    public float attackCooldown = 1.10f;
    public float faz2DashHizCarpani = 1.12f;

    [Tooltip("Ham sprite sola bakýyorsa true, saða bakýyorsa false yapýn.")]
    public bool spriteVarsayilanSolaDonuk = true;

    public float walkSpeed
    {
        get { return moveSpeed; }
        set { moveSpeed = value; }
    }


    // =========================================================
    // HASAR VE MENZIL
    // =========================================================

    [Header("Hasar ve Menzil")]
    public float clawDamage = 22f;
    public float clawRange = 2.45f;
    public float slamDamage = 30f;
    public float slamRadius = 2.55f;
    public float projectileDamage = 16f;
    public float dashContactDamage = 16f;


    // =========================================================
    // ZINCIR DASH
    // =========================================================

    [Header("Zincir Dash")]
    [Range(0f, 0.5f)]
    public float ongoruluNisanGucu = 0.35f;

    public float dashSpeed = 23f;
    public float minDashMesafesi = 3.8f;
    public float maxDashMesafesi = 9.5f;
    public float maxDashSure = 0.62f;

    [Tooltip("Dash öncesi hedef çizgisinin gösterileceði süre.")]
    public float dashHazirlikSuresi = 0.66f;

    public float dashArasiDodgePenceresi = 0.42f;


    // =========================================================
    // OYUNCU HEDEFLI DASH
    // =========================================================

    [Header("Oyuncu Hedefli Dash")]
    public Vector2 arenaMin = new Vector2(-12.5f, -7.8f);
    public Vector2 arenaMax = new Vector2(12.5f, 7.8f);
    public float arenaDashMargin = 1.15f;
    public float playerTargetDashSpeed = 22.5f;
    public float playerTargetDashWarning = 0.66f;
    public float dashAfterImageInterval = 0.028f;


    // =========================================================
    // SALDIRI MESAFESI VE OKUNABILIRLIK
    // =========================================================

    [Header("Saldýrý Mesafesi ve Okunabilirlik")]
    public float tercihEdilenDovusMesafesi = 3.45f;
    public float dikenMinimumNoktaAraligi = 0.82f;
    public float dashHedefAsimMesafesi = 1.35f;


    // =========================================================
    // PENCE SALDIRISI
    // =========================================================

    [Header("Pençe Saldýrýsý")]
    public float clawHazirlikSuresi = 0.30f;
    public float clawRecoverySuresi = 0.30f;


    // =========================================================
    // ZIPLAYARAK EZME
    // =========================================================

    [Header("Sýçrayarak Ezme (LeapSlam)")]
    public float leapHavadaKalmaSuresi = 0.58f;
    public float leapDalisSuresi = 0.22f;
    public float leapRecoverySuresi = 0.32f;
    public float tehlikeCizgiKalinligi = 0.09f;


    // =========================================================
    // MENZILLI SALDIRI
    // =========================================================

    [Header("Menzilli Saldýrý")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    public int baseProjectileCount = 5;
    public float seriAtisAraligi = 0.18f;
    public float rangedHazirlikSuresi = 0.38f;

    [Range(5, 18)]
    public int sacilmaMermiAdedi = 12;

    [Range(4, 14)]
    public int yorungeMermiAdedi = 9;

    public float takipliMermiHizi = 6.4f;
    public float takipliMermiDonusHizi = 62f;
    public float yorungeBeklemeSuresi = 0.78f;


    // =========================================================
    // ZEMIN DIKENLERI
    // =========================================================

    [Header("Yeni Saldýrý - Zemin Dikenleri")]
    [Range(3, 8)]
    public int dikenSayisi = 6;

    public float dikenHasari = 20f;
    public float dikenAlanYaricapi = 0.78f;
    public float dikenUyarisi = 0.72f;
    public float dikenDagilimYaricapi = 1.55f;
    public float dikenYuksekligi = 1.55f;


    // =========================================================
    // EK DIKEN SALDIRILARI
    // =========================================================

    [Header("Ek Diken Saldýrýlarý")]
    public int takipliDikenSayisi = 7;
    public float takipliDikenUyarisi = 0.58f;
    public float takipliDikenAraligi = 0.22f;
    public float takipliDikenTahminSuresi = 0.34f;
    public int dikenDuvariAdedi = 12;
    public float dikenDuvariUyarisi = 0.92f;
    public float dikenDuvariGuvenliBosluk = 3.8f;


    // =========================================================
    // GOLGE DALGASI
    // =========================================================

    [Header("Yeni Saldýrý - Gölge Dalgasý")]
    public float golgeDalgasiHasari = 27f;
    public float golgeDalgasiYaricapi = 4.6f;
    public float golgeDalgasiUyarisi = 0.68f;


    // =========================================================
    // IKINCI FAZ
    // =========================================================

    [Header("Ýkinci Faz")]
    public float faz2GecisSuresi = 0.78f;

    [Range(0f, 1f)]
    public float faz2RadyalMermiHasarCarpani = 0.65f;

    public float faz2SaldiriBeklemeCarpani = 0.86f;


    // =========================================================
    // GORSEL EFEKTLER
    // =========================================================

    [Header("Görsel Efektler")]
    public bool golgeIziAktif = true;
    public float golgeIziAraligi = 0.055f;

    public Color golgeIziRengi =
        new Color(0.42f, 0.22f, 0.62f, 0.32f);

    public Color golgeNefesRengi =
        new Color(0.78f, 0.68f, 0.92f, 1f);

    public Color faz2OfkeRengi =
        new Color(0.94f, 0.48f, 0.68f, 1f);


    // =========================================================
    // EKONOMI VE OLUM
    // =========================================================

    [Header("Ekonomi ve Ölüm")]
    public int minGold = 15;
    public int maxGold = 25;
    public int xpKristalSayisi = 6;
    public float xpDagilmaYaricapi = 0.85f;
    public float cesetKalmaSuresi = 2.2f;

    public GameObject vurusEfektiPrefab;
    public GameObject xpKristaliPrefab;
    public GameObject hasarYazisiPrefab;
    public GameObject[] kanBirikintisiPrefablari;


    // =========================================================
    // MINI BOSS SESLERI
    // =========================================================

    [Header("Mini Boss Ses Dosyalarý")]

    public string girisSesAdi = "miniboss_giris";
    public string faz2SesAdi = "miniboss_faz2";

    public string penceSesAdi = "miniboss_pence";
    public string penceIsabetSesAdi = "miniboss_pence_isabet";

    public string menzilliHazirlikSesAdi = "miniboss_menzilli_hazirlik";
    public string menzilliAtisSesAdi = "miniboss_menzilli_atis";

    public string dashHazirlikSesAdi = "miniboss_dash_hazirlik";
    public string dashSesAdi = "miniboss_dash";
    public string dashIsabetSesAdi = "miniboss_dash_isabet";

    public string ezmeHazirlikSesAdi = "miniboss_ezme_hazirlik";
    public string ezmeVurusSesAdi = "miniboss_yere_vurus";

    public string dikenUyariSesAdi = "miniboss_diken_uyari";
    public string dikenCikisSesAdi = "miniboss_diken_cikis";

    public string golgeUyariSesAdi = "miniboss_golge_uyari";
    public string golgePatlamaSesAdi = "miniboss_golge_patlama";

    public string voidBeamHazirlikSesAdi = "miniboss_voidbeam_hazirlik";
    public string voidBeamSesAdi = "miniboss_voidbeam";

    public string patlayiciHazirlikSesAdi = "miniboss_patlayici_hazirlik";
    public string patlayiciAtisSesAdi = "miniboss_patlayici_atis";

    public string hasarSesAdi = "miniboss_hasar";
    public string olumSesAdi = "miniboss_olum";
    public string kanSicramaSesAdi = "kan_sicrama";


    [Header("Mini Boss Ses Seviyeleri")]

    [Range(0f, 1f)]
    public float girisSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float faz2SesSeviyesi = 0.95f;

    [Range(0f, 1f)]
    public float uyariSesSeviyesi = 0.65f;

    [Range(0f, 1f)]
    public float saldiriSesSeviyesi = 0.8f;

    [Range(0f, 1f)]
    public float darbeSesSeviyesi = 0.8f;

    [Range(0f, 1f)]
    public float hasarSesSeviyesi = 0.7f;

    [Range(0f, 1f)]
    public float olumSesSeviyesi = 0.95f;

    [Range(0f, 1f)]
    public float kanSicramaSesSeviyesi = 0.5f;


    [Header("Ses Tekrar Kontrolü")]

    [Min(0.05f)]
    public float hasarSesiTekrarAraligi = 0.13f;

    [Min(0.05f)]
    public float dikenSesiTekrarAraligi = 0.16f;


    // =========================================================
    // BOSS UI
    // =========================================================

    [Header("Boss UI (WaveManager Otomatik Baðlar)")]
    public GameObject bossBarPanel;
    public Image bossHealthFill;
    public TMP_Text bossNameText;


    // =========================================================
    // DAHILI DEGERLER
    // =========================================================

    private float currentHealth;

    private Transform player;
    private Rigidbody2D playerRb;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;
    private Collider2D col;

    private WaveManager waveManager;

    private bool hasIsWalking;
    private bool hasDashTrigger;
    private bool hasClawAttack;
    private bool hasRangedAttack;
    private bool hasLeapSlam;
    private bool hasHurt;
    private bool hasDeath;

    private bool isBusy;
    private bool isDead;
    private bool isDashing;
    private bool isLeaping;
    private bool hasDealtDashDamageThisDash;
    private bool phase2Announced;
    private bool phaseTransitionInvuln;
    private bool sonMenzilliSeriydi;
    private bool waveScaled;

    private float nextActionTime;
    private Vector2 previousFixedPosition;
    private float stuckMovementTimer;

    private float sonrakiHasarSesiZamani;
    private float sonrakiDikenSesiZamani;

    private Vector3 temelScale = Vector3.one;

    private readonly Queue<SaldiriTuru> saldiriSirasi =
        new Queue<SaldiriTuru>();

    private SaldiriTuru sonYapilanSaldiri =
        SaldiriTuru.Claw;

    private readonly Queue<int> projectilePatternQueue =
        new Queue<int>();

    private readonly Queue<int> spikePatternQueue =
        new Queue<int>();

    private int lastProjectilePattern = -1;
    private int lastSpikePattern = -1;
    private int lastSpikeSide = 1;

    private Coroutine activeRoutine;
    private Coroutine hurtFlashRoutine;
    private Coroutine deathRoutine;

    private Color originalSpriteColor = Color.white;
    private Material cachedUnlitMat;

    private TehlikeIsaretCifti aktifTehlikeIsareti;

    private readonly HashSet<GameObject> geciciGorseller =
        new HashSet<GameObject>();


    // =========================================================
    // SES YARDIMCILARI
    // =========================================================

    private void BossSesiCal(string sesAdi, float seviye)
    {
        if (
            AudioManager.Instance == null ||
            string.IsNullOrEmpty(sesAdi) ||
            seviye <= 0f
        )
            return;

        AudioManager.Instance.PlaySFX(
            sesAdi,
            Mathf.Clamp01(seviye)
        );
    }


    private void DikenCikisSesiniCal()
    {
        if (Time.time < sonrakiDikenSesiZamani)
            return;

        BossSesiCal(
            dikenCikisSesAdi,
            darbeSesSeviyesi
        );

        sonrakiDikenSesiZamani =
            Time.time + Mathf.Max(0.05f, dikenSesiTekrarAraligi);
    }


    // =========================================================
    // DALGA OLCEKLEME
    // =========================================================

    public void DalgaOlcekle(
        float canCarpani,
        float hasarCarpani,
        float hizCarpani)
    {
        if (waveScaled) return;

        float cMult = Mathf.Max(0.1f, canCarpani);
        float dMult = Mathf.Max(0.1f, hasarCarpani);
        float sMult = Mathf.Max(0.1f, hizCarpani);

        maxHealth *= cMult;
        currentHealth = maxHealth;

        moveSpeed *= sMult;

        clawDamage *= dMult;
        slamDamage *= dMult;
        projectileDamage *= dMult;
        dashContactDamage *= dMult;
        dikenHasari *= dMult;
        golgeDalgasiHasari *= dMult;

        waveScaled = true;

        GuncelleBossBar();
    }


    // =========================================================
    // ON VALIDATE
    // =========================================================

    private void OnValidate()
    {
        playerTargetDashSpeed =
            Mathf.Clamp(playerTargetDashSpeed, 22f, 29f);

        playerTargetDashWarning =
            Mathf.Clamp(playerTargetDashWarning, 0.58f, 0.88f);

        dashArasiDodgePenceresi =
            Mathf.Clamp(dashArasiDodgePenceresi, 0.38f, 0.80f);

        maxDashSure =
            Mathf.Clamp(maxDashSure, 0.52f, 0.76f);

        takipliDikenSayisi =
            Mathf.Clamp(takipliDikenSayisi, 4, 8);

        dikenDuvariAdedi =
            Mathf.Clamp(dikenDuvariAdedi, 8, 16);

        tercihEdilenDovusMesafesi =
            Mathf.Clamp(tercihEdilenDovusMesafesi, 2.8f, 5.5f);

        dikenMinimumNoktaAraligi =
            Mathf.Clamp(dikenMinimumNoktaAraligi, 0.55f, 1.5f);

        dashHedefAsimMesafesi =
            Mathf.Clamp(dashHedefAsimMesafesi, 1.0f, 4.0f);

        dashHazirlikSuresi =
            Mathf.Clamp(dashHazirlikSuresi, 0.48f, 0.90f);

        takipliMermiHizi =
            Mathf.Clamp(takipliMermiHizi, 5.8f, 6.8f);

        takipliMermiDonusHizi =
            Mathf.Clamp(takipliMermiDonusHizi, 48f, 76f);
    }


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        previousFixedPosition =
            rb != null
            ? rb.position
            : (Vector2)transform.position;

        anim = GetComponent<Animator>();

        sprite = GetComponent<SpriteRenderer>();

        if (sprite == null)
            sprite = GetComponentInChildren<SpriteRenderer>();

        col = GetComponent<Collider2D>();

        temelScale = transform.localScale;

        if (temelScale.sqrMagnitude < 0.0001f)
            temelScale = Vector3.one;

        if (sprite != null)
        {
            sprite.enabled = true;
            originalSpriteColor = sprite.color;
            originalSpriteColor.a = 1f;
        }

        if (anim != null)
        {
            anim.enabled = true;
            anim.speed = 1f;
        }

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            rb.interpolation =
                RigidbodyInterpolation2D.Interpolate;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;
        }

        Shader unlitShader = Shader.Find("Sprites/Default");

        if (unlitShader != null)
            cachedUnlitMat = new Material(unlitShader);

        CacheAnimatorParameters();
    }


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        currentHealth = Mathf.Max(1f, maxHealth);

        FindPlayer();

        waveManager = FindFirstObjectByType<WaveManager>();

        InitHealthUI();

        nextActionTime = Time.time + 0.75f;

        BossSesiCal(
            girisSesAdi,
            girisSesSeviyesi
        );
    }


    // =========================================================
    // ANIMATOR PARAMETRELERI
    // =========================================================

    private void CacheAnimatorParameters()
    {
        hasIsWalking = false;
        hasDashTrigger = false;
        hasClawAttack = false;
        hasRangedAttack = false;
        hasLeapSlam = false;
        hasHurt = false;
        hasDeath = false;

        if (anim == null || anim.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (
                param.name == "IsWalking" &&
                param.type == AnimatorControllerParameterType.Bool
            )
                hasIsWalking = true;

            else if (
                param.name == "Dash" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasDashTrigger = true;

            else if (
                param.name == "ClawAttack" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasClawAttack = true;

            else if (
                param.name == "RangedAttack" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasRangedAttack = true;

            else if (
                param.name == "LeapSlam" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasLeapSlam = true;

            else if (
                param.name == "Hurt" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasHurt = true;

            else if (
                param.name == "Death" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasDeath = true;
        }
    }


    // =========================================================
    // OYUNCUYU BUL
    // =========================================================

    private void FindPlayer()
    {
        GameObject pObj =
            GameObject.FindGameObjectWithTag("Player");

        if (pObj == null)
            return;

        player = pObj.transform;

        playerRb = pObj.GetComponentInParent<Rigidbody2D>();

        if (playerRb == null)
            playerRb = pObj.GetComponent<Rigidbody2D>();
    }


    // =========================================================
    // BOSS UI
    // =========================================================

    public void InitHealthUI()
    {
        currentHealth = Mathf.Max(1f, maxHealth);

        phase2Announced = false;
        phaseTransitionInvuln = false;
        isDead = false;

        saldiriSirasi.Clear();
        projectilePatternQueue.Clear();
        spikePatternQueue.Clear();

        lastProjectilePattern = -1;
        lastSpikePattern = -1;
        lastSpikeSide = 1;

        SirayiDoldur();

        if (bossBarPanel != null)
            bossBarPanel.SetActive(true);

        if (bossNameText != null)
            bossNameText.text = bossAdi;

        GuncelleBossBar();
    }


    private void GuncelleBossBar()
    {
        if (bossHealthFill != null && maxHealth > 0.01f)
        {
            bossHealthFill.fillAmount =
                Mathf.Clamp01(currentHealth / maxHealth);
        }
    }


    // =========================================================
    // NORMAL SPRITE RENGI
    // =========================================================

    private Color NormalSpriteRengi()
    {
        Color hedefTon =
            phase2Announced
            ? faz2OfkeRengi
            : golgeNefesRengi;

        Color renk =
            Color.Lerp(originalSpriteColor, hedefTon, 0.22f);

        renk.a = 1f;

        return renk;
    }


    // =========================================================
    // DURUM TEMIZLEME
    // =========================================================

    private void DurumuTemizle()
    {
        if (isDead)
            return;

        transform.rotation = Quaternion.identity;
        transform.localScale = temelScale;

        if (anim != null)
        {
            anim.enabled = true;
            anim.speed = 1f;
        }

        if (sprite != null)
        {
            sprite.enabled = true;

            if (hurtFlashRoutine == null)
                sprite.color = NormalSpriteRengi();
        }
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
            return;

        if (player == null)
        {
            FindPlayer();
            return;
        }

        if (!isBusy && !isDashing && !isLeaping)
        {
            DurumuTemizle();
            HizayiHedefXEsitle(player.position.x);
        }

        if (!isBusy && Time.time >= nextActionTime)
        {
            if (activeRoutine != null)
                StopCoroutine(activeRoutine);

            activeRoutine =
                StartCoroutine(KomboDongusuRutini());
        }
    }


    // =========================================================
    // FIXED UPDATE
    // =========================================================

    private void FixedUpdate()
    {
        if (isDead || player == null || Time.timeScale == 0f)
            return;

        Vector2 currentPosition =
            rb != null
            ? rb.position
            : (Vector2)transform.position;

        float movedDistance =
            Vector2.Distance(currentPosition, previousFixedPosition);

        previousFixedPosition = currentPosition;

        if (isDashing || isLeaping)
            return;

        if (isBusy)
        {
            SetVelocity(Vector2.zero);
            SetWalkingAnim(false);
            stuckMovementTimer = 0f;
            return;
        }

        Vector2 toPlayer =
            (Vector2)player.position - currentPosition;

        float distance = toPlayer.magnitude;

        float stopDistance =
            Mathf.Max(
                clawRange * 1.12f,
                tercihEdilenDovusMesafesi
            );

        if (
            distance <= stopDistance ||
            toPlayer.sqrMagnitude < 0.001f
        )
        {
            SetVelocity(Vector2.zero);
            HizayiHedefXEsitle(player.position.x);
            SetWalkingAnim(false);
            stuckMovementTimer = 0f;
            return;
        }

        Vector2 desiredDirection = toPlayer.normalized;

        Vector2 approachDirection =
            DuvarEtrafindanYaklasmaYonunuBul(
                currentPosition,
                desiredDirection
            );

        if (approachDirection.sqrMagnitude < 0.001f)
        {
            SetVelocity(Vector2.zero);
            SetWalkingAnim(false);
            stuckMovementTimer += Time.fixedDeltaTime;
            return;
        }

        float activeSpeed =
            phase2Announced
            ? moveSpeed * 1.10f
            : moveSpeed;

        SetVelocity(approachDirection * activeSpeed);

        HizayiYonleEsitle(approachDirection);

        if (movedDistance < 0.0035f)
            stuckMovementTimer += Time.fixedDeltaTime;
        else
            stuckMovementTimer = 0f;

        if (stuckMovementTimer >= 0.28f)
        {
            SetVelocity(Vector2.zero);
            SetWalkingAnim(false);
        }
        else
        {
            SetWalkingAnim(true);
        }
    }


    // =========================================================
    // DUVAR KONTROLU
    // =========================================================

    private bool DuvarMi(Collider2D collider)
    {
        if (
            collider == null ||
            collider.isTrigger ||
            collider.transform.root == transform.root
        )
            return false;

        return
            collider.tag == "Wall" ||
            collider.gameObject.layer == LayerMask.NameToLayer("Wall");
    }


    private float DuvarMesafesi(
        Vector2 origin,
        Vector2 direction,
        float distance)
    {
        RaycastHit2D[] hits =
            Physics2D.RaycastAll(origin, direction, distance);

        float result = distance;

        for (int i = 0; i < hits.Length; i++)
        {
            if (DuvarMi(hits[i].collider))
            {
                result = Mathf.Min(
                    result,
                    Mathf.Max(0f, hits[i].distance - 0.10f)
                );
            }
        }

        return result;
    }


    private Vector2 DuvarEtrafindanYaklasmaYonunuBul(
        Vector2 origin,
        Vector2 desired)
    {
        float checkDistance = 1.35f;

        if (
            DuvarMesafesi(origin, desired, checkDistance) >=
            checkDistance - 0.08f
        )
            return desired;

        Vector2 sideA = new Vector2(-desired.y, desired.x);
        Vector2 sideB = -sideA;

        float spaceA = DuvarMesafesi(origin, sideA, 1.6f);
        float spaceB = DuvarMesafesi(origin, sideB, 1.6f);

        float progressA =
            Vector2.Distance(origin + sideA * 1.2f, player.position);

        float progressB =
            Vector2.Distance(origin + sideB * 1.2f, player.position);

        float scoreA = spaceA - progressA * 0.22f;
        float scoreB = spaceB - progressB * 0.22f;

        if (scoreA < 0.22f && scoreB < 0.22f)
            return Vector2.zero;

        return scoreA >= scoreB ? sideA : sideB;
    }


    // =========================================================
    // ONGORULU OYUNCU POZISYONU
    // =========================================================

    private Vector2 OngoruluPlayerPozisyonu(float tahminSuresi)
    {
        if (player == null)
            return transform.position;

        Vector2 pos = player.position;

        if (playerRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            Vector2 vel = playerRb.linearVelocity;
#else
            Vector2 vel = playerRb.velocity;
#endif

            float carpan = phase2Announced ? 1.15f : 1f;

            pos +=
                vel *
                (Mathf.Max(0f, tahminSuresi) *
                ongoruluNisanGucu *
                carpan);
        }

        return pos;
    }


    // =========================================================
    // FIZIK HIZI
    // =========================================================

    private void SetVelocity(Vector2 vel)
    {
        if (rb == null || !rb.simulated)
            return;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = vel;
#else
        rb.velocity = vel;
#endif
    }


    // =========================================================
    // YURUME ANIMASYONU
    // =========================================================

    private void SetWalkingAnim(bool walking)
    {
        if (anim != null && hasIsWalking)
            anim.SetBool("IsWalking", walking);
    }


    private void TriggerAnim(string triggerName)
    {
        if (anim == null || string.IsNullOrEmpty(triggerName))
            return;

        if (!anim.enabled)
            anim.enabled = true;

        anim.speed = 1f;

        if (triggerName == "Dash" && !hasDashTrigger) return;
        if (triggerName == "ClawAttack" && !hasClawAttack) return;
        if (triggerName == "RangedAttack" && !hasRangedAttack) return;
        if (triggerName == "LeapSlam" && !hasLeapSlam) return;
        if (triggerName == "Hurt" && !hasHurt) return;
        if (triggerName == "Death" && !hasDeath) return;

        anim.ResetTrigger(triggerName);
        anim.SetTrigger(triggerName);
        anim.Update(0f);
    }


    // =========================================================
    // SPRITE YONU
    // =========================================================

    private void HizayiYonleEsitle(Vector2 yon)
    {
        if (sprite == null || yon.sqrMagnitude < 0.001f)
            return;

        if (Mathf.Abs(yon.x) <= 0.05f)
            return;

        bool sagaBak = yon.x > 0f;

        sprite.flipX =
            spriteVarsayilanSolaDonuk
            ? !sagaBak
            : sagaBak;
    }


    private void HizayiHedefXEsitle(float targetX)
    {
        float deltaX = targetX - transform.position.x;

        if (Mathf.Abs(deltaX) < 0.02f)
            return;

        HizayiYonleEsitle(new Vector2(deltaX, 0f));
    }


    private void DashRotasyonuAyarla(Vector2 yon)
    {
        if (sprite == null || yon.sqrMagnitude < 0.001f)
            return;

        HizayiYonleEsitle(yon);
        transform.rotation = Quaternion.identity;
    }


    // =========================================================
    // GECICI GORSELLER
    // =========================================================

    private void GeciciGorselEkle(GameObject go)
    {
        if (go != null)
            geciciGorseller.Add(go);
    }


    private void GeciciGorselSil(GameObject go)
    {
        if (go == null)
            return;

        geciciGorseller.Remove(go);
        Destroy(go);
    }


    // =========================================================
    // DASH HATTI
    // =========================================================

    private LineRenderer DashHattiOlustur(
        Vector2 baslangic,
        Vector2 bitis)
    {
        GameObject go =
            new GameObject("MiniBoss_DashTelegraph");

        GeciciGorselEkle(go);

        Vector2 direction =
            (bitis - baslangic).sqrMagnitude > 0.001f
            ? (bitis - baslangic).normalized
            : Vector2.right;

        Vector2 side = new Vector2(-direction.y, direction.x);

        Color outer = phase2Announced
            ? new Color(0.82f, 0.12f, 0.34f, 0.34f)
            : new Color(0.42f, 0.20f, 0.66f, 0.38f);

        Color inner = phase2Announced
            ? new Color(1f, 0.48f, 0.62f, 0.95f)
            : new Color(0.86f, 0.70f, 1f, 0.94f);

        LineRenderer lr = go.AddComponent<LineRenderer>();

        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.startWidth = 0.48f;
        lr.endWidth = 0.18f;

        lr.sortingLayerID =
            sprite != null ? sprite.sortingLayerID : 0;

        lr.sortingOrder =
            sprite != null ? sprite.sortingOrder + 3 : 9;

        lr.startColor = outer;
        lr.endColor = new Color(outer.r, outer.g, outer.b, 0.10f);

        if (cachedUnlitMat != null)
            lr.sharedMaterial = cachedUnlitMat;

        lr.SetPosition(
            0,
            new Vector3(baslangic.x, baslangic.y, 0f)
        );

        lr.SetPosition(
            1,
            new Vector3(bitis.x, bitis.y, 0f)
        );

        GameObject coreObject =
            new GameObject("Dash_Telegraph_Core");

        coreObject.transform.SetParent(go.transform, false);

        LineRenderer core =
            coreObject.AddComponent<LineRenderer>();

        core.useWorldSpace = true;
        core.positionCount = 2;
        core.startWidth = 0.075f;
        core.endWidth = 0.025f;
        core.sortingLayerID = lr.sortingLayerID;
        core.sortingOrder = lr.sortingOrder + 1;
        core.startColor = inner;
        core.endColor = new Color(inner.r, inner.g, inner.b, 0.35f);

        if (cachedUnlitMat != null)
            core.sharedMaterial = cachedUnlitMat;

        core.SetPosition(
            0,
            new Vector3(baslangic.x, baslangic.y, 0f)
        );

        core.SetPosition(
            1,
            new Vector3(bitis.x, bitis.y, 0f)
        );

        GameObject arrowObject =
            new GameObject("Dash_Telegraph_Arrow");

        arrowObject.transform.SetParent(go.transform, false);

        LineRenderer arrow =
            arrowObject.AddComponent<LineRenderer>();

        arrow.useWorldSpace = true;
        arrow.positionCount = 3;
        arrow.startWidth = 0.075f;
        arrow.endWidth = 0.075f;
        arrow.sortingLayerID = lr.sortingLayerID;
        arrow.sortingOrder = lr.sortingOrder + 2;
        arrow.startColor = inner;
        arrow.endColor = inner;

        if (cachedUnlitMat != null)
            arrow.sharedMaterial = cachedUnlitMat;

        Vector2 tip = bitis;
        Vector2 basePoint = tip - direction * 0.72f;

        arrow.SetPosition(0, basePoint + side * 0.36f);
        arrow.SetPosition(1, tip);
        arrow.SetPosition(2, basePoint - side * 0.36f);

        return lr;
    }


    private void DashHattiniGuncelle(
        LineRenderer outer,
        Vector2 start,
        Vector2 end)
    {
        if (outer == null)
            return;

        Vector2 direction =
            (end - start).sqrMagnitude > 0.001f
            ? (end - start).normalized
            : Vector2.right;

        Vector2 side = new Vector2(-direction.y, direction.x);

        outer.SetPosition(0, start);
        outer.SetPosition(1, end);

        LineRenderer[] children =
            outer.GetComponentsInChildren<LineRenderer>(true);

        for (int i = 0; i < children.Length; i++)
        {
            LineRenderer line = children[i];

            if (line == null || line == outer)
                continue;

            if (line.positionCount == 2)
            {
                line.SetPosition(0, start);
                line.SetPosition(1, end);
            }
            else if (line.positionCount == 3)
            {
                Vector2 basePoint = end - direction * 0.72f;

                line.SetPosition(0, basePoint + side * 0.36f);
                line.SetPosition(1, end);
                line.SetPosition(2, basePoint - side * 0.36f);
            }
        }
    }


    // =========================================================
    // TEHLIKE ALANI ISARETI
    // =========================================================

    private TehlikeIsaretCifti TehlikeAlaniIsaretiOlustur(
        Vector2 merkez,
        float yaricap)
    {
        TehlikeIsaretCifti cift =
            new TehlikeIsaretCifti();

        cift.disHalkaObj =
            new GameObject("Leap_Tehlike_DisHalka");

        GeciciGorselEkle(cift.disHalkaObj);

        cift.disHalka =
            cift.disHalkaObj.AddComponent<LineRenderer>();

        cift.disHalka.useWorldSpace = true;
        cift.disHalka.loop = true;
        cift.disHalka.positionCount = 32;

        cift.disHalka.sortingLayerID =
            sprite != null ? sprite.sortingLayerID : 0;

        cift.disHalka.sortingOrder =
            sprite != null ? sprite.sortingOrder + 2 : 8;

        if (cachedUnlitMat != null)
            cift.disHalka.sharedMaterial = cachedUnlitMat;

        cift.icDolguObj =
            new GameObject("Leap_Tehlike_IcHalka");

        GeciciGorselEkle(cift.icDolguObj);

        cift.icDolgu =
            cift.icDolguObj.AddComponent<LineRenderer>();

        cift.icDolgu.useWorldSpace = true;
        cift.icDolgu.loop = true;
        cift.icDolgu.positionCount = 28;

        cift.icDolgu.sortingLayerID =
            sprite != null ? sprite.sortingLayerID : 0;

        cift.icDolgu.sortingOrder =
            sprite != null ? sprite.sortingOrder + 3 : 9;

        if (cachedUnlitMat != null)
            cift.icDolgu.sharedMaterial = cachedUnlitMat;

        cift.Guncelle(merkez, yaricap, 0.04f);

        return cift;
    }


    private void TehlikeIsaretiniYokEt(TehlikeIsaretCifti isaret)
    {
        if (isaret == null)
            return;

        if (isaret.disHalkaObj != null)
            geciciGorseller.Remove(isaret.disHalkaObj);

        if (isaret.icDolguObj != null)
            geciciGorseller.Remove(isaret.icDolguObj);

        isaret.YokEt();

        if (aktifTehlikeIsareti == isaret)
            aktifTehlikeIsareti = null;
    }


    // =========================================================
    // ARENA SINIRI
    // =========================================================

    private Vector2 ArenaIcineAl(Vector2 position)
    {
        float margin = Mathf.Max(0.2f, arenaDashMargin);

        float minX = Mathf.Min(arenaMin.x, arenaMax.x) + margin;
        float maxX = Mathf.Max(arenaMin.x, arenaMax.x) - margin;

        float minY = Mathf.Min(arenaMin.y, arenaMax.y) + margin;
        float maxY = Mathf.Max(arenaMin.y, arenaMax.y) - margin;

        return new Vector2(
            Mathf.Clamp(position.x, minX, maxX),
            Mathf.Clamp(position.y, minY, maxY)
        );
    }


    // =========================================================
    // PENCE GORSEL EFEKTI
    // =========================================================

    private IEnumerator PenceSavurmaEfekti(
        Vector2 merkez,
        Vector2 yon,
        float menzil)
    {
        float temelAci =
            Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg;

        float[] yaricapCarpanlari = { 0.72f, 0.88f, 1.0f };

        Color anaRenk = phase2Announced
            ? new Color(0.92f, 0.24f, 0.48f, 0.90f)
            : new Color(0.62f, 0.28f, 0.82f, 0.90f);

        List<LineRenderer> cizgiler =
            new List<LineRenderer>();

        int segment = 14;

        for (int c = 0; c < 3; c++)
        {
            GameObject go =
                new GameObject("Claw_Yirtik_" + c);

            GeciciGorselEkle(go);

            LineRenderer lr =
                go.AddComponent<LineRenderer>();

            lr.useWorldSpace = true;
            lr.positionCount = segment;
            lr.sortingOrder =
                sprite != null ? sprite.sortingOrder + 2 : 8;

            if (cachedUnlitMat != null)
                lr.sharedMaterial = cachedUnlitMat;

            cizgiler.Add(lr);
        }

        float sure = 0.18f;
        float t = 0f;

        while (t < sure && !isDead)
        {
            if (Time.timeScale > 0f)
            {
                t += Time.deltaTime;

                float oran = Mathf.Clamp01(t / sure);

                float kalinlik =
                    Mathf.Lerp(0.14f, 0.015f, oran);

                float aciBasi = temelAci - 58f;

                float aciSonu =
                    Mathf.Lerp(
                        aciBasi + 12f,
                        temelAci + 58f,
                        Mathf.Clamp01(oran * 1.5f)
                    );

                for (int c = 0; c < cizgiler.Count; c++)
                {
                    LineRenderer lr = cizgiler[c];

                    if (lr == null)
                        continue;

                    lr.startWidth = kalinlik * 0.35f;
                    lr.endWidth = kalinlik;

                    Color renk = c == 1
                        ? new Color(
                            0.95f,
                            0.82f,
                            1f,
                            Mathf.Lerp(0.9f, 0f, oran)
                        )
                        : new Color(
                            anaRenk.r,
                            anaRenk.g,
                            anaRenk.b,
                            Mathf.Lerp(anaRenk.a, 0f, oran)
                        );

                    lr.startColor = renk;
                    lr.endColor = renk;

                    float r =
                        menzil * yaricapCarpanlari[c];

                    for (int i = 0; i < segment; i++)
                    {
                        float a =
                            Mathf.Lerp(
                                aciBasi,
                                aciSonu,
                                i / (float)(segment - 1)
                            ) * Mathf.Deg2Rad;

                        lr.SetPosition(
                            i,
                            new Vector3(
                                merkez.x + Mathf.Cos(a) * r,
                                merkez.y + Mathf.Sin(a) * r,
                                0f
                            )
                        );
                    }
                }
            }

            yield return null;
        }

        foreach (LineRenderer lr in cizgiler)
        {
            if (lr != null)
                GeciciGorselSil(lr.gameObject);
        }
    }


    // =========================================================
    // SOK DALGASI
    // =========================================================

    private IEnumerator SokDalgasiEfekti(
        Vector2 merkez,
        float maxRadius,
        Color renk)
    {
        GameObject go =
            new GameObject("MiniBoss_SokDalgasi");

        GeciciGorselEkle(go);

        LineRenderer lr =
            go.AddComponent<LineRenderer>();

        lr.useWorldSpace = true;
        lr.loop = true;

        int segment = 36;

        lr.positionCount = segment;

        lr.sortingOrder =
            sprite != null ? sprite.sortingOrder + 2 : 8;

        if (cachedUnlitMat != null)
            lr.sharedMaterial = cachedUnlitMat;

        float sure = 0.20f;
        float t = 0f;

        while (t < sure && lr != null && !isDead)
        {
            if (Time.timeScale > 0f)
            {
                t += Time.deltaTime;

                float oran = Mathf.Clamp01(t / sure);

                float r =
                    Mathf.Lerp(maxRadius * 0.20f, maxRadius, oran);

                float kalinlik =
                    Mathf.Lerp(tehlikeCizgiKalinligi * 1.15f, 0.012f, oran);

                Color c =
                    new Color(
                        renk.r,
                        renk.g,
                        renk.b,
                        Mathf.Lerp(renk.a, 0f, oran)
                    );

                lr.startWidth = kalinlik;
                lr.endWidth = kalinlik;
                lr.startColor = c;
                lr.endColor = c;

                for (int i = 0; i < segment; i++)
                {
                    float aci =
                        (i / (float)segment) * Mathf.PI * 2f;

                    lr.SetPosition(
                        i,
                        new Vector3(
                            merkez.x + Mathf.Cos(aci) * r,
                            merkez.y + Mathf.Sin(aci) * r * 0.65f,
                            0f
                        )
                    );
                }
            }

            yield return null;
        }

        GeciciGorselSil(go);
    }


    // =========================================================
    // GOLGE IZI
    // =========================================================

    private void GolgeIziOlustur()
    {
        if (isDead || sprite == null || sprite.sprite == null)
            return;

        GameObject iz =
            new GameObject("MiniBoss_GolgeIzi");

        GeciciGorselEkle(iz);

        iz.transform.position = transform.position;
        iz.transform.rotation = transform.rotation;
        iz.transform.localScale = transform.localScale;

        SpriteRenderer sr =
            iz.AddComponent<SpriteRenderer>();

        sr.sprite = sprite.sprite;
        sr.flipX = sprite.flipX;

        sr.sortingLayerID = sprite.sortingLayerID;
        sr.sortingOrder = Mathf.Max(0, sprite.sortingOrder - 1);
        sr.color = golgeIziRengi;

        StartCoroutine(GolgeIziSondur(sr, 0.16f));
    }


    private IEnumerator GolgeIziSondur(
        SpriteRenderer sr,
        float sure)
    {
        if (sr == null)
            yield break;

        float t = 0f;

        Color baslangic = sr.color;
        GameObject go = sr.gameObject;

        while (t < sure && sr != null)
        {
            if (Time.timeScale > 0f)
            {
                t += Time.deltaTime;

                float a =
                    Mathf.Lerp(
                        baslangic.a,
                        0f,
                        t / Mathf.Max(0.001f, sure)
                    );

                sr.color =
                    new Color(
                        baslangic.r,
                        baslangic.g,
                        baslangic.b,
                        a
                    );
            }

            yield return null;
        }

        GeciciGorselSil(go);
    }


    // =========================================================
    // SALDIRI SIRASI
    // =========================================================

    private void SirayiDoldur()
    {
        saldiriSirasi.Clear();

        List<SaldiriTuru> havuz =
            new List<SaldiriTuru>
            {
                SaldiriTuru.ChainDash,
                SaldiriTuru.LeapSlam,
                SaldiriTuru.Claw,
                SaldiriTuru.SpikeRain,
                SaldiriTuru.SpikeRain,
                SaldiriTuru.VoidPulse,
                SaldiriTuru.SpikeTrail,
                SaldiriTuru.SpikeWall,
                SaldiriTuru.VoidBeam
            };

        if (projectilePrefab != null)
        {
            havuz.Add(SaldiriTuru.Ranged);
            havuz.Add(SaldiriTuru.Ranged);
            havuz.Add(SaldiriTuru.Ranged);

            havuz.Add(SaldiriTuru.ExplosiveVolley);
            havuz.Add(SaldiriTuru.ExplosiveVolley);
        }

        for (int i = havuz.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);

            SaldiriTuru temp = havuz[i];
            havuz[i] = havuz[j];
            havuz[j] = temp;
        }

        if (havuz.Count > 1 && havuz[0] == sonYapilanSaldiri)
        {
            SaldiriTuru temp = havuz[0];
            havuz[0] = havuz[1];
            havuz[1] = temp;
        }

        foreach (SaldiriTuru tur in havuz)
            saldiriSirasi.Enqueue(tur);
    }


    private int SonrakiDesen(
        Queue<int> queue,
        int patternCount,
        ref int lastPattern)
    {
        if (queue.Count == 0)
        {
            List<int> patterns = new List<int>();

            for (int i = 0; i < patternCount; i++)
                patterns.Add(i);

            for (int i = patterns.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);

                int temp = patterns[i];
                patterns[i] = patterns[j];
                patterns[j] = temp;
            }

            if (patterns.Count > 1 && patterns[0] == lastPattern)
            {
                int temp = patterns[0];
                patterns[0] = patterns[1];
                patterns[1] = temp;
            }

            for (int i = 0; i < patterns.Count; i++)
                queue.Enqueue(patterns[i]);
        }

        int result = queue.Dequeue();

        lastPattern = result;

        return result;
    }


    private SaldiriTuru SonrakiSaldiriyiSec(float mesafe)
    {
        if (saldiriSirasi.Count == 0)
            SirayiDoldur();

        int deneme = saldiriSirasi.Count;

        for (int i = 0; i < deneme; i++)
        {
            SaldiriTuru aday = saldiriSirasi.Dequeue();

            if (
                (aday == SaldiriTuru.Ranged ||
                aday == SaldiriTuru.ExplosiveVolley) &&
                projectilePrefab == null
            )
                continue;

            if (
                aday == SaldiriTuru.Claw &&
                mesafe > clawRange * 0.96f
            )
            {
                saldiriSirasi.Enqueue(aday);
                continue;
            }

            if (
                aday == SaldiriTuru.ChainDash &&
                (
                    mesafe < Mathf.Max(4.2f, minDashMesafesi + 0.7f) ||
                    mesafe > Mathf.Max(maxDashMesafesi, minDashMesafesi + 2f)
                )
            )
            {
                saldiriSirasi.Enqueue(aday);
                continue;
            }

            if (
                aday == SaldiriTuru.LeapSlam &&
                (mesafe < 2.7f || mesafe > 10.5f)
            )
            {
                saldiriSirasi.Enqueue(aday);
                continue;
            }

            if (
                aday == SaldiriTuru.VoidPulse &&
                mesafe > golgeDalgasiYaricapi + 1.2f
            )
            {
                saldiriSirasi.Enqueue(aday);
                continue;
            }

            if (aday != sonYapilanSaldiri)
            {
                sonYapilanSaldiri = aday;
                return aday;
            }

            saldiriSirasi.Enqueue(aday);
        }

        SaldiriTuru fallback;

        if (mesafe <= clawRange * 0.96f)
            fallback = SaldiriTuru.Claw;
        else if (projectilePrefab != null)
            fallback = SaldiriTuru.Ranged;
        else
            fallback = SaldiriTuru.SpikeRain;

        sonYapilanSaldiri = fallback;

        return fallback;
    }


    // =========================================================
    // KOMBO BITIRME
    // =========================================================

    private void KomboDongusunuBitir(bool faz2)
    {
        isDashing = false;
        isLeaping = false;
        hasDealtDashDamageThisDash = false;

        if (!isDead)
        {
            DurumuTemizle();

            stuckMovementTimer = 0f;

            previousFixedPosition =
                rb != null
                ? rb.position
                : (Vector2)transform.position;

            float bekleme = faz2
                ? attackCooldown * faz2SaldiriBeklemeCarpani
                : attackCooldown;

            nextActionTime =
                Time.time + Mathf.Max(0.25f, bekleme);

            isBusy = false;
        }

        activeRoutine = null;
    }


    // =========================================================
    // KOMBO DONGUSU
    // =========================================================

    private IEnumerator KomboDongusuRutini()
    {
        isBusy = true;

        SetWalkingAnim(false);
        SetVelocity(Vector2.zero);
        DurumuTemizle();

        bool faz2 = currentHealth <= maxHealth * 0.5f;

        if (faz2 && !phase2Announced)
            yield return StartCoroutine(Faz2GecisRutini());

        if (isDead || player == null)
        {
            KomboDongusunuBitir(phase2Announced);
            yield break;
        }

        faz2 = phase2Announced;

        float mesafe =
            Vector2.Distance(transform.position, player.position);

        SaldiriTuru secilen =
            SonrakiSaldiriyiSec(mesafe);

        switch (secilen)
        {
            case SaldiriTuru.ChainDash:
                int dashSayisi = faz2 ? 3 : 2;

                yield return StartCoroutine(
                    GenisCapliZincirDashRutini(dashSayisi, faz2)
                );
                break;

            case SaldiriTuru.Claw:
                yield return StartCoroutine(
                    PenceSaldirisiRutini(faz2)
                );
                break;

            case SaldiriTuru.Ranged:
                yield return StartCoroutine(
                    MenzilliSaldiriRutini(faz2)
                );
                break;

            case SaldiriTuru.LeapSlam:
                yield return StartCoroutine(
                    SicrayarakEzmeRutini(faz2)
                );
                break;

            case SaldiriTuru.SpikeRain:
                yield return StartCoroutine(
                    DikenYagmuruRutini(faz2)
                );
                break;

            case SaldiriTuru.VoidPulse:
                yield return StartCoroutine(
                    GolgeDalgasiRutini(faz2)
                );
                break;

            case SaldiriTuru.SpikeTrail:
                yield return StartCoroutine(
                    TakipliDikenRutini(faz2)
                );
                break;

            case SaldiriTuru.SpikeWall:
                yield return StartCoroutine(
                    DikenDuvariRutini(faz2)
                );
                break;

            case SaldiriTuru.VoidBeam:
                yield return StartCoroutine(
                    VoidBeamRutini(faz2)
                );
                break;

            case SaldiriTuru.ExplosiveVolley:
                yield return StartCoroutine(
                    PatlayiciMermiSalvosu(faz2)
                );
                break;
        }

        KomboDongusunuBitir(faz2);
    }


    // =========================================================
    // IKINCI FAZ GECISI
    // =========================================================

    private IEnumerator Faz2GecisRutini()
    {
        phase2Announced = true;
        phaseTransitionInvuln = true;

        // Ýkinci faz sesini yalnýzca bir kez çal.
        BossSesiCal(
            faz2SesAdi,
            faz2SesSeviyesi
        );

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.20f, 0.24f);

        StartCoroutine(
            SokDalgasiEfekti(
                transform.position,
                4.0f,
                new Color(0.85f, 0.20f, 0.50f, 0.9f)
            )
        );

        if (projectilePrefab != null)
        {
            for (int i = 0; i < 8; i++)
            {
                float aci = i * 45f;

                Vector2 yon = new Vector2(
                    Mathf.Cos(aci * Mathf.Deg2Rad),
                    Mathf.Sin(aci * Mathf.Deg2Rad)
                );

                MermiFirlat(
                    transform.position + (Vector3)(yon * 0.65f),
                    yon,
                    projectileDamage * faz2RadyalMermiHasarCarpani,
                    MiniBossProjectile.GorselTuru.AgirGolgeOrb
                );
            }
        }

        yield return new WaitForSeconds(faz2GecisSuresi);

        phaseTransitionInvuln = false;
    }


    // =========================================================
    // ZINCIR DASH
    // =========================================================

    private IEnumerator GenisCapliZincirDashRutini(
        int tekrarSayisi,
        bool faz2)
    {
        DurumuTemizle();

        int dashCount = Mathf.Clamp(tekrarSayisi, 2, 4);

        float overshoot =
            Mathf.Clamp(dashHedefAsimMesafesi, 0.85f, 1.8f);

        for (int i = 0; i < dashCount; i++)
        {
            if (isDead || player == null)
                break;

            Vector2 start =
                rb != null
                ? rb.position
                : (Vector2)transform.position;

            Vector2 predicted =
                ArenaIcineAl(OngoruluPlayerPozisyonu(0.16f));

            Vector2 direction =
                (predicted - start).sqrMagnitude > 0.001f
                ? (predicted - start).normalized
                : Vector2.right;

            Vector2 destination =
                ArenaIcineAl(predicted + direction * overshoot);

            SetVelocity(Vector2.zero);
            SetWalkingAnim(false);

            DashRotasyonuAyarla(direction);

            // Dash hazýrlýk uyarýsý.
            BossSesiCal(
                dashHazirlikSesAdi,
                uyariSesSeviyesi
            );

            if (sprite != null)
            {
                Color charge = faz2
                    ? new Color(0.96f, 0.16f, 0.38f, 1f)
                    : new Color(0.64f, 0.32f, 0.84f, 1f);

                sprite.color =
                    Color.Lerp(NormalSpriteRengi(), charge, 0.78f);
            }

            LineRenderer telegraph =
                DashHattiOlustur(start, destination);

            float warning =
                Mathf.Clamp(
                    Mathf.Max(dashHazirlikSuresi, playerTargetDashWarning) *
                    (faz2 ? 0.88f : 1f),
                    faz2 ? 0.52f : 0.62f,
                    0.90f
                );

            float warningTimer = 0f;

            while (warningTimer < warning)
            {
                if (isDead || player == null)
                {
                    if (telegraph != null)
                        GeciciGorselSil(telegraph.gameObject);

                    isDashing = false;
                    SetVelocity(Vector2.zero);
                    DurumuTemizle();

                    yield break;
                }

                if (Time.timeScale > 0f)
                {
                    warningTimer += Time.deltaTime;

                    float lockMoment = warning - 0.22f;

                    if (warningTimer < lockMoment)
                    {
                        predicted =
                            ArenaIcineAl(OngoruluPlayerPozisyonu(0.12f));

                        Vector2 toTarget = predicted - start;

                        if (toTarget.sqrMagnitude > 0.001f)
                        {
                            direction = toTarget.normalized;

                            destination =
                                ArenaIcineAl(predicted + direction * overshoot);

                            DashRotasyonuAyarla(direction);

                            DashHattiniGuncelle(
                                telegraph,
                                start,
                                destination
                            );
                        }
                    }

                    float progress =
                        Mathf.Clamp01(warningTimer / warning);

                    if (telegraph != null)
                    {
                        float pulse =
                            0.90f + Mathf.Sin(warningTimer * 25f) * 0.10f;

                        telegraph.startWidth =
                            Mathf.Lerp(0.46f, 0.30f, progress) * pulse;

                        telegraph.endWidth =
                            Mathf.Lerp(0.16f, 0.07f, progress);
                    }
                }

                yield return null;
            }

            if (telegraph != null)
                GeciciGorselSil(telegraph.gameObject);

            if (isDead || player == null)
                yield break;

            Vector2 travel = destination - start;

            float travelDistance = travel.magnitude;

            if (travelDistance < 1.0f)
            {
                predicted =
                    ArenaIcineAl(OngoruluPlayerPozisyonu(0.08f));

                travel = predicted - start;
                travelDistance = travel.magnitude;
            }

            if (travelDistance < 0.5f)
                break;

            direction = travel.normalized;

            DashRotasyonuAyarla(direction);

            isDashing = true;
            hasDealtDashDamageThisDash = false;

            // Gerçek dash baþlama sesi.
            BossSesiCal(
                dashSesAdi,
                saldiriSesSeviyesi
            );

            TriggerAnim("Dash");

            if (!hasDashTrigger)
                SetWalkingAnim(true);

            Vector3 dashScale = new Vector3(
                temelScale.x * 0.90f,
                temelScale.y * 1.10f,
                temelScale.z
            );

            transform.localScale = dashScale;

            float speedNow =
                playerTargetDashSpeed * (faz2 ? 1.12f : 1f);

            speedNow = Mathf.Max(speedNow, dashSpeed);

            float travelTime =
                Mathf.Clamp(
                    travelDistance / speedNow,
                    0.23f,
                    maxDashSure
                );

            float elapsed = 0f;
            float trailTimer = 0f;

            while (elapsed < travelTime)
            {
                if (isDead)
                {
                    isDashing = false;
                    hasDealtDashDamageThisDash = false;

                    SetVelocity(Vector2.zero);
                    DurumuTemizle();

                    yield break;
                }

                if (Time.timeScale > 0f)
                {
                    float progress =
                        Mathf.Clamp01(elapsed / travelTime);

                    float speedCurve =
                        progress < 0.18f
                        ? Mathf.Lerp(0.78f, 1.12f, progress / 0.18f)
                        : Mathf.Lerp(1.12f, 0.88f, (progress - 0.18f) / 0.82f);

                    SetVelocity(direction * speedNow * speedCurve);

                    trailTimer += Time.deltaTime;

                    if (
                        golgeIziAktif &&
                        trailTimer >= Mathf.Max(0.018f, dashAfterImageInterval)
                    )
                    {
                        trailTimer = 0f;
                        GolgeIziOlustur();
                    }

                    elapsed += Time.deltaTime;
                }

                yield return null;
            }

            bool hitPlayer = hasDealtDashDamageThisDash;

            isDashing = false;
            hasDealtDashDamageThisDash = false;

            SetVelocity(Vector2.zero);
            DurumuTemizle();
            SetWalkingAnim(false);

            if (hitPlayer)
            {
                if (KameraTakip.Instance != null)
                    KameraTakip.Instance.Sars(0.12f, 0.13f);

                StartCoroutine(
                    SokDalgasiEfekti(
                        transform.position,
                        1.35f,
                        faz2
                            ? new Color(0.92f, 0.18f, 0.42f, 0.82f)
                            : new Color(0.58f, 0.30f, 0.78f, 0.78f)
                    )
                );
            }

            if (i < dashCount - 1)
            {
                yield return new WaitForSeconds(
                    Mathf.Max(0.46f, dashArasiDodgePenceresi) *
                    (faz2 ? 0.96f : 1.08f)
                );
            }
        }

        SetVelocity(Vector2.zero);

        isDashing = false;
        hasDealtDashDamageThisDash = false;

        yield return new WaitForSeconds(0.22f);
    }


    // =========================================================
    // PENCE SALDIRISI
    // =========================================================

    private IEnumerator PenceSaldirisiRutini(bool faz2)
    {
        if (
            player == null ||
            Vector2.Distance(transform.position, player.position) >
            clawRange * 1.05f
        )
            yield break;

        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        Vector2 saldiriYonu = player != null
            ? ((Vector2)player.position - (Vector2)transform.position).normalized
            : Vector2.right;

        if (saldiriYonu.sqrMagnitude < 0.001f)
            saldiriYonu = Vector2.right;

        HizayiYonleEsitle(saldiriYonu);

        TriggerAnim("ClawAttack");

        // Pençe saldýrý sesi.
        BossSesiCal(
            penceSesAdi,
            saldiriSesSeviyesi
        );

        float hazirlik =
            faz2
            ? clawHazirlikSuresi * 0.88f
            : clawHazirlikSuresi;

        yield return new WaitForSeconds(hazirlik);

        if (isDead)
            yield break;

        Vector2 saldiriMerkezi = transform.position;

        StartCoroutine(
            PenceSavurmaEfekti(
                saldiriMerkezi,
                saldiriYonu,
                clawRange
            )
        );

        if (player != null)
        {
            Vector2 fark =
                (Vector2)player.position - saldiriMerkezi;

            float mesafe = fark.magnitude;

            if (mesafe <= clawRange)
            {
                float yonUyumu =
                    fark.sqrMagnitude > 0.001f
                    ? Vector2.Dot(saldiriYonu, fark.normalized)
                    : 1f;

                if (yonUyumu >= 0.30f || mesafe < 0.85f)
                {
                    IDamageable target =
                        player.GetComponentInParent<IDamageable>();

                    if (target == null)
                        target = player.GetComponent<IDamageable>();

                    if (target != null)
                    {
                        target.TakeDamage(
                            clawDamage,
                            fark.normalized
                        );

                        // Yalnýzca pençe gerçekten isabet ederse.
                        BossSesiCal(
                            penceIsabetSesAdi,
                            darbeSesSeviyesi
                        );
                    }
                }
            }
        }

        yield return new WaitForSeconds(clawRecoverySuresi);
    }


    // =========================================================
    // MENZILLI SALDIRI
    // =========================================================

    private IEnumerator MenzilliSaldiriRutini(bool faz2)
    {
        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        if (projectilePrefab == null || player == null)
            yield break;

        HizayiHedefXEsitle(player.position.x);

        TriggerAnim("RangedAttack");

        // Menzilli saldýrý hazýrlýk sesi.
        BossSesiCal(
            menzilliHazirlikSesAdi,
            uyariSesSeviyesi
        );

        yield return new WaitForSeconds(
            rangedHazirlikSuresi * (faz2 ? 0.90f : 1f)
        );

        if (isDead || player == null)
            yield break;

        // Her salvo/desen baþlangýcýnda yalnýzca bir atýþ sesi.
        BossSesiCal(
            menzilliAtisSesAdi,
            saldiriSesSeviyesi
        );

        int pattern =
            SonrakiDesen(
                projectilePatternQueue,
                12,
                ref lastProjectilePattern
            );

        Vector3 origin = GetFirePosition();

        Vector2 aim =
            (OngoruluPlayerPozisyonu(0.30f) - (Vector2)origin).normalized;

        if (aim.sqrMagnitude < 0.001f)
            aim = Vector2.right;

        Vector2 side = new Vector2(-aim.y, aim.x);

        switch (pattern)
        {
            case 0:
                {
                    int count = faz2 ? 7 : 5;
                    float spread = faz2 ? 62f : 50f;

                    for (int i = 0; i < count; i++)
                    {
                        float angle =
                            -spread * 0.5f +
                            spread * i / Mathf.Max(1f, count - 1f);

                        bool center = i == count / 2;

                        var style = center
                            ? MiniBossProjectile.GorselTuru.AgirGolgeOrb
                            : (
                                i % 2 == 0
                                ? MiniBossProjectile.GorselTuru.KeskinDiken
                                : MiniBossProjectile.GorselTuru.KanIgnesi
                            );

                        float size =
                            center
                            ? 1.35f
                            : Random.Range(0.72f, 0.94f);

                        float speed =
                            center
                            ? 0.78f
                            : Random.Range(0.96f, 1.10f);

                        MermiFirlat(
                            origin,
                            (Quaternion.Euler(0f, 0f, angle) * aim).normalized,
                            projectileDamage * (center ? 1.0f : 0.62f),
                            style,
                            size,
                            speed
                        );
                    }

                    break;
                }

            case 1:
                {
                    int waveCount = faz2 ? 3 : 2;

                    for (int wave = 0; wave < waveCount; wave++)
                    {
                        Vector2 currentAim =
                            (OngoruluPlayerPozisyonu(0.18f) -
                            (Vector2)GetFirePosition()).normalized;

                        if (currentAim.sqrMagnitude < 0.001f)
                            currentAim = aim;

                        for (int shot = -1; shot <= 1; shot++)
                        {
                            Vector2 dir =
                                (
                                    Quaternion.Euler(
                                        0f,
                                        0f,
                                        shot * (faz2 ? 9f : 11f)
                                    ) * currentAim
                                ).normalized;

                            float size = shot == 0 ? 1.12f : 0.78f;

                            MermiFirlat(
                                GetFirePosition(),
                                dir,
                                projectileDamage * (shot == 0 ? 0.84f : 0.58f),
                                shot == 0
                                    ? MiniBossProjectile.GorselTuru.KanDamla
                                    : MiniBossProjectile.GorselTuru.KanIgnesi,
                                size,
                                shot == 0 ? 0.88f : 1.08f
                            );
                        }

                        if (wave < waveCount - 1)
                            yield return new WaitForSeconds(faz2 ? 0.30f : 0.40f);
                    }

                    break;
                }

            case 2:
                {
                    int count = faz2 ? 14 : 11;
                    float spread = faz2 ? 112f : 94f;
                    float jitter = Random.Range(-9f, 9f);

                    for (int i = 0; i < count; i++)
                    {
                        float t =
                            count <= 1
                            ? 0.5f
                            : i / (float)(count - 1);

                        float angle =
                            Mathf.Lerp(-spread * 0.5f, spread * 0.5f, t) +
                            jitter +
                            Random.Range(-3f, 3f);

                        Vector2 dir =
                            (Quaternion.Euler(0f, 0f, angle) * aim).normalized;

                        MermiFirlat(
                            origin,
                            dir,
                            projectileDamage * 0.42f,
                            i % 3 == 0
                                ? MiniBossProjectile.GorselTuru.KeskinDiken
                                : MiniBossProjectile.GorselTuru.RuhParcasi,
                            Random.Range(0.62f, 0.88f),
                            Random.Range(0.86f, 1.10f)
                        );
                    }

                    break;
                }

            case 3:
                {
                    int count = faz2 ? 6 : 4;

                    for (int i = 0; i < count; i++)
                    {
                        Vector2 currentAim =
                            (OngoruluPlayerPozisyonu(0.20f) -
                            (Vector2)GetFirePosition()).normalized;

                        float angle =
                            (i - (count - 1) * 0.5f) *
                            (faz2 ? 8f : 10f);

                        currentAim =
                            (Quaternion.Euler(0f, 0f, angle) * currentAim).normalized;

                        MermiTakipliFirlat(
                            GetFirePosition(),
                            currentAim,
                            projectileDamage * 0.40f,
                            MiniBossProjectile.GorselTuru.KanIgnesi,
                            faz2 ? 0.34f : 0.42f,
                            faz2 ? 72f : 60f,
                            takipliMermiHizi * (faz2 ? 1.04f : 0.94f),
                            0.72f
                        );

                        if (i < count - 1)
                            yield return new WaitForSeconds(faz2 ? 0.15f : 0.19f);
                    }

                    break;
                }

            case 4:
                {
                    int count = faz2 ? 9 : 7;
                    float start = Random.Range(0f, 360f);
                    float angularSpeed = faz2 ? 235f : 205f;
                    float duration = faz2 ? 0.88f : 1.05f;

                    for (int i = 0; i < count; i++)
                    {
                        float angle = start + 360f * i / count;

                        Vector2 radial = new Vector2(
                            Mathf.Cos(angle * Mathf.Deg2Rad),
                            Mathf.Sin(angle * Mathf.Deg2Rad)
                        );

                        MermiYorungeFirlat(
                            (Vector2)transform.position + radial * 0.7f,
                            radial,
                            projectileDamage * 0.48f,
                            MiniBossProjectile.GorselTuru.YarikKuresi,
                            transform,
                            angle,
                            faz2 ? 1.15f : 0.95f,
                            duration,
                            angularSpeed,
                            0.90f
                        );
                    }

                    break;
                }

            case 5:
                {
                    int count = faz2 ? 16 : 12;

                    float rotation =
                        Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - 22f;

                    for (int i = 0; i < count; i++)
                    {
                        float angle =
                            rotation + i * (faz2 ? 31f : 37f);

                        Vector2 dir = new Vector2(
                            Mathf.Cos(angle * Mathf.Deg2Rad),
                            Mathf.Sin(angle * Mathf.Deg2Rad)
                        );

                        MermiFirlat(
                            origin,
                            dir,
                            projectileDamage * 0.36f,
                            i % 4 == 0
                                ? MiniBossProjectile.GorselTuru.KanDamla
                                : MiniBossProjectile.GorselTuru.KeskinDiken,
                            i % 4 == 0 ? 1.08f : 0.66f,
                            i % 3 == 0 ? 0.78f : 1.08f
                        );

                        if (i < count - 1)
                            yield return new WaitForSeconds(faz2 ? 0.045f : 0.06f);
                    }

                    break;
                }

            case 6:
                {
                    int count = faz2 ? 18 : 14;

                    float targetAngle =
                        Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

                    float rotation =
                        targetAngle - (360f / count) * 0.5f;

                    for (int i = 0; i < count; i++)
                    {
                        float angle =
                            rotation + 360f * i / count;

                        Vector2 dir = new Vector2(
                            Mathf.Cos(angle * Mathf.Deg2Rad),
                            Mathf.Sin(angle * Mathf.Deg2Rad)
                        );

                        MermiFirlat(
                            origin,
                            dir,
                            projectileDamage * (faz2 ? 0.42f : 0.46f),
                            i % 4 == 0
                                ? MiniBossProjectile.GorselTuru.AgirGolgeOrb
                                : MiniBossProjectile.GorselTuru.RuhParcasi,
                            i % 4 == 0 ? 0.96f : 0.70f,
                            i % 4 == 0 ? 0.82f : 1.0f
                        );
                    }

                    break;
                }

            case 7:
                {
                    for (int wave = 0; wave < 2; wave++)
                    {
                        Vector2 currentAim =
                            (OngoruluPlayerPozisyonu(0.23f) -
                            (Vector2)GetFirePosition()).normalized;

                        float baseAngle = wave == 0 ? -14f : 14f;

                        int count = faz2 ? 7 : 5;

                        for (int i = 0; i < count; i++)
                        {
                            float angle =
                                baseAngle + (i - (count - 1) * 0.5f) * 12f;

                            Vector2 dir =
                                (Quaternion.Euler(0f, 0f, angle) * currentAim).normalized;

                            MermiFirlat(
                                GetFirePosition(),
                                dir,
                                projectileDamage * 0.50f,
                                i % 2 == 0
                                    ? MiniBossProjectile.GorselTuru.KeskinDiken
                                    : MiniBossProjectile.GorselTuru.KanIgnesi,
                                i % 2 == 0 ? 0.86f : 0.66f,
                                1.03f
                            );
                        }

                        if (wave == 0)
                            yield return new WaitForSeconds(faz2 ? 0.32f : 0.44f);
                    }

                    break;
                }

            case 8:
                {
                    int count = faz2 ? 4 : 3;

                    for (int i = 0; i < count; i++)
                    {
                        Vector2 currentAim =
                            (OngoruluPlayerPozisyonu(0.32f) -
                            (Vector2)GetFirePosition()).normalized;

                        float offset =
                            (i - (count - 1) * 0.5f) * 13f;

                        currentAim =
                            (Quaternion.Euler(0f, 0f, offset) * currentAim).normalized;

                        MermiTakipliFirlat(
                            GetFirePosition(),
                            currentAim,
                            projectileDamage * 0.66f,
                            MiniBossProjectile.GorselTuru.AgirGolgeOrb,
                            faz2 ? 0.56f : 0.68f,
                            faz2 ? 58f : 48f,
                            faz2 ? 6.7f : 6.2f,
                            1.24f
                        );

                        if (i < count - 1)
                            yield return new WaitForSeconds(faz2 ? 0.27f : 0.34f);
                    }

                    break;
                }

            case 9:
                {
                    int count = faz2 ? 9 : 7;

                    Vector2 baseAim =
                        (OngoruluPlayerPozisyonu(0.38f) -
                        (Vector2)GetFirePosition()).normalized;

                    for (int i = 0; i < count; i++)
                    {
                        float offset =
                            (i - (count - 1) * 0.5f) *
                            (faz2 ? 10f : 12f);

                        Vector2 dir =
                            (Quaternion.Euler(0f, 0f, offset) * baseAim).normalized;

                        MermiGezginFirlat(
                            GetFirePosition(),
                            dir,
                            projectileDamage * 0.38f,
                            MiniBossProjectile.GorselTuru.RuhParcasi,
                            0.52f + (i % 3) * 0.10f,
                            faz2 ? 3.0f : 2.5f,
                            faz2 ? 7.8f : 7.0f,
                            0.72f
                        );

                        if (i < count - 1)
                            yield return new WaitForSeconds(faz2 ? 0.055f : 0.075f);
                    }

                    break;
                }

            case 10:
                {
                    int count = faz2 ? 4 : 3;

                    for (int i = 0; i < count; i++)
                    {
                        Vector2 currentAim =
                            (OngoruluPlayerPozisyonu(0.30f) -
                            (Vector2)GetFirePosition()).normalized;

                        float offset =
                            (i - (count - 1) * 0.5f) *
                            (faz2 ? 8f : 11f);

                        Vector2 dir =
                            (Quaternion.Euler(0f, 0f, offset) * currentAim).normalized;

                        MermiPatlayiciFirlat(
                            GetFirePosition(),
                            dir,
                            projectileDamage * (faz2 ? 0.82f : 0.76f),
                            MiniBossProjectile.GorselTuru.AgirGolgeOrb,
                            faz2 ? 1.85f : 1.60f,
                            4,
                            faz2 ? 2.05f : 2.25f,
                            0.82f,
                            faz2 ? 1.08f : 1.02f
                        );

                        if (i < count - 1)
                            yield return new WaitForSeconds(faz2 ? 0.34f : 0.42f);
                    }

                    break;
                }

            default:
                {
                    Vector2 targetPoint =
                        ArenaIcineAl(OngoruluPlayerPozisyonu(0.42f));

                    float warning = faz2 ? 0.68f : 0.82f;

                    TehlikeIsaretCifti marker =
                        TehlikeAlaniIsaretiOlustur(targetPoint, 2.35f);

                    aktifTehlikeIsareti = marker;

                    float t = 0f;

                    while (t < warning)
                    {
                        if (isDead || player == null)
                        {
                            TehlikeIsaretiniYokEt(marker);
                            yield break;
                        }

                        if (Time.timeScale > 0f)
                        {
                            t += Time.deltaTime;

                            marker.Guncelle(
                                targetPoint,
                                2.35f,
                                Mathf.Clamp01(t / warning)
                            );
                        }

                        yield return null;
                    }

                    TehlikeIsaretiniYokEt(marker);

                    int count = faz2 ? 8 : 6;

                    float ringRadius = faz2 ? 3.2f : 2.85f;

                    for (int i = 0; i < count; i++)
                    {
                        float angle =
                            360f * i / count + Random.Range(-3f, 3f);

                        Vector2 radial = new Vector2(
                            Mathf.Cos(angle * Mathf.Deg2Rad),
                            Mathf.Sin(angle * Mathf.Deg2Rad)
                        );

                        Vector2 spawn =
                            ArenaIcineAl(targetPoint + radial * ringRadius);

                        MermiFirlat(
                            spawn,
                            -radial,
                            projectileDamage * 0.44f,
                            MiniBossProjectile.GorselTuru.RuhParcasi,
                            0.78f,
                            0.92f
                        );
                    }

                    break;
                }
        }

        yield return new WaitForSeconds(0.28f);
    }


    // =========================================================
    // TAKIPLI MERMI
    // =========================================================

    private void MermiTakipliFirlat(
        Vector3 position,
        Vector2 direction,
        float damageValue,
        MiniBossProjectile.GorselTuru style,
        float delay,
        float turnSpeed,
        float speedOverride,
        float sizeMultiplier = 1f)
    {
        if (projectilePrefab == null)
            return;

        GameObject obj =
            Instantiate(projectilePrefab, position, Quaternion.identity);

        MiniBossProjectile projectile =
            obj.GetComponent<MiniBossProjectile>();

        if (projectile == null)
        {
            projectile =
                obj.GetComponentInChildren<MiniBossProjectile>(true);
        }

        if (projectile != null)
        {
            obj.transform.localScale *=
                Mathf.Clamp(sizeMultiplier, 0.5f, 1.8f);

            float turnCap =
                Mathf.Clamp(takipliMermiDonusHizi, 48f, 76f) *
                (phase2Announced ? 1.10f : 1f);

            float speedCap =
                Mathf.Clamp(takipliMermiHizi, 5.8f, 6.8f) *
                (phase2Announced ? 1.08f : 1f);

            projectile.LaunchHoming(
                direction,
                damageValue,
                style,
                player,
                Mathf.Min(turnSpeed, turnCap),
                delay,
                Mathf.Min(speedOverride, speedCap)
            );
        }
        else
        {
            Debug.LogError(
                "MiniBossProjectile prefabýnda MiniBossProjectile bileþeni bulunamadý!",
                obj
            );

            Destroy(obj, 4.5f);
        }
    }


    // =========================================================
    // GEZGIN MERMI
    // =========================================================

    private void MermiGezginFirlat(
        Vector3 position,
        Vector2 direction,
        float damageValue,
        MiniBossProjectile.GorselTuru style,
        float amplitude,
        float frequency,
        float speedOverride,
        float sizeMultiplier = 1f)
    {
        if (projectilePrefab == null)
            return;

        GameObject obj =
            Instantiate(projectilePrefab, position, Quaternion.identity);

        MiniBossProjectile projectile =
            obj.GetComponent<MiniBossProjectile>();

        if (projectile == null)
        {
            projectile =
                obj.GetComponentInChildren<MiniBossProjectile>(true);
        }

        if (projectile != null)
        {
            obj.transform.localScale *=
                Mathf.Clamp(sizeMultiplier, 0.5f, 1.8f);

            projectile.LaunchWandering(
                direction,
                damageValue,
                style,
                amplitude,
                frequency,
                speedOverride
            );
        }
        else
        {
            Debug.LogError(
                "MiniBossProjectile prefabýnda MiniBossProjectile bileþeni bulunamadý!",
                obj
            );

            Destroy(obj, 4.5f);
        }
    }


    // =========================================================
    // PATLAYICI MERMI
    // =========================================================

    private void MermiPatlayiciFirlat(
        Vector3 position,
        Vector2 direction,
        float damageValue,
        MiniBossProjectile.GorselTuru style,
        float radius,
        int fragmentCount,
        float fuseTime,
        float damageScale,
        float speedScale)
    {
        if (projectilePrefab == null)
            return;

        GameObject obj =
            Instantiate(projectilePrefab, position, Quaternion.identity);

        obj.transform.localScale *= 1.22f;

        MiniBossProjectile projectile =
            obj.GetComponent<MiniBossProjectile>();

        if (projectile == null)
        {
            projectile =
                obj.GetComponentInChildren<MiniBossProjectile>(true);
        }

        if (projectile != null)
        {
            projectile.speed =
                Mathf.Max(1f, projectile.speed * speedScale);

            projectile.LaunchExplosive(
                direction,
                damageValue,
                style,
                radius,
                fragmentCount,
                fuseTime,
                damageScale
            );
        }
        else
        {
            Debug.LogError(
                "MiniBossProjectile prefabýnda MiniBossProjectile bileþeni bulunamadý!",
                obj
            );

            Destroy(obj, 4.5f);
        }
    }


    // =========================================================
    // YORUNGE MERMI
    // =========================================================

    private void MermiYorungeFirlat(
        Vector3 position,
        Vector2 releaseDirection,
        float damageValue,
        MiniBossProjectile.GorselTuru style,
        Transform orbitCenter,
        float startAngle,
        float radius,
        float orbitDuration,
        float angularSpeed,
        float sizeMultiplier = 1f)
    {
        if (projectilePrefab == null)
            return;

        GameObject obj =
            Instantiate(projectilePrefab, position, Quaternion.identity);

        MiniBossProjectile projectile =
            obj.GetComponent<MiniBossProjectile>();

        if (projectile == null)
        {
            projectile =
                obj.GetComponentInChildren<MiniBossProjectile>(true);
        }

        if (projectile != null)
        {
            obj.transform.localScale *=
                Mathf.Clamp(sizeMultiplier, 0.5f, 1.8f);

            projectile.LaunchOrbitThenRelease(
                releaseDirection,
                damageValue,
                style,
                orbitCenter,
                startAngle,
                radius,
                orbitDuration,
                angularSpeed
            );
        }
        else
        {
            Debug.LogError(
                "MiniBossProjectile prefabýnda MiniBossProjectile bileþeni bulunamadý!",
                obj
            );

            Destroy(obj, 4.5f);
        }
    }


    // =========================================================
    // ATIS POZISYONU
    // =========================================================

    private Vector3 GetFirePosition()
    {
        if (firePoint != null)
            return firePoint.position;

        Vector2 yon = player != null
            ? ((Vector2)player.position - (Vector2)transform.position).normalized
            : Vector2.right;

        return transform.position + (Vector3)(yon * 0.85f);
    }


    // =========================================================
    // NORMAL MERMI FIRLATMA
    // =========================================================

    private void MermiFirlat(
        Vector3 pozisyon,
        Vector2 yon,
        float hasar,
        MiniBossProjectile.GorselTuru gorselTuru =
            MiniBossProjectile.GorselTuru.AgirGolgeOrb,
        float sizeMultiplier = 1f,
        float speedMultiplier = 1f)
    {
        if (projectilePrefab == null)
            return;

        GameObject mermiObj =
            Instantiate(projectilePrefab, pozisyon, Quaternion.identity);

        MiniBossProjectile proj =
            mermiObj.GetComponent<MiniBossProjectile>();

        if (proj == null)
        {
            proj =
                mermiObj.GetComponentInChildren<MiniBossProjectile>(true);
        }

        if (proj != null)
        {
            mermiObj.transform.localScale *=
                Mathf.Clamp(sizeMultiplier, 0.5f, 1.8f);

            proj.speed =
                Mathf.Max(
                    1f,
                    proj.speed * Mathf.Clamp(speedMultiplier, 0.55f, 1.5f)
                );

            proj.LaunchWithStyle(
                yon,
                hasar,
                gorselTuru
            );
        }
        else
        {
            Debug.LogError(
                "MiniBossProjectile prefabýnda MiniBossProjectile bileþeni bulunamadý!",
                mermiObj
            );

            Destroy(mermiObj, 4.5f);
        }
    }


    // =========================================================
    // PATLAYICI MERMI SALVOSU
    // =========================================================

    private IEnumerator PatlayiciMermiSalvosu(bool faz2)
    {
        if (player == null || projectilePrefab == null)
            yield break;

        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        TriggerAnim("RangedAttack");

        BossSesiCal(
            patlayiciHazirlikSesAdi,
            uyariSesSeviyesi
        );

        yield return new WaitForSeconds(
            rangedHazirlikSuresi * (faz2 ? 0.88f : 1f)
        );

        BossSesiCal(
            patlayiciAtisSesAdi,
            saldiriSesSeviyesi
        );

        int count = faz2 ? 4 : 3;

        for (int i = 0; i < count; i++)
        {
            if (isDead || player == null)
                yield break;

            Vector2 aim =
                (OngoruluPlayerPozisyonu(0.32f) -
                (Vector2)GetFirePosition()).normalized;

            float offset =
                (i - (count - 1) * 0.5f) * 12f;

            aim =
                (Quaternion.Euler(0f, 0f, offset) * aim).normalized;

            MermiPatlayiciFirlat(
                GetFirePosition(),
                aim,
                projectileDamage * (faz2 ? 0.86f : 0.78f),
                i == count / 2
                    ? MiniBossProjectile.GorselTuru.YarikKuresi
                    : MiniBossProjectile.GorselTuru.AgirGolgeOrb,
                faz2 ? 1.95f : 1.72f,
                faz2 ? 5 : 4,
                faz2 ? 2.0f : 2.25f,
                0.86f,
                faz2 ? 1.20f : 1.10f
            );

            if (i < count - 1)
                yield return new WaitForSeconds(faz2 ? 0.30f : 0.38f);
        }

        yield return new WaitForSeconds(0.42f);
    }


    // =========================================================
    // VOID BEAM BITIS NOKTASI
    // =========================================================

    private Vector2 IsinBitisiniBul(
        Vector2 start,
        Vector2 aimPoint)
    {
        Vector2 direction = aimPoint - start;

        if (direction.sqrMagnitude < 0.001f)
        {
            direction =
                player != null
                ? (Vector2)player.position - start
                : Vector2.right;
        }

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.right;

        direction.Normalize();

        float maxDistance = 40f;

        const float epsilon = 0.05f;

        if (direction.x > epsilon)
        {
            maxDistance =
                Mathf.Min(
                    maxDistance,
                    (arenaMax.x - start.x) / direction.x
                );
        }
        else if (direction.x < -epsilon)
        {
            maxDistance =
                Mathf.Min(
                    maxDistance,
                    (arenaMin.x - start.x) / direction.x
                );
        }

        if (direction.y > epsilon)
        {
            maxDistance =
                Mathf.Min(
                    maxDistance,
                    (arenaMax.y - start.y) / direction.y
                );
        }
        else if (direction.y < -epsilon)
        {
            maxDistance =
                Mathf.Min(
                    maxDistance,
                    (arenaMin.y - start.y) / direction.y
                );
        }

        maxDistance =
            Mathf.Clamp(maxDistance, 0.75f, 40f);

        RaycastHit2D[] hits =
            Physics2D.RaycastAll(start, direction, maxDistance);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i].collider;

            if (
                hit == null ||
                hit.isTrigger ||
                hit.transform.root == transform.root
            )
                continue;

            if (
                hit.tag == "Wall" ||
                hit.gameObject.layer == LayerMask.NameToLayer("Wall")
            )
            {
                maxDistance =
                    Mathf.Min(
                        maxDistance,
                        Mathf.Max(0.55f, hits[i].distance - 0.10f)
                    );
            }
        }

        return start + direction * maxDistance;
    }


    // =========================================================
    // VOID BEAM
    // =========================================================

    private IEnumerator VoidBeamRutini(bool faz2)
    {
        if (player == null)
            yield break;

        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        TriggerAnim("RangedAttack");

        BossSesiCal(
            voidBeamHazirlikSesAdi,
            uyariSesSeviyesi
        );

        Vector2 start = GetFirePosition();

        Vector2 end =
            IsinBitisiniBul(
                start,
                OngoruluPlayerPozisyonu(0.22f)
            );

        GameObject outerObject =
            new GameObject("MiniBoss_VoidBeam_Telegraph");

        GeciciGorselEkle(outerObject);

        LineRenderer outer =
            outerObject.AddComponent<LineRenderer>();

        outer.useWorldSpace = true;
        outer.positionCount = 2;
        outer.startWidth = 0.20f;
        outer.endWidth = 0.09f;

        outer.sortingLayerID =
            sprite != null ? sprite.sortingLayerID : 0;

        outer.sortingOrder =
            sprite != null ? sprite.sortingOrder + 5 : 16;

        outer.startColor = new Color(0.70f, 0.22f, 0.58f, 0.55f);
        outer.endColor = new Color(0.70f, 0.22f, 0.58f, 0.18f);

        if (cachedUnlitMat != null)
            outer.sharedMaterial = cachedUnlitMat;

        GameObject coreObject =
            new GameObject("MiniBoss_VoidBeam_Core");

        GeciciGorselEkle(coreObject);

        LineRenderer core =
            coreObject.AddComponent<LineRenderer>();

        core.useWorldSpace = true;
        core.positionCount = 2;
        core.startWidth = 0.045f;
        core.endWidth = 0.025f;

        core.sortingLayerID = outer.sortingLayerID;
        core.sortingOrder = outer.sortingOrder + 1;

        core.startColor = new Color(1f, 0.72f, 0.86f, 0.88f);
        core.endColor = new Color(0.82f, 0.30f, 0.62f, 0.56f);

        if (cachedUnlitMat != null)
            core.sharedMaterial = cachedUnlitMat;

        float warning = faz2 ? 0.68f : 0.86f;
        float timer = 0f;

        while (timer < warning)
        {
            if (isDead || player == null)
            {
                GeciciGorselSil(outerObject);
                GeciciGorselSil(coreObject);
                yield break;
            }

            if (Time.timeScale > 0f)
            {
                timer += Time.deltaTime;

                if (timer < warning - 0.18f)
                {
                    end =
                        IsinBitisiniBul(
                            start,
                            OngoruluPlayerPozisyonu(0.18f)
                        );
                }

                outer.SetPosition(0, start);
                outer.SetPosition(1, end);

                core.SetPosition(0, start);
                core.SetPosition(1, end);

                float pulse =
                    0.9f + Mathf.Sin(timer * 24f) * 0.10f;

                float progress =
                    Mathf.Clamp01(timer / warning);

                outer.startWidth =
                    Mathf.Lerp(0.18f, faz2 ? 0.38f : 0.32f, progress) *
                    pulse;

                outer.endWidth =
                    Mathf.Lerp(0.08f, faz2 ? 0.24f : 0.20f, progress);
            }

            yield return null;
        }

        // Iþýn ateþleniyor.
        BossSesiCal(
            voidBeamSesAdi,
            saldiriSesSeviyesi
        );

        outer.startColor = new Color(0.96f, 0.18f, 0.42f, 0.96f);
        outer.endColor = new Color(0.82f, 0.18f, 0.52f, 0.82f);

        outer.startWidth = faz2 ? 0.76f : 0.66f;
        outer.endWidth = faz2 ? 0.56f : 0.46f;

        core.startColor = Color.white;
        core.endColor = new Color(1f, 0.66f, 0.82f, 0.96f);

        core.startWidth = faz2 ? 0.15f : 0.12f;
        core.endWidth = 0.07f;

        outer.SetPosition(0, start);
        outer.SetPosition(1, end);

        core.SetPosition(0, start);
        core.SetPosition(1, end);

        float beamDistance =
            NoktaninCizgiyeUzakligi(
                (Vector2)player.position,
                start,
                end
            );

        float hitRadius = faz2 ? 0.78f : 0.68f;

        if (beamDistance <= hitRadius)
        {
            IDamageable target =
                HasarAlabilirBul(player.gameObject);

            if (target != null)
            {
                Vector2 knock = (end - start).normalized;

                target.TakeDamage(
                    projectileDamage * (faz2 ? 1.22f : 1.08f),
                    knock * 2.4f
                );
            }
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.15f, 0.15f);

        yield return new WaitForSeconds(0.20f);

        GeciciGorselSil(outerObject);
        GeciciGorselSil(coreObject);

        yield return new WaitForSeconds(0.38f);
    }


    private float NoktaninCizgiyeUzakligi(
        Vector2 point,
        Vector2 a,
        Vector2 b)
    {
        Vector2 segment = b - a;

        float lengthSquared = segment.sqrMagnitude;

        if (lengthSquared < 0.0001f)
            return Vector2.Distance(point, a);

        float t =
            Mathf.Clamp01(
                Vector2.Dot(point - a, segment) / lengthSquared
            );

        Vector2 closest = a + segment * t;

        return Vector2.Distance(point, closest);
    }


    // =========================================================
    // DIKEN EKLEME
    // =========================================================

    private void DikenEkle(
        List<DikenVurusu> strikes,
        Vector2 position,
        float delay,
        float radius = -1f,
        float height = -1f,
        float damageMultiplier = 1f,
        int visualVariant = 0)
    {
        if (strikes.Count >= 30)
            return;

        Vector2 safePosition =
            ArenaIcineAl(position);

        float minSpacing =
            Mathf.Max(0.55f, dikenMinimumNoktaAraligi * 0.72f);

        for (int i = 0; i < strikes.Count; i++)
        {
            if (
                Vector2.Distance(
                    strikes[i].position,
                    safePosition
                ) < minSpacing
            )
                return;
        }

        strikes.Add(
            new DikenVurusu(
                safePosition,
                Mathf.Max(0f, delay),
                radius > 0f ? radius : dikenAlanYaricapi,
                height > 0f ? height : dikenYuksekligi,
                Mathf.Clamp(damageMultiplier, 0.25f, 1.25f),
                Mathf.Abs(visualVariant) % 3
            )
        );
    }


    // =========================================================
    // DIKEN DESENI
    // =========================================================

    private List<DikenVurusu> DikenDeseniOlustur(
        int pattern,
        bool faz2)
    {
        List<DikenVurusu> strikes =
            new List<DikenVurusu>();

        Vector2 target =
            ArenaIcineAl(OngoruluPlayerPozisyonu(faz2 ? 0.48f : 0.38f));

        Vector2 velocity = PlayerVelocity();

        Vector2 forward =
            velocity.sqrMagnitude > 0.25f
            ? velocity.normalized
            : ((Vector2)player.position -
            (Vector2)transform.position).normalized;

        if (forward.sqrMagnitude < 0.001f)
            forward = Vector2.right;

        Vector2 side = new Vector2(-forward.y, forward.x);

        float outer = faz2 ? 2.75f : 2.55f;
        float inner = faz2 ? 1.72f : 1.88f;

        switch (pattern)
        {
            case 0:
                for (int i = 0; i < 8; i++)
                {
                    float angle = -76f + i * (152f / 7f);

                    Vector2 dir =
                        Quaternion.Euler(0f, 0f, angle) * forward;

                    DikenEkle(
                        strikes,
                        target + dir * outer,
                        i * 0.045f,
                        0.68f,
                        dikenYuksekligi * 1.02f,
                        0.76f,
                        i % 3
                    );
                }
                break;

            case 1:
                for (int i = 0; i < 5; i++)
                {
                    float angle = -58f + i * 29f;

                    Vector2 dir =
                        Quaternion.Euler(0f, 0f, angle) * forward;

                    DikenEkle(
                        strikes,
                        target + dir * inner,
                        i * 0.055f,
                        0.64f,
                        dikenYuksekligi * 0.92f,
                        0.68f,
                        i % 3
                    );

                    Vector2 outerDir =
                        Quaternion.Euler(0f, 0f, angle + 18f) * forward;

                    DikenEkle(
                        strikes,
                        target + outerDir * outer,
                        0.34f + i * 0.05f,
                        0.60f,
                        dikenYuksekligi * 0.82f,
                        0.56f,
                        (i + 1) % 3
                    );
                }
                break;

            case 2:
                for (int i = 0; i < 9; i++)
                {
                    float angle = i * 40f + 12f;

                    Vector2 dir = new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad),
                        Mathf.Sin(angle * Mathf.Deg2Rad)
                    );

                    DikenEkle(
                        strikes,
                        target + dir * outer,
                        i * 0.045f,
                        0.65f,
                        dikenYuksekligi * 0.96f,
                        0.62f,
                        i % 3
                    );
                }

                DikenEkle(
                    strikes,
                    target,
                    0.56f,
                    1.02f,
                    dikenYuksekligi * 1.72f,
                    0.82f,
                    1
                );
                break;

            case 3:
                for (int i = 0; i < 8; i++)
                {
                    float along = -2.45f + i * 0.68f;

                    float sideOffset =
                        (i % 2 == 0 ? -1f : 1f) *
                        (0.42f + (i % 3) * 0.12f);

                    Vector2 point =
                        target +
                        forward * along +
                        side * sideOffset;

                    DikenEkle(
                        strikes,
                        point,
                        i * 0.075f,
                        0.62f,
                        dikenYuksekligi * (i % 3 == 0 ? 1.18f : 0.88f),
                        0.64f,
                        i % 3
                    );
                }
                break;

            case 4:
                for (int i = 0; i < 4; i++)
                {
                    float distance = 1.25f + i * 0.55f;

                    Vector2 a =
                        (forward * 0.72f + side * 0.70f).normalized;

                    Vector2 b =
                        (-forward * 0.62f + side * 0.78f).normalized;

                    DikenEkle(
                        strikes,
                        target + a * distance,
                        i * 0.085f,
                        0.70f,
                        dikenYuksekligi * 1.08f,
                        0.70f,
                        i % 3
                    );

                    DikenEkle(
                        strikes,
                        target + b * (distance + 0.22f),
                        i * 0.085f + 0.045f,
                        0.66f,
                        dikenYuksekligi * 0.94f,
                        0.62f,
                        (i + 1) % 3
                    );
                }
                break;

            case 5:
                for (int i = 0; i < 11; i++)
                {
                    float t = i / 10f;

                    float radius =
                        Mathf.Lerp(outer * 1.12f, 0.72f, t);

                    float angle = i * 118f;

                    Vector2 dir =
                        Quaternion.Euler(0f, 0f, angle) * forward;

                    DikenEkle(
                        strikes,
                        target + dir * radius,
                        i * 0.075f,
                        0.60f + (1f - t) * 0.08f,
                        dikenYuksekligi * Mathf.Lerp(0.82f, 1.18f, t),
                        0.58f + t * 0.16f,
                        i % 3
                    );
                }
                break;

            case 6:
                for (int i = 0; i < 8; i++)
                {
                    float angle =
                        i * 45f + (faz2 ? 22.5f : 0f);

                    Vector2 dir = new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad),
                        Mathf.Sin(angle * Mathf.Deg2Rad)
                    );

                    float radius =
                        (i % 2 == 0) ? inner : outer;

                    DikenEkle(
                        strikes,
                        target + dir * radius,
                        i * 0.065f,
                        0.66f,
                        dikenYuksekligi * (i % 2 == 0 ? 1.05f : 0.86f),
                        0.68f,
                        i % 3
                    );
                }
                break;

            case 7:
                {
                    Vector2 towardBoss =
                        ((Vector2)transform.position - target).normalized;

                    if (towardBoss.sqrMagnitude < 0.001f)
                        towardBoss = -forward;

                    Vector2 diagonal =
                        new Vector2(-towardBoss.y, towardBoss.x);

                    for (int i = 0; i < 6; i++)
                    {
                        float distance = 3.15f - i * 0.48f;

                        float sway =
                            (i % 2 == 0 ? 0.30f : -0.30f);

                        DikenEkle(
                            strikes,
                            target + towardBoss * distance + diagonal * sway,
                            i * 0.085f,
                            0.62f,
                            dikenYuksekligi * 0.96f,
                            0.66f,
                            i % 3
                        );
                    }

                    break;
                }

            case 8:
                DikenEkle(
                    strikes,
                    target,
                    0.50f,
                    1.18f,
                    dikenYuksekligi * 1.88f,
                    0.90f,
                    1
                );

                for (int i = 0; i < 7; i++)
                {
                    float angle = i * (360f / 7f) + 16f;

                    Vector2 dir = new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad),
                        Mathf.Sin(angle * Mathf.Deg2Rad)
                    );

                    DikenEkle(
                        strikes,
                        target + dir * 1.95f,
                        0.12f + i * 0.055f,
                        0.60f,
                        dikenYuksekligi * 0.86f,
                        0.56f,
                        i % 3
                    );
                }
                break;

            case 9:
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f;

                    Vector2 dir = new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad),
                        Mathf.Sin(angle * Mathf.Deg2Rad)
                    );

                    DikenEkle(
                        strikes,
                        target + dir * inner,
                        i * 0.04f,
                        0.62f,
                        dikenYuksekligi * 0.92f,
                        0.64f,
                        i % 3
                    );
                }

                for (int i = 0; i < 7; i++)
                {
                    float angle =
                        i * (360f / 7f) + 25f;

                    Vector2 dir = new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad),
                        Mathf.Sin(angle * Mathf.Deg2Rad)
                    );

                    DikenEkle(
                        strikes,
                        target + dir * (outer + 0.35f),
                        0.38f + i * 0.045f,
                        0.58f,
                        dikenYuksekligi * 0.80f,
                        0.50f,
                        (i + 1) % 3
                    );
                }
                break;

            case 10:
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 60f + 30f;

                    Vector2 dir = new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad),
                        Mathf.Sin(angle * Mathf.Deg2Rad)
                    );

                    DikenEkle(
                        strikes,
                        target + dir * 1.55f,
                        i * 0.045f,
                        0.64f,
                        dikenYuksekligi * 0.96f,
                        0.64f,
                        i % 3
                    );
                }

                DikenEkle(
                    strikes,
                    target,
                    0.48f,
                    1.22f,
                    dikenYuksekligi * 2.0f,
                    0.92f,
                    1
                );
                break;

            default:
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f;

                    float angle =
                        Mathf.Lerp(-68f, 68f, t) +
                        (i % 2 == 0 ? -8f : 8f);

                    Vector2 dir =
                        Quaternion.Euler(0f, 0f, angle) * forward;

                    float radius =
                        Mathf.Lerp(inner, outer, (i % 3) / 2f);

                    DikenEkle(
                        strikes,
                        target + dir * radius,
                        i * 0.07f,
                        0.62f,
                        dikenYuksekligi * (i % 3 == 0 ? 1.12f : 0.88f),
                        0.66f,
                        i % 3
                    );
                }
                break;
        }

        if (pattern != 8 && pattern != 10)
        {
            DikenEkle(
                strikes,
                target,
                0.72f,
                Mathf.Max(0.90f, dikenAlanYaricapi * 1.08f),
                dikenYuksekligi * 1.58f,
                0.80f,
                1
            );
        }

        strikes.Sort((a, b) => a.delay.CompareTo(b.delay));

        return strikes;
    }


    // =========================================================
    // DIKEN YAGMURU
    // =========================================================

    private IEnumerator DikenYagmuruRutini(bool faz2)
    {
        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        if (player == null)
            yield break;

        TriggerAnim("RangedAttack");

        BossSesiCal(
            dikenUyariSesAdi,
            uyariSesSeviyesi
        );

        int pattern =
            SonrakiDesen(
                spikePatternQueue,
                12,
                ref lastSpikePattern
            );

        List<DikenVurusu> strikes =
            DikenDeseniOlustur(pattern, faz2);

        if (strikes.Count == 0)
            yield break;

        float warning =
            pattern == 10
            ? (faz2 ? 0.78f : 0.92f)
            : (
                pattern == 8
                ? (faz2 ? 0.82f : 0.98f)
                : (
                    pattern == 2 || pattern == 9
                    ? 0.86f
                    : 0.78f
                )
            );

        if (faz2)
            warning *= 0.96f;

        warning = Mathf.Max(0.70f, warning);

        for (int i = 0; i < strikes.Count; i++)
        {
            strikes[i].marker =
                TehlikeAlaniIsaretiOlustur(
                    strikes[i].position,
                    strikes[i].radius
                );
        }

        float timer = 0f;

        while (timer < warning)
        {
            if (isDead)
            {
                for (int i = 0; i < strikes.Count; i++)
                    TehlikeIsaretiniYokEt(strikes[i].marker);

                yield break;
            }

            if (Time.timeScale > 0f)
            {
                timer += Time.deltaTime;

                float progress =
                    Mathf.Clamp01(timer / warning);

                for (int i = 0; i < strikes.Count; i++)
                {
                    if (strikes[i].marker != null)
                    {
                        strikes[i].marker.Guncelle(
                            strikes[i].position,
                            strikes[i].radius,
                            progress
                        );
                    }
                }
            }

            yield return null;
        }

        float previousDelay = 0f;

        for (int i = 0; i < strikes.Count; i++)
        {
            if (isDead)
                break;

            DikenVurusu strike = strikes[i];

            float wait =
                Mathf.Max(0f, strike.delay - previousDelay);

            if (wait > 0f)
                yield return new WaitForSeconds(wait);

            previousDelay = strike.delay;

            TehlikeIsaretiniYokEt(strike.marker);

            // Diken çýkýþ sesleri aralýklý çalýnýr.
            DikenCikisSesiniCal();

            StartCoroutine(
                DikenGorseli(
                    strike.position,
                    strike.height * (faz2 ? 1.05f : 1f),
                    faz2,
                    strike.visualVariant
                )
            );

            if (
                player != null &&
                Vector2.Distance(player.position, strike.position) <=
                strike.radius * 0.88f
            )
            {
                IDamageable target =
                    HasarAlabilirBul(player.gameObject);

                if (target != null)
                {
                    Vector2 knock =
                        ((Vector2)player.position - strike.position).normalized;

                    if (knock.sqrMagnitude < 0.001f)
                        knock = Vector2.up;

                    target.TakeDamage(
                        dikenHasari *
                        strike.damageMultiplier *
                        (faz2 ? 1.04f : 1f),
                        knock
                    );
                }
            }
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.12f, 0.14f);

        yield return new WaitForSeconds(0.30f);
    }


    // =========================================================
    // TAKIPLI DIKEN SALDIRISI
    // =========================================================

    private IEnumerator TakipliDikenRutini(bool faz2)
    {
        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        TriggerAnim("RangedAttack");

        if (player == null)
            yield break;

        BossSesiCal(
            dikenUyariSesAdi,
            uyariSesSeviyesi
        );

        int waves = faz2 ? 5 : 4;

        float warning =
            Mathf.Clamp(
                takipliDikenUyarisi * (faz2 ? 1.02f : 1.12f),
                0.66f,
                0.82f
            );

        Vector2 previousTarget =
            ArenaIcineAl(player.position);

        for (int wave = 0; wave < waves; wave++)
        {
            if (isDead || player == null)
                yield break;

            Vector2 velocity = PlayerVelocity();

            Vector2 moveDirection =
                velocity.sqrMagnitude > 0.22f
                ? velocity.normalized
                : ((Vector2)player.position -
                (Vector2)transform.position).normalized;

            if (moveDirection.sqrMagnitude < 0.001f)
            {
                moveDirection =
                    (previousTarget -
                    (Vector2)transform.position).normalized;
            }

            if (moveDirection.sqrMagnitude < 0.001f)
                moveDirection = Vector2.right;

            Vector2 side =
                new Vector2(-moveDirection.y, moveDirection.x);

            Vector2 predicted =
                ArenaIcineAl(
                    OngoruluPlayerPozisyonu(
                        0.34f + (faz2 ? 0.08f : 0f)
                    )
                );

            Vector2 center =
                ArenaIcineAl(predicted + moveDirection * 0.18f);

            Vector2[] points = new Vector2[3];

            points[0] = center;

            points[1] =
                ArenaIcineAl(
                    center + moveDirection * 1.02f + side * 0.58f
                );

            points[2] =
                ArenaIcineAl(
                    center - moveDirection * 0.82f - side * 0.76f
                );

            float[] radii = { 0.92f, 0.62f, 0.66f };

            float[] heights =
            {
                dikenYuksekligi * (faz2 ? 1.52f : 1.36f),
                dikenYuksekligi * 0.94f,
                dikenYuksekligi * 1.08f
            };

            float[] delays = { 0f, 0.11f, 0.23f };

            List<TehlikeIsaretCifti> markers =
                new List<TehlikeIsaretCifti>(3);

            for (int i = 0; i < points.Length; i++)
            {
                markers.Add(
                    TehlikeAlaniIsaretiOlustur(
                        points[i],
                        radii[i]
                    )
                );
            }

            float timer = 0f;

            while (timer < warning)
            {
                if (isDead || player == null)
                {
                    for (int i = 0; i < markers.Count; i++)
                        TehlikeIsaretiniYokEt(markers[i]);

                    yield break;
                }

                if (Time.timeScale > 0f)
                {
                    timer += Time.deltaTime;

                    float progress =
                        Mathf.Clamp01(timer / warning);

                    for (int i = 0; i < markers.Count; i++)
                    {
                        if (markers[i] != null)
                        {
                            markers[i].Guncelle(
                                points[i],
                                radii[i],
                                progress
                            );
                        }
                    }
                }

                yield return null;
            }

            for (int i = 0; i < markers.Count; i++)
                TehlikeIsaretiniYokEt(markers[i]);

            for (int i = 0; i < points.Length; i++)
            {
                if (isDead || player == null)
                    yield break;

                if (delays[i] > 0f)
                {
                    yield return new WaitForSeconds(
                        delays[i] -
                        (i > 0 ? delays[i - 1] : 0f)
                    );
                }

                if (i == 0)
                    DikenCikisSesiniCal();

                StartCoroutine(
                    DikenGorseli(
                        points[i],
                        heights[i],
                        faz2,
                        (wave + i) % 3
                    )
                );

                if (
                    Vector2.Distance(player.position, points[i]) <=
                    radii[i] * 0.88f
                )
                {
                    IDamageable target =
                        HasarAlabilirBul(player.gameObject);

                    if (target != null)
                    {
                        Vector2 knock =
                            ((Vector2)player.position - points[i]).normalized;

                        if (knock.sqrMagnitude < 0.001f)
                            knock = moveDirection;

                        target.TakeDamage(
                            dikenHasari *
                            (i == 0 ? 0.78f : 0.58f) *
                            (faz2 ? 1.05f : 1f),
                            knock
                        );
                    }
                }
            }

            previousTarget = center;

            if (wave < waves - 1)
                yield return new WaitForSeconds(faz2 ? 0.17f : 0.23f);
        }

        yield return new WaitForSeconds(0.26f);
    }


    // =========================================================
    // OYUNCU HIZI
    // =========================================================

    private Vector2 PlayerVelocity()
    {
        if (playerRb == null)
            return Vector2.zero;

#if UNITY_6000_0_OR_NEWER
        return playerRb.linearVelocity;
#else
        return playerRb.velocity;
#endif
    }


    // =========================================================
    // DIKEN DUVARI
    // =========================================================

    private IEnumerator DikenDuvariRutini(bool faz2)
    {
        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        TriggerAnim("LeapSlam");

        if (player == null)
            yield break;

        BossSesiCal(
            dikenUyariSesAdi,
            uyariSesSeviyesi
        );

        Vector2 velocity = PlayerVelocity();

        Vector2 forward =
            velocity.sqrMagnitude > 0.22f
            ? velocity.normalized
            : ((Vector2)player.position -
            (Vector2)transform.position).normalized;

        if (forward.sqrMagnitude < 0.001f)
            forward = Vector2.right;

        Vector2 target =
            ArenaIcineAl(
                OngoruluPlayerPozisyonu(dikenDuvariUyarisi * 0.78f)
            );

        Vector2 side = new Vector2(-forward.y, forward.x);

        List<DikenVurusu> strikes =
            new List<DikenVurusu>();

        int count =
            Mathf.Clamp(dikenDuvariAdedi, 8, 16);

        int outerCount =
            Mathf.Clamp(count - 4, 5, 12);

        for (int i = 0; i < outerCount; i++)
        {
            float t =
                outerCount <= 1
                ? 0.5f
                : i / (float)(outerCount - 1);

            float angle = Mathf.Lerp(-72f, 72f, t);

            Vector2 dir =
                Quaternion.Euler(0f, 0f, angle) * forward;

            DikenEkle(
                strikes,
                target + dir * 2.65f,
                i * 0.055f,
                0.64f,
                dikenYuksekligi * 0.96f,
                0.66f,
                i % 3
            );
        }

        for (int i = 0; i < 4; i++)
        {
            float angle = -58f + i * 38f;

            Vector2 dir =
                Quaternion.Euler(
                    0f,
                    0f,
                    angle
                ) * (-forward * 0.82f + side * 0.57f).normalized;

            DikenEkle(
                strikes,
                target + dir * 1.48f,
                0.34f + i * 0.075f,
                0.66f,
                dikenYuksekligi * 1.08f,
                0.72f,
                (i + 1) % 3
            );
        }

        DikenEkle(
            strikes,
            target,
            0.72f,
            1.08f,
            dikenYuksekligi * 1.72f,
            0.84f,
            1
        );

        strikes.Sort((a, b) => a.delay.CompareTo(b.delay));

        List<TehlikeIsaretCifti> markers =
            new List<TehlikeIsaretCifti>();

        for (int i = 0; i < strikes.Count; i++)
        {
            strikes[i].marker =
                TehlikeAlaniIsaretiOlustur(
                    strikes[i].position,
                    strikes[i].radius
                );

            markers.Add(strikes[i].marker);
        }

        float warning =
            Mathf.Max(
                0.68f,
                dikenDuvariUyarisi * (faz2 ? 0.92f : 1f)
            );

        float timer = 0f;

        while (timer < warning)
        {
            if (isDead || player == null)
            {
                for (int i = 0; i < markers.Count; i++)
                    TehlikeIsaretiniYokEt(markers[i]);

                yield break;
            }

            if (Time.timeScale > 0f)
            {
                timer += Time.deltaTime;

                float progress =
                    Mathf.Clamp01(timer / warning);

                for (int i = 0; i < strikes.Count; i++)
                {
                    if (strikes[i].marker != null)
                    {
                        strikes[i].marker.Guncelle(
                            strikes[i].position,
                            strikes[i].radius,
                            progress
                        );
                    }
                }
            }

            yield return null;
        }

        float previousDelay = 0f;

        for (int i = 0; i < strikes.Count; i++)
        {
            if (isDead || player == null)
                break;

            DikenVurusu strike = strikes[i];

            float wait =
                Mathf.Max(0f, strike.delay - previousDelay);

            if (wait > 0f)
                yield return new WaitForSeconds(wait);

            previousDelay = strike.delay;

            TehlikeIsaretiniYokEt(strike.marker);

            DikenCikisSesiniCal();

            StartCoroutine(
                DikenGorseli(
                    strike.position,
                    strike.height * (faz2 ? 1.06f : 1f),
                    faz2,
                    strike.visualVariant
                )
            );

            if (
                Vector2.Distance(player.position, strike.position) <=
                strike.radius * 0.86f
            )
            {
                IDamageable damageable =
                    HasarAlabilirBul(player.gameObject);

                if (damageable != null)
                {
                    Vector2 knock =
                        ((Vector2)player.position - strike.position).normalized;

                    if (knock.sqrMagnitude < 0.001f)
                        knock = forward;

                    damageable.TakeDamage(
                        dikenHasari *
                        strike.damageMultiplier *
                        (faz2 ? 1.04f : 0.92f),
                        knock
                    );
                }
            }
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.14f, 0.16f);

        yield return new WaitForSeconds(0.30f);
    }


    // =========================================================
    // DIKEN GORSELI
    // =========================================================

    private IEnumerator DikenGorseli(
        Vector2 center,
        float height,
        bool faz2,
        int visualVariant = 0)
    {
        GameObject go =
            new GameObject("MiniBoss_GroundSpike");

        GeciciGorselEkle(go);

        LineRenderer outline =
            go.AddComponent<LineRenderer>();

        outline.useWorldSpace = true;
        outline.loop = true;
        outline.positionCount = 6;
        outline.startWidth = 0.075f;
        outline.endWidth = 0.075f;

        outline.sortingLayerID =
            sprite != null ? sprite.sortingLayerID : 0;

        outline.sortingOrder =
            sprite != null ? sprite.sortingOrder + 2 : 8;

        if (cachedUnlitMat != null)
            outline.sharedMaterial = cachedUnlitMat;

        GameObject veinGo =
            new GameObject("MiniBoss_GroundSpike_Vein");

        GeciciGorselEkle(veinGo);

        LineRenderer vein =
            veinGo.AddComponent<LineRenderer>();

        vein.useWorldSpace = true;
        vein.positionCount = 2;
        vein.startWidth = 0.035f;
        vein.endWidth = 0.015f;
        vein.sortingLayerID = outline.sortingLayerID;
        vein.sortingOrder = outline.sortingOrder + 1;

        if (cachedUnlitMat != null)
            vein.sharedMaterial = cachedUnlitMat;

        Color baseColor = faz2
            ? new Color(0.88f, 0.20f, 0.42f, 0.92f)
            : new Color(0.48f, 0.30f, 0.68f, 0.90f);

        Color veinColor = faz2
            ? new Color(1f, 0.58f, 0.62f, 0.9f)
            : new Color(0.78f, 0.60f, 0.92f, 0.88f);

        outline.startColor = baseColor;
        outline.endColor = baseColor;

        vein.startColor = veinColor;
        vein.endColor = veinColor;

        int variant = Mathf.Abs(visualVariant) % 3;

        float width =
            Mathf.Max(
                0.22f,
                height * (
                    variant == 1
                    ? 0.48f
                    : variant == 2
                        ? 0.40f
                        : 0.32f
                )
            );

        float riseDuration = 0.22f;
        float life = 0.62f;
        float timer = 0f;

        while (timer < life && outline != null && vein != null)
        {
            if (Time.timeScale > 0f)
                timer += Time.deltaTime;

            float rise =
                Mathf.Clamp01(timer / riseDuration);

            float fade =
                timer <= riseDuration
                ? 1f
                : Mathf.Clamp01(
                    1f -
                    (timer - riseDuration) /
                    Mathf.Max(0.01f, life - riseDuration)
                );

            float currentHeight = height * rise;

            float halfWidth =
                width * Mathf.Lerp(0.20f, 1f, rise);

            if (variant == 0)
            {
                outline.SetPosition(
                    0,
                    new Vector3(center.x - halfWidth, center.y, 0f)
                );

                outline.SetPosition(
                    1,
                    new Vector3(
                        center.x - halfWidth * 0.28f,
                        center.y + currentHeight * 0.48f,
                        0f
                    )
                );

                outline.SetPosition(
                    2,
                    new Vector3(
                        center.x,
                        center.y + currentHeight,
                        0f
                    )
                );

                outline.SetPosition(
                    3,
                    new Vector3(
                        center.x + halfWidth * 0.28f,
                        center.y + currentHeight * 0.42f,
                        0f
                    )
                );

                outline.SetPosition(
                    4,
                    new Vector3(center.x + halfWidth, center.y, 0f)
                );

                outline.SetPosition(
                    5,
                    new Vector3(center.x, center.y - 0.08f, 0f)
                );
            }
            else if (variant == 1)
            {
                outline.SetPosition(
                    0,
                    new Vector3(center.x - halfWidth, center.y, 0f)
                );

                outline.SetPosition(
                    1,
                    new Vector3(
                        center.x - halfWidth * 0.72f,
                        center.y + currentHeight * 0.38f,
                        0f
                    )
                );

                outline.SetPosition(
                    2,
                    new Vector3(
                        center.x - halfWidth * 0.12f,
                        center.y + currentHeight,
                        0f
                    )
                );

                outline.SetPosition(
                    3,
                    new Vector3(
                        center.x + halfWidth * 0.32f,
                        center.y + currentHeight * 0.55f,
                        0f
                    )
                );

                outline.SetPosition(
                    4,
                    new Vector3(center.x + halfWidth, center.y, 0f)
                );

                outline.SetPosition(
                    5,
                    new Vector3(center.x, center.y - 0.10f, 0f)
                );
            }
            else
            {
                outline.SetPosition(
                    0,
                    new Vector3(center.x - halfWidth, center.y, 0f)
                );

                outline.SetPosition(
                    1,
                    new Vector3(
                        center.x - halfWidth * 0.45f,
                        center.y + currentHeight * 0.72f,
                        0f
                    )
                );

                outline.SetPosition(
                    2,
                    new Vector3(
                        center.x - halfWidth * 0.10f,
                        center.y + currentHeight * 0.42f,
                        0f
                    )
                );

                outline.SetPosition(
                    3,
                    new Vector3(
                        center.x + halfWidth * 0.34f,
                        center.y + currentHeight,
                        0f
                    )
                );

                outline.SetPosition(
                    4,
                    new Vector3(center.x + halfWidth, center.y, 0f)
                );

                outline.SetPosition(
                    5,
                    new Vector3(center.x, center.y - 0.10f, 0f)
                );
            }

            vein.SetPosition(
                0,
                new Vector3(
                    center.x,
                    center.y + currentHeight * 0.18f,
                    0f
                )
            );

            vein.SetPosition(
                1,
                new Vector3(
                    center.x,
                    center.y + currentHeight * 0.78f,
                    0f
                )
            );

            Color oc = baseColor;
            oc.a *= fade;

            Color vc = veinColor;
            vc.a *= fade;

            outline.startColor = outline.endColor = oc;
            vein.startColor = vein.endColor = vc;

            yield return null;
        }

        GeciciGorselSil(go);
        GeciciGorselSil(veinGo);
    }


    // =========================================================
    // GOLGE DALGASI
    // =========================================================

    private IEnumerator GolgeDalgasiRutini(bool faz2)
    {
        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        TriggerAnim("LeapSlam");

        if (player == null)
            yield break;

        BossSesiCal(
            golgeUyariSesAdi,
            uyariSesSeviyesi
        );

        Vector2 center =
            ArenaIcineAl(OngoruluPlayerPozisyonu(0.30f));

        float radius =
            Mathf.Min(
                golgeDalgasiYaricapi * (faz2 ? 1.10f : 1f),
                4.4f
            );

        TehlikeIsaretCifti marker =
            TehlikeAlaniIsaretiOlustur(center, radius);

        aktifTehlikeIsareti = marker;

        float warning =
            Mathf.Max(
                0.48f,
                golgeDalgasiUyarisi * (faz2 ? 0.90f : 1f)
            );

        float timer = 0f;

        while (timer < warning)
        {
            if (isDead || player == null)
            {
                TehlikeIsaretiniYokEt(marker);
                yield break;
            }

            if (Time.timeScale > 0f)
            {
                timer += Time.deltaTime;

                marker.Guncelle(
                    center,
                    radius,
                    Mathf.Clamp01(timer / warning)
                );
            }

            yield return null;
        }

        TehlikeIsaretiniYokEt(marker);

        // Gölge dalgasý gerçek patlama aný.
        BossSesiCal(
            golgePatlamaSesAdi,
            saldiriSesSeviyesi
        );

        Color waveColor = faz2
            ? new Color(0.95f, 0.18f, 0.42f, 0.95f)
            : new Color(0.58f, 0.32f, 0.78f, 0.90f);

        StartCoroutine(
            SokDalgasiEfekti(center, radius, waveColor)
        );

        int rings = faz2 ? 12 : 9;

        for (int i = 0; i < rings; i++)
        {
            float angle = (360f / rings) * i;

            Vector2 dir = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );

            StartCoroutine(
                DikenGorseli(
                    ArenaIcineAl(center + dir * (radius * 0.68f)),
                    dikenYuksekligi * (faz2 ? 1.08f : 0.92f),
                    faz2,
                    i % 3
                )
            );
        }

        if (
            player != null &&
            Vector2.Distance(player.position, center) <= radius
        )
        {
            IDamageable target =
                HasarAlabilirBul(player.gameObject);

            Vector2 knockDir =
                ((Vector2)player.position - center).normalized;

            if (knockDir.sqrMagnitude < 0.001f)
                knockDir = Vector2.up;

            if (target != null)
            {
                target.TakeDamage(
                    golgeDalgasiHasari * (faz2 ? 1.08f : 0.92f),
                    knockDir
                );
            }
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.18f, 0.18f);

        yield return new WaitForSeconds(0.34f);
    }


    // =========================================================
    // SICRAYARAK EZME
    // =========================================================

    private IEnumerator SicrayarakEzmeRutini(bool faz2)
    {
        DurumuTemizle();

        SetVelocity(Vector2.zero);
        SetWalkingAnim(false);

        if (player != null)
            HizayiHedefXEsitle(player.position.x);

        TriggerAnim("LeapSlam");

        BossSesiCal(
            ezmeHazirlikSesAdi,
            uyariSesSeviyesi
        );

        yield return new WaitForSeconds(faz2 ? 0.14f : 0.18f);

        if (isDead || player == null)
            yield break;

        float beklemeSuresi =
            faz2
            ? leapHavadaKalmaSuresi * 0.90f
            : leapHavadaKalmaSuresi;

        Vector2 hedefNokta =
            OngoruluPlayerPozisyonu(beklemeSuresi * 0.65f);

        TehlikeIsaretCifti isaret =
            TehlikeAlaniIsaretiOlustur(hedefNokta, slamRadius);

        aktifTehlikeIsareti = isaret;

        float bTimer = 0f;

        while (bTimer < beklemeSuresi)
        {
            if (isDead)
            {
                TehlikeIsaretiniYokEt(isaret);
                yield break;
            }

            if (Time.timeScale > 0f)
            {
                bTimer += Time.deltaTime;

                isaret.Guncelle(
                    hedefNokta,
                    slamRadius,
                    Mathf.Clamp01(
                        bTimer / Mathf.Max(0.001f, beklemeSuresi)
                    )
                );
            }

            yield return null;
        }

        if (isDead)
        {
            TehlikeIsaretiniYokEt(isaret);
            yield break;
        }

        Vector2 baslangicKonum =
            rb != null
            ? rb.position
            : (Vector2)transform.position;

        float dalisSure = Mathf.Max(0.12f, leapDalisSuresi);

        float dTimer = 0f;

        isLeaping = true;

        SetVelocity(Vector2.zero);

        while (dTimer < dalisSure)
        {
            if (isDead)
            {
                isLeaping = false;
                TehlikeIsaretiniYokEt(isaret);
                yield break;
            }

            yield return new WaitForFixedUpdate();

            if (Time.timeScale <= 0f)
                continue;

            dTimer += Time.fixedDeltaTime;

            float t = Mathf.Clamp01(dTimer / dalisSure);

            Vector2 yeniKonum =
                Vector2.Lerp(baslangicKonum, hedefNokta, t);

            if (rb != null && rb.simulated)
                rb.MovePosition(yeniKonum);
            else
                transform.position = yeniKonum;
        }

        if (rb != null && rb.simulated)
            rb.MovePosition(hedefNokta);
        else
            transform.position = hedefNokta;

        isLeaping = false;

        // Ezme vuruþ sesi iniþ anýnda çalar.
        BossSesiCal(
            ezmeVurusSesAdi,
            saldiriSesSeviyesi
        );

        TehlikeIsaretiniYokEt(isaret);

        DurumuTemizle();

        Color dalgaRengi = faz2
            ? new Color(0.95f, 0.22f, 0.48f, 0.90f)
            : new Color(0.68f, 0.30f, 0.82f, 0.88f);

        StartCoroutine(
            SokDalgasiEfekti(
                hedefNokta,
                slamRadius * 1.12f,
                dalgaRengi
            )
        );

        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                hedefNokta,
                Quaternion.identity
            );
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.13f, 0.16f);

        if (!isDead && player != null)
        {
            float mesafe =
                Vector2.Distance(hedefNokta, player.position);

            if (mesafe <= slamRadius)
            {
                IDamageable target =
                    player.GetComponentInParent<IDamageable>();

                if (target == null)
                    target = player.GetComponent<IDamageable>();

                Vector2 itmeYonu =
                    ((Vector2)player.position - hedefNokta).normalized;

                if (itmeYonu.sqrMagnitude < 0.001f)
                    itmeYonu = Vector2.up;

                if (target != null)
                {
                    target.TakeDamage(
                        slamDamage,
                        itmeYonu * 4f
                    );
                }
            }
        }

        yield return new WaitForSeconds(leapRecoverySuresi);
    }


    // =========================================================
    // HASAR ALMA
    // =========================================================

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, Vector2.zero);
    }


    public void TakeDamage(
        float amount,
        Vector2 knockbackDir)
    {
        if (isDead || phaseTransitionInvuln || amount <= 0f)
            return;

        currentHealth -= amount;

        currentHealth = Mathf.Max(0f, currentHealth);

        GuncelleBossBar();

        if (hasarYazisiPrefab != null)
        {
            Vector3 yaziPozisyonu =
                transform.position + new Vector3(0f, 0.8f, 0f);

            GameObject yaziObj =
                Instantiate(
                    hasarYazisiPrefab,
                    yaziPozisyonu,
                    Quaternion.identity
                );

            FloatingText ft =
                yaziObj.GetComponent<FloatingText>();

            if (ft != null)
                ft.Kurulum(Mathf.RoundToInt(amount));
        }

        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                transform.position,
                Quaternion.identity
            );
        }

        if (!isBusy && !isDashing && !isLeaping && hasHurt)
            TriggerAnim("Hurt");

        if (hurtFlashRoutine != null)
            StopCoroutine(hurtFlashRoutine);

        hurtFlashRoutine =
            StartCoroutine(HasarParlamasi());

        // Ölüm darbesinde hasar sesi yerine ölüm sesi çalacak.
        if (
            currentHealth > 0f &&
            Time.time >= sonrakiHasarSesiZamani
        )
        {
            BossSesiCal(
                hasarSesAdi,
                hasarSesSeviyesi
            );

            sonrakiHasarSesiZamani =
                Time.time +
                Mathf.Max(0.05f, hasarSesiTekrarAraligi);
        }

        if (currentHealth <= 0f)
            Die();
    }


    // =========================================================
    // HASAR PARLAMASI
    // =========================================================

    private IEnumerator HasarParlamasi()
    {
        if (sprite == null)
        {
            hurtFlashRoutine = null;
            yield break;
        }

        sprite.color =
            new Color(1f, 0.42f, 0.58f, 1f);

        yield return new WaitForSeconds(0.085f);

        if (sprite != null && !isDead)
            sprite.color = NormalSpriteRengi();

        hurtFlashRoutine = null;
    }


    // =========================================================
    // OYUNCU KONTROLU
    // =========================================================

    private bool IsPlayerObject(Transform hedef)
    {
        Transform current = hedef;

        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;

            current = current.parent;
        }

        return false;
    }


    private IDamageable HasarAlabilirBul(GameObject hedefObj)
    {
        if (hedefObj == null)
            return null;

        IDamageable hedef =
            hedefObj.GetComponentInParent<IDamageable>();

        if (hedef == null)
            hedef = hedefObj.GetComponent<IDamageable>();

        return hedef;
    }


    // =========================================================
    // DASH HASARI
    // =========================================================

    private void DashHasariUygula(GameObject hedefObj)
    {
        if (
            isDead ||
            !isDashing ||
            hasDealtDashDamageThisDash ||
            hedefObj == null
        )
            return;

        if (!IsPlayerObject(hedefObj.transform))
            return;

        IDamageable target =
            HasarAlabilirBul(hedefObj);

        if (target == null)
            return;

        hasDealtDashDamageThisDash = true;

        Vector2 dir =
            (
                (Vector2)hedefObj.transform.position -
                (Vector2)transform.position
            ).normalized;

        if (dir.sqrMagnitude < 0.001f)
            dir = Vector2.up;

        target.TakeDamage(
            dashContactDamage,
            dir * 3.5f
        );

        BossSesiCal(
            dashIsabetSesAdi,
            darbeSesSeviyesi
        );
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null)
            DashHasariUygula(collision.gameObject);
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision != null)
            DashHasariUygula(collision.gameObject);
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != null)
            DashHasariUygula(other.gameObject);
    }


    private void OnTriggerStay2D(Collider2D other)
    {
        if (other != null)
            DashHasariUygula(other.gameObject);
    }


    // =========================================================
    // OLUM
    // =========================================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        // Mini boss ölüm sesleri.
        BossSesiCal(
            olumSesAdi,
            olumSesSeviyesi
        );

        BossSesiCal(
            kanSicramaSesAdi,
            kanSicramaSesSeviyesi
        );

        gameObject.tag = "Untagged";

        isBusy = false;
        isDashing = false;
        isLeaping = false;

        hasDealtDashDamageThisDash = false;
        phaseTransitionInvuln = false;

        transform.rotation = Quaternion.identity;
        transform.localScale = temelScale;

        StopAllCoroutines();

        activeRoutine = null;
        hurtFlashRoutine = null;
        deathRoutine = null;

        if (aktifTehlikeIsareti != null)
        {
            TehlikeIsaretiniYokEt(aktifTehlikeIsareti);
            aktifTehlikeIsareti = null;
        }

        foreach (
            GameObject go in new List<GameObject>(geciciGorseller)
        )
        {
            if (go != null)
                Destroy(go);
        }

        geciciGorseller.Clear();

        if (sprite != null)
        {
            sprite.enabled = true;
            sprite.color = NormalSpriteRengi();

            sprite.sortingOrder =
                Mathf.Max(0, sprite.sortingOrder - 1);
        }

        if (bossBarPanel != null)
            bossBarPanel.SetActive(false);

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.20f, 0.22f);

        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        if (waveManager != null)
            waveManager.EnemyDied();

        if (GameManager.Instance != null)
            GameManager.Instance.AddKill();

        if (player == null)
            FindPlayer();

        if (player != null)
        {
            PlayerMovement pScript =
                player.GetComponentInParent<PlayerMovement>();

            if (pScript == null)
                pScript = player.GetComponent<PlayerMovement>();

            if (pScript != null)
            {
                int altin =
                    Random.Range(minGold, maxGold + 1);

                pScript.AddGold(altin);
            }
        }

        SetVelocity(Vector2.zero);

        if (rb != null)
        {
            rb.simulated = false;
            rb.bodyType = RigidbodyType2D.Static;
        }

        if (col != null)
            col.enabled = false;

        SetWalkingAnim(false);

        if (anim != null)
        {
            anim.enabled = true;
            anim.speed = 1f;

            if (hasDeath)
            {
                anim.ResetTrigger("Death");
                anim.SetTrigger("Death");
                anim.Update(0f);
            }
        }

        if (
            kanBirikintisiPrefablari != null &&
            kanBirikintisiPrefablari.Length > 0
        )
        {
            int idx =
                Random.Range(0, kanBirikintisiPrefablari.Length);

            if (kanBirikintisiPrefablari[idx] != null)
            {
                Instantiate(
                    kanBirikintisiPrefablari[idx],
                    transform.position + new Vector3(0f, -0.5f, 0f),
                    Quaternion.Euler(
                        0f,
                        0f,
                        Random.Range(0f, 360f)
                    )
                );
            }
        }

        if (xpKristaliPrefab != null)
        {
            int adet = Mathf.Max(1, xpKristalSayisi);

            for (int i = 0; i < adet; i++)
            {
                Vector2 offset =
                    Random.insideUnitCircle * xpDagilmaYaricapi;

                Instantiate(
                    xpKristaliPrefab,
                    transform.position +
                    new Vector3(offset.x, offset.y, 0f),
                    Quaternion.identity
                );
            }
        }

        deathRoutine =
            StartCoroutine(
                OlumSonraYokEt(
                    Mathf.Max(0.8f, cesetKalmaSuresi)
                )
            );
    }


    // =========================================================
    // OLUM SONRASI YOK ETME
    // =========================================================

    private IEnumerator OlumSonraYokEt(float sure)
    {
        float bekleme =
            Mathf.Max(0.35f, sure * 0.65f);

        float sonme =
            Mathf.Max(0.20f, sure - bekleme);

        yield return new WaitForSeconds(bekleme);

        if (sprite != null && sonme > 0.01f)
        {
            float t = 0f;

            Color baslangic = sprite.color;

            Color hedef =
                new Color(0.15f, 0.12f, 0.20f, 0f);

            while (t < sonme && sprite != null)
            {
                if (Time.timeScale > 0f)
                {
                    t += Time.deltaTime;

                    sprite.color =
                        Color.Lerp(
                            baslangic,
                            hedef,
                            Mathf.Clamp01(t / sonme)
                        );
                }

                yield return null;
            }
        }

        deathRoutine = null;

        if (gameObject != null)
            Destroy(gameObject);
    }


    // =========================================================
    // DESTROY
    // =========================================================

    private void OnDestroy()
    {
        isDead = true;

        foreach (
            GameObject go in new List<GameObject>(geciciGorseller)
        )
        {
            if (go != null)
                Destroy(go);
        }

        geciciGorseller.Clear();

        if (aktifTehlikeIsareti != null)
        {
            aktifTehlikeIsareti.YokEt();
            aktifTehlikeIsareti = null;
        }

        if (cachedUnlitMat != null)
        {
            Destroy(cachedUnlitMat);
            cachedUnlitMat = null;
        }
    }


    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color =
            new Color(0.66f, 0.32f, 0.82f, 0.40f);

        Gizmos.DrawWireSphere(
            transform.position,
            clawRange
        );

        Gizmos.color =
            new Color(0.92f, 0.30f, 0.53f, 0.32f);

        Gizmos.DrawWireSphere(
            transform.position,
            slamRadius
        );

        Gizmos.color =
            new Color(0.62f, 0.42f, 0.86f, 0.22f);

        Gizmos.DrawWireSphere(
            transform.position,
            maxDashMesafesi
        );
    }
}