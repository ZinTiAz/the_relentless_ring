using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class FinalBossAI : MonoBehaviour, IDamageable
{
    [Header("Boss Deðerleri")]
    public float maxHealth = 3500f;
    public float health = 3500f;
    public float walkSpeed = 2.0f;
    public float contactDamage = 15f;
    public float contactCooldown = 1f;

    [Header("Koþma Saldýrýsý - Çoklu Atýlýþ")]
    [Tooltip("Saldýrýnýn hazýrlýk, atýlýþ ve toparlanma dahil yaklaþýk toplam süresi.")]
    public float runDuration = 5.8f;
    [Tooltip("Ýlk atýlýþtan önceki uzun uyarý süresi.")]
    public float runWindup = 0.52f;
    [Tooltip("Sonraki her atýlýþtan önce gösterilen yön uyarýsý.")]
    public float runDashTelegraph = 0.38f;
    [Tooltip("Bir saldýrý dizisindeki atýlýþ sayýsý.")]
    [Range(2, 6)] public int runDashCount = 3;
    [Tooltip("Her atýlýþta kat edilen en uzun mesafe.")]
    public float runDashDistance = 9.5f;
    [Tooltip("Atýlýþ öncesi en az bu kadar yol kalabilmeli.")]
    public float runMinimumDashDistance = 3.5f;
    [Tooltip("Atýlýþ sýrasýnda bossun hýzý.")]
    public float runSpeed = 25f;
    [Tooltip("Atýlýþýn çarpma yarýçapý.")]
    public float runHitRadius = 1.1f;
    [Tooltip("Bir saldýrý dizisinde oyuncuya verilebilecek en fazla isabet sayýsý.")]
    [Range(1, 5)] public int runMaxHitsPerAttack = 3;
    public float runDamage = 22f;
    [Tooltip("Dash hattýnýn geniþ dýþ þok katmanýnýn, gövdeye göre daha düþük hasarý.")]
    public float runWakeDamage = 11f;
    [Tooltip("Dash hattýnýn dýþ etki katmanýnýn yarýçapý.")]
    public float runWakeRadius = 2.05f;
    public float runDashRecovery = 0.14f;
    public float runAttackCooldown = 11.5f;
    public float runWarningRadius = 1.5f;
    [Tooltip("Dash baþlamadan önce oyuncunun yönü okuyup son anda dodge yapabilmesi için minimum hazýrlýk.")]
    public float runMinimumReadableWindup = 0.58f;
    [Tooltip("Ýlk dash sonrasý her yeni atýlýþ için minimum yön uyarýsý.")]
    public float runMinimumReadableTelegraph = 0.44f;

    [Header("Koþma Rotasý Sýnýrlarý")]
    [Tooltip("Açýkken bossun atýlýþ noktalarý aþaðýdaki arena sýnýrlarý içinde tutulur.")]
    public bool runUseArenaBounds = true;
    [Tooltip("Bunlarý kendi arena duvarlarýnýn dünya koordinatlarýna göre ayarla.")]
    public Vector2 runArenaMin = new Vector2(-12.5f, -7.8f);
    public Vector2 runArenaMax = new Vector2(12.5f, 7.8f);
    [Tooltip("Bossun duvarýn içine girmemesi için býrakýlan boþluk.")]
    public float runBoundaryPadding = 1.0f;
    [Tooltip("Saldýrý hattýnýn ekrandaki kalýnlýðý.")]
    public float runLaneWidth = 0.18f;
    [Tooltip("Eski Inspector kayýtlarýyla uyumluluk için tutulur; yeni saldýrýda yön takibi yapýlmaz.")]
    [HideInInspector] public float runSteerInterval = 0.3f;
    [Tooltip("Eski Inspector kayýtlarýyla uyumluluk için tutulur; yeni saldýrýda her atýlýþta tek isabet kontrol edilir.")]
    [HideInInspector] public float runHitCooldown = 0.75f;

    [Header("Mermi Saldýrýsý")]
    public GameObject bossBulletPrefab;
    public float attackCooldown = 2.65f;
    public float bulletSpeed = 6.8f;
    public int bulletCount = 9;
    public float attackWindup = 0.44f;
    [Tooltip("Mermi saldýrýsý sýrasýnda bossun oyuncuya yaklaþmaya devam edeceði hýz oraný.")]
    [Range(0.25f, 1f)] public float rangedMoveSpeedMultiplier = 0.62f;
    [Tooltip("Normal merminin temel hasarý; faz ilerledikçe kontrollü artar.")]
    public float projectileDamage = 11f;

    [Header("Zýplama Saldýrýsý")]
    public float jumpAttackCooldown = 8f;
    public float jumpWindup = 0.5f;
    public float jumpTravelDuration = 1.2f;
    public float jumpSpeed = 7f;
    public float jumpMaxDistance = 7f;

    [Range(0.4f, 0.9f)]
    public float jumpTargetTrackingPercent = 0.72f;

    public float jumpLandingRadius = 1.9f;
    public float jumpLandingDamage = 45f;
    public float jumpVisualHeight = 3f;
    public float jumpLiftScale = 1.15f;
    public float jumpLandingRecovery = 0.45f;

    [Header("Dönüþ Saldýrýsý")]
    public float turnAttackCooldown = 12f;
    public float turnAttackRange = 3.2f;
    public float turnAttackDamage = 30f;
    public float turnAttackWindup = 0.45f;
    public float turnAttackDuration = 0.85f;

    [Header("Diken Saldýrýsý")]
    public float spikeAttackCooldown = 16f;
    public float spikeWindup = 0.8f;
    public float spikeAttackRadius = 1.6f;
    public float spikeAttackDamage = 35f;
    public float spikeEffectDuration = 0.8f;

    [Range(0.4f, 0.9f)]
    public float spikeTargetTrackingPercent = 0.75f;

    [Header("Aþamalý Final Boss Sistemi")]
    [Tooltip("Ýkinci aþamanýn baþlayacaðý can oraný. 0.65 = can %65'e düþünce.")]
    [Range(0.2f, 0.9f)] public float phaseTwoHealthPercent = 0.65f;
    [Tooltip("Son aþamanýn baþlayacaðý can oraný. 0.30 = can %30'a düþünce.")]
    [Range(0.05f, 0.5f)] public float phaseThreeHealthPercent = 0.30f;
    [Tooltip("Ýkinci aþamada saldýrý bekleme sürelerinin çarpaný.")]
    [Range(0.75f, 1f)] public float phaseTwoCooldownMultiplier = 0.94f;
    [Tooltip("Son aþamada saldýrý bekleme sürelerinin çarpaný.")]
    [Range(0.65f, 1f)] public float phaseThreeCooldownMultiplier = 0.86f;
    [Tooltip("Son aþamada normal yürüme hýzýna ek çarpan.")]
    public float phaseThreeWalkSpeedMultiplier = 1.10f;
    [Tooltip("Son aþamada koþma hýzýna ek çarpan.")]
    public float phaseThreeRunSpeedMultiplier = 1.05f;
    [Tooltip("Son aþamadaki nova saldýrýsýna eklenecek mermi sayýsý.")]
    [Range(0, 4)] public int phaseThreeExtraBullets = 2;
    [Tooltip("Aþama kombinasyonundaki ikinci saldýrýdan önceki kýsa nefes aralýðý.")]
    public float phaseComboDelay = 0.65f;

    [Header("Hedef Odaklý Hareket ve Saldýrýlar")]
    [Tooltip("Boss bu mesafeden daha yakýndaysa uzun koþma saldýrýsýný kullanmaz.")]
    public float runMinimumTargetDistance = 4.1f;
    [Tooltip("Koþma atýlýþý oyuncunun tahmini konumunu ne kadar geçer.")]
    public float runPassBeyondPlayer = 1.25f;
    [Tooltip("Koþma ve mermi saldýrýsýnda oyuncu hareketine verilen kýsa tahmin süresi.")]
    public float targetPredictionTime = 0.22f;
    [Tooltip("Zýplama saldýrýsýnýn kullanýlacaðý minimum oyuncu mesafesi.")]
    public float jumpMinimumTargetDistance = 4.0f;
    [Tooltip("Nova mermilerinin hedef yönü çevresinde kapladýðý açý.")]
    [Range(90f, 200f)] public float novaSpreadAngle = 148f;

    [Header("Kara Efendi Alan Hükmü")]
    [Tooltip("Alan saldýrýsý yalnýzca oyuncu bu yarýçapýn içindeyken kullanýlabilir.")]
    public float dominionRadius = 6.2f;
    public float dominionCooldown = 23f;
    public float dominionFirstUseDelay = 15f;
    public float dominionWarningDuration = 1.35f;
    [Tooltip("En iç bölgenin yarýçapý ve hasarý.")]
    public float dominionCoreRadius = 1.55f;
    public float dominionCoreDamage = 46f;
    [Tooltip("Orta bölgenin yarýçapý ve hasarý.")]
    public float dominionMiddleRadius = 3.75f;
    public float dominionMiddleDamage = 29f;
    [Tooltip("Dýþ halka hasarý; merkezden uzaklaþtýkça hasar düþer.")]
    public float dominionOuterDamage = 15f;
    public float dominionFadeDuration = 0.55f;

    [Header("Öfke Sistemi - Eski Inspector Uyumluluðu")]
    [Range(0.1f, 0.9f)]
    public float enrageHealthPercent = 0.5f;
    public float enrageWalkSpeedMultiplier = 1.2f;
    public float enrageRunSpeedMultiplier = 1.08f;

    [Header("Ana Animasyon")]
    public Animator animator;
    public float deathAnimationDuration = 1f;

    [Header("Boss Overlay")]
    public GameObject bossOverlayObject;
    public Animator bossOverlayAnimator;

    [Header("Final Boss Sesleri")]
    [Tooltip("Resources/Audio içindeki boss giriþ sesi.")]
    public string introSound = "finalboss_giris";
    [Tooltip("Ýkinci aþamaya geçiþ sesi.")]
    public string phaseTwoSound = "finalboss_faz2";
    [Tooltip("Üçüncü aþamaya geçiþ sesi.")]
    public string phaseThreeSound = "finalboss_faz3";

    [Tooltip("Koþma saldýrýsý hazýrlýk sesi.")]
    public string runChargeSound = "finalboss_dash_hazirlik";
    [Tooltip("Koþma atýlýþý baþladýðýnda çalýnan ses.")]
    public string runDashSound = "finalboss_dash";
    [Tooltip("Atýlýþ tamamlandýðýnda çalýnan ses.")]
    public string runDashEndSound = "finalboss_dash_bitis";
    [Tooltip("Atýlýþ oyuncuya isabet ettiðinde çalýnan ses.")]
    public string runDashHitSound = "finalboss_dash_isabet";

    [Tooltip("Mermi saldýrýsý hazýrlýk sesi.")]
    public string projectileWindupSound = "finalboss_mermi_hazirlik";
    [Tooltip("Mermi saldýrýsý salvosu çýkarken çalýnan ses.")]
    public string projectileFireSound = "finalboss_mermi_atis";

    [Tooltip("Zýplama saldýrýsý hazýrlýk sesi.")]
    public string jumpWindupSound = "finalboss_ziplama_hazirlik";
    [Tooltip("Zýplama yere iniþ sesi.")]
    public string jumpLandingSound = "finalboss_ziplama_inis";

    [Tooltip("Yakýn dövüþ hazýrlýk sesi.")]
    public string turnWindupSound = "finalboss_pençe_hazirlik";
    [Tooltip("Yakýn dövüþ slash sesi.")]
    public string turnSlashSound = "finalboss_pençe";

    [Tooltip("Diken saldýrýsý hazýrlýk sesi.")]
    public string spikeWindupSound = "finalboss_diken_hazirlik";
    [Tooltip("Dikenler çýktýðýnda çalýnan ses.")]
    public string spikeBurstSound = "finalboss_diken_cikis";

    [Tooltip("Alan hükmü hazýrlýk sesi.")]
    public string dominionWindupSound = "finalboss_alan_hazirlik";
    [Tooltip("Alan hükmü patlama sesi.")]
    public string dominionImpactSound = "finalboss_alan_patlama";

    [Tooltip("Boss hasar aldýðýnda çalýnan ses.")]
    public string damageSound = "finalboss_hasar";
    [Tooltip("Boss öldüðünde çalýnan ses.")]
    public string deathSound = "finalboss_olum";

    [Header("Ses Seviyeleri")]
    [Range(0f, 1f)] public float introSoundVolume = 0.9f;
    [Range(0f, 1f)] public float phaseSoundVolume = 0.9f;
    [Range(0f, 1f)] public float runSoundVolume = 0.8f;
    [Range(0f, 1f)] public float projectileSoundVolume = 0.75f;
    [Range(0f, 1f)] public float jumpSoundVolume = 0.9f;
    [Range(0f, 1f)] public float meleeSoundVolume = 0.8f;
    [Range(0f, 1f)] public float spikeSoundVolume = 0.9f;
    [Range(0f, 1f)] public float dominionSoundVolume = 1f;
    [Range(0f, 1f)] public float damageSoundVolume = 0.65f;
    [Range(0f, 1f)] public float deathSoundVolume = 1f;
    [Tooltip("Boss art arda hasar aldýðýnda hasar sesinin tekrar çalýnmasý için gereken süre.")]
    public float damageSoundRepeatInterval = 0.12f;

    [Header("Slash Efekti")]
    public GameObject slashEffectObject;
    public Animator slashEffectAnimator;
    public float slashEffectDuration = 0.5f;
    public float slashForwardOffset = 0.78f;
    public float slashHeightOffset = 0.10f;

    [Header("Dust Efekti")]
    public GameObject dustEffectObject;
    public Animator dustEffectAnimator;

    [Header("Impact Efekti")]
    public GameObject impactEffectObject;
    public Animator impactEffectAnimator;
    public float impactEffectDuration = 0.6f;

    [Header("Aura Efekti")]
    public GameObject auraEffectObject;
    public Animator auraEffectAnimator;

    [Header("Yakýnlýk Aurasý - Sürekli Baský")]
    [Tooltip("Oyuncu bu mesafeye girince aura hasarý alýr. Görsel auranýn tamamý hasar vermez.")]
    public float proximityAuraDamageRadius = 1.48f;
    [Tooltip("Yakýnlýk aurasýnýn her hasar vuruþundaki temel hasarý.")]
    public float proximityAuraDamage = 9f;
    [Tooltip("Aura hasarýnýn oyuncuya tekrar uygulanabileceði süre.")]
    public float proximityAuraDamageInterval = 0.85f;
    [Tooltip("Boss çevresindeki organik aura katmanlarýnýn görsel yarýçapý.")]
    public float proximityAuraVisualRadius = 2.55f;

    [Header("Spike Efekti")]
    public GameObject spikeEffectObject;
    public Animator spikeEffectAnimator;

    [Header("Saldýrý Alaný Görselleri")]
    public Color jumpIndicatorColor = new Color(0.66f, 0.035f, 0.095f, 1f);
    public Color spikeIndicatorColor = new Color(0.56f, 0.022f, 0.070f, 1f);
    public Color turnIndicatorColor = new Color(0.62f, 0.055f, 0.105f, 1f);
    public Color runIndicatorColor = new Color(0.68f, 0.025f, 0.085f, 1f);
    public Color projectileIndicatorColor = new Color(0.57f, 0.035f, 0.095f, 1f);

    [Header("Ödül")]
    public int dropGold = 100;
    public int dropXpCount = 8;

    [Header("Efektler ve Prefablar")]
    public GameObject vurusEfektiPrefab;
    public GameObject xpKristaliPrefab;
    public GameObject hasarYazisiPrefab;
    public GameObject[] kanBirikintisiPrefablari;

    [HideInInspector] public GameObject bossBarPanel;
    [HideInInspector] public Image bossHealthFill;
    [HideInInspector] public TMP_Text bossNameText;

    private Transform player;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Collider2D col;
    private Collider2D playerCollider;

    private float nextAttackTime;
    private float nextJumpAttackTime;
    private float nextTurnAttackTime;
    private float nextSpikeAttackTime;
    private float nextRunAttackTime;
    private float nextDominionAttackTime;
    private float nextContactTime;
    private float nextDamageSoundTime;

    private bool isDead;
    private bool isAttacking;
    private bool isEnraged;
    private bool isJumping;
    private bool isRunning;
    private bool isRangedAttacking;

    private enum ProjectilePattern
    {
        AimedFan,
        ScatterBurst,
        HomingNeedles,
        CurvedVolley,
        HeavyExploders,
        EdgeCrossfire,
        SpiralSweep,
        SineWaveBarrage,
        AcceleratingLances,
        DoubleRing,
        Minefield,
        SplitFan,
        RapidNeedleStream,
        ZigZagWeave,
        ColossalCore,
        PredatorHunt,
        ColossalBloom,
        RicochetPursuit
    }

    private ProjectilePattern[] projectilePatternBag = new ProjectilePattern[0];
    private int projectilePatternIndex;
    private ProjectilePattern lastProjectilePattern = ProjectilePattern.AimedFan;
    private bool hasLastProjectilePattern;

    // Her mermi atýþýnda ayný siluetin tekrar etmesini önleyen karýþtýrýlmýþ þekil havuzu.
    private BossBulletShape[] projectileShapeBag = new BossBulletShape[0];
    private int projectileShapeIndex;

    private enum FinalBossPhase
    {
        Judgment,
        Wrath,
        Ruin
    }

    private enum FollowupAttack
    {
        None,
        Nova,
        Spike
    }

    private FinalBossPhase currentPhase = FinalBossPhase.Judgment;
    private FollowupAttack pendingFollowupAttack = FollowupAttack.None;
    private float nextComboTime;

    private Vector2 runDirection;
    private bool runHitThisDash;
    private int runHitsThisAttack;

    private bool previousPlayerCollisionIgnored;
    private bool runCollisionIgnoreActive;

    private Vector3 originalBossScale;
    private int originalSortingOrder;

    private GameObject telegraphObject;
    private SpriteRenderer telegraphRenderer;
    private Texture2D telegraphTexture;
    private Sprite telegraphSprite;
    private Color telegraphBaseColor = new Color(0.72f, 0.035f, 0.09f, 1f);

    private GameObject shadowObject;
    private SpriteRenderer shadowRenderer;
    private Texture2D shadowTexture;
    private Sprite shadowSprite;

    private GameObject runLaneObject;
    private LineRenderer runLaneRenderer;
    private LineRenderer runLaneMiddleRenderer;
    private LineRenderer runLaneCoreRenderer;
    private Material runLaneMaterial;
    private TrailRenderer runTrail;
    private Material runTrailMaterial;

    private GameObject novaFanObject;
    private LineRenderer novaFanRenderer;
    private Material novaFanMaterial;

    private GameObject dominionObject;
    private SpriteRenderer dominionRenderer;
    private Texture2D dominionTexture;
    private Sprite dominionSprite;

    private SpriteRenderer[] auraRenderers;
    private Color[] originalAuraColors;

    private float nextProximityAuraDamageTime;
    private LineRenderer[] proximityAuraLayers;
    private GameObject proximityAuraRoot;
    private Material proximityAuraMaterial;
    private Vector2 previousRunPosition;

    private Coroutine attackCoroutine;
    private Coroutine slashEffectCoroutine;
    private Coroutine dustEffectCoroutine;

    private Transform slashEffectOriginalParent;
    private Vector3 slashEffectOriginalLocalPosition;
    private Quaternion slashEffectOriginalLocalRotation;
    private Vector3 slashEffectOriginalLocalScale;
    private bool slashEffectTransformCached;

    private Transform dustEffectOriginalParent;
    private Vector3 dustEffectOriginalLocalPosition;
    private Quaternion dustEffectOriginalLocalRotation;
    private Vector3 dustEffectOriginalLocalScale;
    private bool dustEffectTransformCached;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int ProjectileThrowHash = Animator.StringToHash("ProjectileThrow");
    private static readonly int ClawAttackHash = Animator.StringToHash("ClawAttack");
    private static readonly int JumpAttackHash = Animator.StringToHash("JumpAttack");
    private static readonly int TurnAttackHash = Animator.StringToHash("TurnAttack");
    private static readonly int SpikeSummonHash = Animator.StringToHash("SpikeSummon");
    private static readonly int EnrageHash = Animator.StringToHash("Enrage");
    private static readonly int DeathHash = Animator.StringToHash("Death");
    private static readonly int JumpOverlayHash = Animator.StringToHash("JumpOverlay");
    private static readonly int TurnOverlayHash = Animator.StringToHash("TurnOverlay");
    private static readonly int ProjectileOverlayHash = Animator.StringToHash("ProjectileOverlay");
    private static readonly int SpikeOverlayHash = Animator.StringToHash("SpikeOverlay");

    // --------------------------------------------------
    // SES YARDIMCISI
    // --------------------------------------------------

    private void PlayFinalBossSound(string soundName, float volume = 1f)
    {
        if (string.IsNullOrEmpty(soundName))
            return;

        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySFX(soundName, Mathf.Clamp01(volume));
    }

    // --------------------------------------------------
    // BAÞLANGIÇ
    // --------------------------------------------------

    private void ApplyAggressiveCombatTuning()
    {
        // Mevcut sahnelerde Inspector eski serialized deðerleri saklayabilir.
        // Bunlar yalnýzca eski/yavaþ deðerleri yeni savaþ temposunun altýna
        // düþürmeyecek þekilde sýnýrlandýrýlýr; daha yüksek özel deðerler korunur.
        walkSpeed = Mathf.Max(walkSpeed, 2.0f);
        runSpeed = Mathf.Max(runSpeed, 25f);
        runDashCount = Mathf.Max(runDashCount, 3);
        runWindup = Mathf.Max(runWindup, runMinimumReadableWindup);
        runDashTelegraph = Mathf.Max(runDashTelegraph, runMinimumReadableTelegraph);
        runDashRecovery = Mathf.Min(runDashRecovery, 0.14f);
        runAttackCooldown = Mathf.Min(runAttackCooldown, 11.5f);
        runDamage = Mathf.Max(runDamage, 22f);
        runWakeRadius = Mathf.Max(runWakeRadius, 2.05f);
        runWakeDamage = Mathf.Max(runWakeDamage, 11f);

        attackCooldown = Mathf.Min(attackCooldown, 2.65f);
        attackWindup = Mathf.Min(attackWindup, 0.44f);
        bulletSpeed = Mathf.Max(bulletSpeed, 6.8f);
        bulletCount = Mathf.Max(bulletCount, 9);
        projectileDamage = Mathf.Max(projectileDamage, 11f);
        jumpAttackCooldown = Mathf.Min(jumpAttackCooldown, 7.5f);
        turnAttackCooldown = Mathf.Min(turnAttackCooldown, 9.5f);
        spikeAttackCooldown = Mathf.Min(spikeAttackCooldown, 13.5f);
        contactDamage = Mathf.Max(contactDamage, 18f);
    }

    private void Awake()
    {
        ApplyAggressiveCombatTuning();

        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();

        // Rigidbody hareketleri (özellikle dash ve zýplama) fizik kareleri
        // arasýnda yumuþatýlýr; düþük FPS'te kare atlama/ýþýnlanma hissi azalýr.
        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        if (animator == null)
            animator = GetComponent<Animator>();

        originalBossScale = transform.localScale;

        if (sr != null)
            originalSortingOrder = sr.sortingOrder;

        FindEffectObjects();

        if (slashEffectObject != null)
        {
            slashEffectOriginalParent = slashEffectObject.transform.parent;
            slashEffectOriginalLocalPosition = slashEffectObject.transform.localPosition;
            slashEffectOriginalLocalRotation = slashEffectObject.transform.localRotation;
            slashEffectOriginalLocalScale = slashEffectObject.transform.localScale;
            slashEffectTransformCached = true;
        }

        if (dustEffectObject != null)
        {
            dustEffectOriginalParent = dustEffectObject.transform.parent;
            dustEffectOriginalLocalPosition = dustEffectObject.transform.localPosition;
            dustEffectOriginalLocalRotation = dustEffectObject.transform.localRotation;
            dustEffectOriginalLocalScale = dustEffectObject.transform.localScale;
            dustEffectTransformCached = true;
        }

        CacheAuraRenderers();
        CreateProximityAuraVisual();

        CreateAttackTelegraph();
        CreateJumpShadow();
        CreateRunLaneVisual();
        CreateRunTrail();
        CreateNovaFanVisual();
        CreateDominionVisual();

        if (slashEffectObject != null)
        {
            slashEffectObject.SetActive(false);
            RestoreSlashEffectTransform();
        }

        if (dustEffectObject != null)
        {
            dustEffectObject.SetActive(false);
            RestoreDustEffectTransform();
        }

        if (impactEffectObject != null)
            impactEffectObject.SetActive(false);

        if (spikeEffectObject != null)
            spikeEffectObject.SetActive(false);
    }

    private void FindEffectObjects()
    {
        if (bossOverlayObject == null)
        {
            Transform t = transform.Find("BossOverlay");
            if (t != null) bossOverlayObject = t.gameObject;
        }

        if (bossOverlayObject != null && bossOverlayAnimator == null)
            bossOverlayAnimator = bossOverlayObject.GetComponent<Animator>();

        if (slashEffectObject == null)
        {
            Transform t = transform.Find("SlashEffect");
            if (t != null) slashEffectObject = t.gameObject;
        }

        if (slashEffectObject != null && slashEffectAnimator == null)
            slashEffectAnimator = slashEffectObject.GetComponent<Animator>();

        if (dustEffectObject == null)
        {
            Transform t = transform.Find("DustEffect");
            if (t != null) dustEffectObject = t.gameObject;
        }

        if (dustEffectObject != null && dustEffectAnimator == null)
            dustEffectAnimator = dustEffectObject.GetComponent<Animator>();

        if (impactEffectObject == null)
        {
            Transform t = transform.Find("ImpactEffect");
            if (t != null) impactEffectObject = t.gameObject;
        }

        if (impactEffectObject != null && impactEffectAnimator == null)
            impactEffectAnimator = impactEffectObject.GetComponent<Animator>();

        if (auraEffectObject == null)
        {
            Transform t = transform.Find("AuraEffect");
            if (t != null) auraEffectObject = t.gameObject;
        }

        if (auraEffectObject != null && auraEffectAnimator == null)
            auraEffectAnimator = auraEffectObject.GetComponent<Animator>();

        if (spikeEffectObject == null)
        {
            Transform t = transform.Find("SpikeEffect");
            if (t != null) spikeEffectObject = t.gameObject;
        }

        if (spikeEffectObject != null && spikeEffectAnimator == null)
            spikeEffectAnimator = spikeEffectObject.GetComponent<Animator>();
    }

    private void CacheAuraRenderers()
    {
        if (auraEffectObject == null)
            return;

        auraRenderers = auraEffectObject.GetComponentsInChildren<SpriteRenderer>(true);
        originalAuraColors = new Color[auraRenderers.Length];

        for (int i = 0; i < auraRenderers.Length; i++)
        {
            if (auraRenderers[i] != null)
                originalAuraColors[i] = auraRenderers[i].color;
        }
    }

    private void Start()
    {
        health = maxHealth;

        // Aura ilk karede aniden hasar vermesin; oyuncuya yaklaþma tehlikesini
        // görüp geri çekilmesi için kýsa bir giriþ penceresi býrak.
        nextProximityAuraDamageTime = Time.time +
            Mathf.Max(0.2f, proximityAuraDamageInterval);

        nextAttackTime = Time.time + 2f;
        nextJumpAttackTime = Time.time + jumpAttackCooldown;
        nextTurnAttackTime = Time.time + turnAttackCooldown;
        nextSpikeAttackTime = Time.time + spikeAttackCooldown;
        nextRunAttackTime = Time.time + runAttackCooldown;
        nextDominionAttackTime = Time.time + dominionFirstUseDelay;

        currentPhase = FinalBossPhase.Judgment;
        pendingFollowupAttack = FollowupAttack.None;

        GameObject p = GameObject.FindGameObjectWithTag("Player");

        if (p != null)
        {
            player = p.transform;
            playerCollider = p.GetComponent<Collider2D>();

            if (playerCollider == null)
                playerCollider = p.GetComponentInChildren<Collider2D>();
        }

        if (auraEffectObject != null)
        {
            auraEffectObject.SetActive(true);

            if (auraEffectAnimator != null)
                auraEffectAnimator.Play("Boss_AuraEffect", 0, 0f);
        }

        if (bossOverlayObject != null)
            bossOverlayObject.SetActive(true);

        if (animator == null)
            Debug.LogError("FinalBoss Animator bulunamadý!", this);

        if (bossOverlayAnimator == null)
            Debug.LogWarning("BossOverlay Animator bulunamadý!", this);

        if (player == null)
            Debug.LogError("Player etiketiyle oyuncu bulunamadý!", this);

        PlayFinalBossSound(introSound, introSoundVolume);
    }

    public void InitHealthUI()
    {
        if (bossBarPanel != null)
        {
            bossBarPanel.SetActive(true);

            if (bossNameText != null)
                bossNameText.text = "KARA EFENDÝ (FINAL BOSS)";

            if (bossHealthFill != null)
            {
                bossHealthFill.color = new Color(0.43f, 0.025f, 0.055f, 1f);
                bossHealthFill.fillAmount = 1f;
            }
        }
    }

    // --------------------------------------------------
    // ANA GÜNCELLEME
    // --------------------------------------------------

    private void Update()
    {
        if (isDead || player == null)
            return;

        UpdateFacing();
        UpdateAnimation();
        UpdateEnrageAura();
        UpdateProximityAuraVisual();
        CheckProximityAuraDamage();
        CheckEnrage();

        if (isAttacking)
            return;

        // Aþama kombinasyonlarý normal saldýrý zamanlayýcýsýndan önce tamamlanýr.
        // Böylece oyuncu saldýrý sýrasýný okuyabilir ve iki saldýrý arasýnda
        // kýsa bir kaçýþ penceresi bulabilir.
        if (pendingFollowupAttack != FollowupAttack.None)
        {
            if (Time.time < nextComboTime)
                return;

            FollowupAttack followup = pendingFollowupAttack;
            pendingFollowupAttack = FollowupAttack.None;

            if (followup == FollowupAttack.Nova)
            {
                nextAttackTime = Time.time + GetAdjustedCooldown(attackCooldown);
                attackCoroutine = StartCoroutine(ShootNovaRoutine());
                return;
            }

            if (followup == FollowupAttack.Spike)
            {
                nextSpikeAttackTime = Time.time + GetAdjustedCooldown(spikeAttackCooldown);
                attackCoroutine = StartCoroutine(SpikeAttackRoutine());
                return;
            }
        }

        float playerDistance = Vector2.Distance(transform.position, player.position);

        // Alan hükmü yalnýzca oyuncu gerçekten bossun çevresindeyken açýlýr.
        // Böylece boss boþ bir bölgeye kendi etrafýnda saldýrý harcamaz.
        if (currentPhase != FinalBossPhase.Judgment &&
            playerDistance <= dominionRadius &&
            Time.time >= nextDominionAttackTime)
        {
            nextDominionAttackTime = Time.time + GetAdjustedCooldown(dominionCooldown);
            attackCoroutine = StartCoroutine(DominionAttackRoutine());
            return;
        }

        // Uzun menzilli hareketler yakýn mesafede kullanýlmaz.
        // Yakýn dövüþ yalnýzca oyuncu gerçekten temas/menzil alanýndaysa seçilir.
        if (playerDistance >= jumpMinimumTargetDistance &&
            Time.time >= nextJumpAttackTime)
        {
            nextJumpAttackTime = Time.time + GetAdjustedCooldown(jumpAttackCooldown);
            attackCoroutine = StartCoroutine(JumpAttackRoutine());
            return;
        }

        if (playerDistance >= runMinimumTargetDistance &&
            Time.time >= nextRunAttackTime)
        {
            nextRunAttackTime = Time.time + GetAdjustedCooldown(runAttackCooldown);
            attackCoroutine = StartCoroutine(RunAttackRoutine());
            return;
        }

        if (Time.time >= nextSpikeAttackTime)
        {
            nextSpikeAttackTime = Time.time + GetAdjustedCooldown(spikeAttackCooldown);
            attackCoroutine = StartCoroutine(SpikeAttackRoutine());
            return;
        }

        if (playerDistance <= turnAttackRange && Time.time >= nextTurnAttackTime)
        {
            nextTurnAttackTime = Time.time + GetAdjustedCooldown(turnAttackCooldown);
            attackCoroutine = StartCoroutine(TurnAttackRoutine());
            return;
        }

        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + GetAdjustedCooldown(attackCooldown);
            attackCoroutine = StartCoroutine(ShootNovaRoutine());
        }
    }

    private void FixedUpdate()
    {
        if (isDead || rb == null || player == null)
            return;

        // Atýlýþ hareketini coroutine MovePosition ile yönetir.
        if (isRunning)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (isJumping)
            return;

        if (isAttacking && !isRangedAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direction = ((Vector2)player.position - rb.position).normalized;
        float currentWalkSpeed = isEnraged
            ? walkSpeed * enrageWalkSpeedMultiplier
            : walkSpeed;

        if (currentPhase == FinalBossPhase.Ruin)
            currentWalkSpeed *= Mathf.Max(1f, phaseThreeWalkSpeedMultiplier);

        if (isRangedAttacking)
            currentWalkSpeed *= Mathf.Clamp(rangedMoveSpeedMultiplier, 0.25f, 1f);

        rb.linearVelocity = direction * currentWalkSpeed;
    }

    private void UpdateFacing()
    {
        if (sr == null || player == null)
            return;

        float dirX = isRunning
            ? runDirection.x
            : player.position.x - transform.position.x;

        if (Mathf.Abs(dirX) > 0.05f)
            sr.flipX = dirX < 0f;
    }

    private void UpdateAnimation()
    {
        if (animator == null || rb == null || isDead)
            return;

        float currentSpeed = isRunning
            ? runSpeed
            : rb.linearVelocity.magnitude;

        if (isJumping)
            currentSpeed = 0f;

        animator.SetFloat(SpeedHash, currentSpeed, 0.1f, Time.deltaTime);
    }

    private void CheckEnrage()
    {
        if (maxHealth <= 0f)
            return;

        float healthPercent = health / maxHealth;

        // Eski enrageHealthPercent ayarý korunur. Eski Inspector'da daha yüksek
        // bir deðer seçilmiþse ikinci aþama o deðerde baþlayabilir.
        float phaseTwoThreshold = Mathf.Clamp01(
            Mathf.Max(phaseTwoHealthPercent, enrageHealthPercent)
        );
        float phaseThreeThreshold = Mathf.Clamp(
            phaseThreeHealthPercent,
            0.05f,
            Mathf.Max(0.05f, phaseTwoThreshold - 0.05f)
        );

        if (currentPhase == FinalBossPhase.Judgment &&
            healthPercent <= phaseTwoThreshold)
        {
            currentPhase = FinalBossPhase.Wrath;
            isEnraged = true;
            pendingFollowupAttack = FollowupAttack.None;
            RefreshAttackTimersForPhase();

            PlayFinalBossSound(phaseTwoSound, phaseSoundVolume);

            // Öfke fazýnýn mekanikleri açýlýr, ancak kýrmýzýya boyayan Enrage
            // animasyon tetiklenmez. Boss ve aura özgün renklerinde kalýr.
            if (KameraTakip.Instance != null)
                KameraTakip.Instance.Sars(0.28f, 0.10f);

            Debug.Log("Kara Efendi ikinci aþamaya geçti: Öfke.", this);
        }

        if (currentPhase == FinalBossPhase.Wrath &&
            healthPercent <= phaseThreeThreshold)
        {
            currentPhase = FinalBossPhase.Ruin;
            pendingFollowupAttack = FollowupAttack.None;
            RefreshAttackTimersForPhase();

            PlayFinalBossSound(phaseThreeSound, phaseSoundVolume);

            if (KameraTakip.Instance != null)
                KameraTakip.Instance.Sars(0.42f, 0.14f);

            Debug.Log("Kara Efendi son aþamaya geçti: Yýkým.", this);
        }
    }

    private float GetAdjustedCooldown(float baseCooldown)
    {
        float multiplier = 1f;

        if (currentPhase == FinalBossPhase.Wrath)
            multiplier = phaseTwoCooldownMultiplier;
        else if (currentPhase == FinalBossPhase.Ruin)
            multiplier = phaseThreeCooldownMultiplier;

        return Mathf.Max(0.75f, baseCooldown * Mathf.Clamp(multiplier, 0.65f, 1f));
    }

    private void RefreshAttackTimersForPhase()
    {
        // Aþama deðiþtiðinde bütün saldýrýlarýn ayný anda hazýr olup
        // oyuncuya üst üste binmesini önlemek için kýsa bir yeniden ritimleme.
        float breathingFactor = 0.45f;
        nextAttackTime = Time.time + GetAdjustedCooldown(attackCooldown) * breathingFactor;
        nextJumpAttackTime = Time.time + GetAdjustedCooldown(jumpAttackCooldown) * breathingFactor;
        nextTurnAttackTime = Time.time + GetAdjustedCooldown(turnAttackCooldown) * breathingFactor;
        nextSpikeAttackTime = Time.time + GetAdjustedCooldown(spikeAttackCooldown) * breathingFactor;
        nextRunAttackTime = Time.time + GetAdjustedCooldown(runAttackCooldown) * breathingFactor;
        nextDominionAttackTime = Time.time + Mathf.Max(5f, GetAdjustedCooldown(dominionCooldown) * 0.55f);
    }

    private void QueueFollowupAttack(FollowupAttack attack)
    {
        if (isDead || attack == FollowupAttack.None)
            return;

        pendingFollowupAttack = attack;
        nextComboTime = Time.time + Mathf.Max(0.2f, phaseComboDelay);
    }

    private void UpdateEnrageAura()
    {
        // Öfke aþamasýnda bossun veya aurasýnýn kýrmýzýya boyanmasýný istemiyoruz.
        // Aura prefabýndaki özgün renkleri koru; faz deðiþimi yalnýzca saldýrý
        // temposunu ve saldýrý çeþitliliðini etkilesin.
        if (auraRenderers == null || originalAuraColors == null)
            return;

        for (int i = 0; i < auraRenderers.Length; i++)
        {
            if (auraRenderers[i] != null)
                auraRenderers[i].color = originalAuraColors[i];
        }
    }

    private void PlayOverlay(int triggerHash)
    {
        if (bossOverlayAnimator == null || isDead)
            return;

        bossOverlayAnimator.SetTrigger(triggerHash);
    }

    private float GetClipLength(
        Animator targetAnimator,
        string clipName,
        float fallbackDuration)
    {
        if (targetAnimator == null)
            return fallbackDuration;

        RuntimeAnimatorController controller = targetAnimator.runtimeAnimatorController;
        if (controller == null)
            return fallbackDuration;

        foreach (AnimationClip clip in controller.animationClips)
        {
            if (clip.name == clipName)
                return clip.length;
        }

        return fallbackDuration;
    }

    // --------------------------------------------------
    // KOÞMA SALDIRISI - UYAR, YÖNÜNÜ GÖSTER, ATIL, TOPARLAN
    // --------------------------------------------------

    private IEnumerator RunAttackRoutine()
    {
        isAttacking = true;
        isRunning = false;
        runHitsThisAttack = 0;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        BeginRunPlayerCollisionIgnore();

        float attackStartTime = Time.time;
        int totalDashes = runDashCount;
        if (currentPhase == FinalBossPhase.Wrath)
            totalDashes = Mathf.Min(5, totalDashes + 1);
        else if (currentPhase == FinalBossPhase.Ruin)
            totalDashes = Mathf.Min(6, totalDashes + 2);

        if (sr != null)
            sr.color = Color.white;

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.10f, 0.035f);

        for (int i = 0; i < totalDashes && !isDead; i++)
        {
            float attackElapsed = Time.time - attackStartTime;
            if (attackElapsed >= runDuration - 0.25f)
                break;

            Vector2 dashStart;
            Vector2 dashEnd;
            ChooseRunDashPath(out dashStart, out dashEnd, i);

            float warningDuration = i == 0
                ? Mathf.Max(runWindup, runMinimumReadableWindup)
                : Mathf.Max(runDashTelegraph, runMinimumReadableTelegraph);

            // Oyuncuya saldýrýnýn yönünü ve varýþ bölgesini göster.
            SetRunLane(dashStart, dashEnd);
            float dashImpactWarningRadius = Mathf.Max(runWarningRadius, runWakeRadius);
            SetTelegraph(dashEnd, dashImpactWarningRadius, runIndicatorColor);
            PlayRunChargeDust(dashStart);
            PlayFinalBossSound(runChargeSound, runSoundVolume);

            yield return StartCoroutine(
                RunDashTelegraphRoutine(
                    dashStart,
                    dashEnd,
                    warningDuration
                )
            );

            if (isDead)
                yield break;

            HideTelegraph();
            HideRunLane();

            yield return StartCoroutine(
                PerformRunDash(dashStart, dashEnd)
            );

            if (isDead)
                yield break;

            PlayDustEffectAt(dashEnd);

            // Her atýlýþýn sonunda kýsa, okunabilir bir toparlanma.
            float recovery = Mathf.Max(0f, runDashRecovery);
            if (recovery > 0f)
            {
                float recoveryElapsed = 0f;
                while (recoveryElapsed < recovery && !isDead)
                {
                    recoveryElapsed += Time.deltaTime;
                    yield return null;
                }
            }
        }

        EndRunPlayerCollisionIgnore();
        HideTelegraph();
        HideRunLane();

        isRunning = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        transform.localScale = originalBossScale;

        if (sr != null && !isDead)
            sr.color = Color.white;

        if (!isDead)
            yield return new WaitForSeconds(0.12f);

        isAttacking = false;
        attackCoroutine = null;
    }

    private IEnumerator RunDashTelegraphRoutine(
        Vector2 start,
        Vector2 end,
        float duration)
    {
        float elapsed = 0f;
        duration = Mathf.Max(0.1f, duration);

        while (elapsed < duration && !isDead)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);

            UpdateTelegraphPulse(Mathf.Max(runWarningRadius, runWakeRadius), 8f);
            UpdateRunLanePulse(pulse);

            if (sr != null)
            {
                Color warningColor = Color.Lerp(
                    new Color(0.34f, 0.018f, 0.04f, 1f),
                    new Color(0.62f, 0.035f, 0.065f, 1f),
                    0.18f + pulse * 0.32f
                );
                sr.color = warningColor;
            }

            float scalePulse = 1f + pulse * 0.018f;
            transform.localScale = new Vector3(
                originalBossScale.x * scalePulse,
                originalBossScale.y / scalePulse,
                originalBossScale.z
            );

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.localScale = originalBossScale;
        if (sr != null && !isDead)
            sr.color = Color.white;
    }

    private IEnumerator PerformRunDash(Vector2 start, Vector2 end)
    {
        Vector2 dashVector = end - start;
        float distance = dashVector.magnitude;

        if (distance < 0.1f)
            yield break;

        runDirection = dashVector.normalized;
        runHitThisDash = false;
        previousRunPosition = start;
        isRunning = true;

        PlayFinalBossSound(runDashSound, runSoundVolume);

        if (sr != null && Mathf.Abs(runDirection.x) > 0.05f)
            sr.flipX = runDirection.x < 0f;

        float currentRunSpeed = isEnraged
            ? runSpeed * enrageRunSpeedMultiplier
            : runSpeed;

        if (currentPhase == FinalBossPhase.Ruin)
            currentRunSpeed *= Mathf.Max(1f, phaseThreeRunSpeedMultiplier);

        float dashDuration = Mathf.Clamp(
            distance / Mathf.Max(1f, currentRunSpeed),
            0.20f,
            0.62f
        );

        if (runTrail != null)
        {
            runTrail.Clear();
            runTrail.emitting = true;
        }

        // Baþlangýç tozu hazýrlýk aþamasýnda PlayRunChargeDust ile gösteriliyor;
        // burada ikinci bir büyük dust animasyonu bindirmiyoruz.
        if (KameraTakip.Instance != null)
            KameraTakip.Instance.YonluSars(runDirection, 0.055f, 0.025f);

        float elapsed = 0f;

        while (elapsed < dashDuration && !isDead)
        {
            float progress = Mathf.Clamp01(elapsed / dashDuration);
            Vector2 currentPosition = Vector2.Lerp(start, end, progress);

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.MovePosition(currentPosition);
            }
            else
            {
                transform.position = currentPosition;
            }

            // Hýzlý atýlýþ sýrasýnda hafif gövde sýkýþmasý.
            float pulse = Mathf.Sin(progress * Mathf.PI);
            transform.localScale = new Vector3(
                originalBossScale.x * (1f + pulse * 0.035f),
                originalBossScale.y * (1f - pulse * 0.045f),
                originalBossScale.z
            );

            CheckRunDashHit(previousRunPosition, currentPosition);
            previousRunPosition = currentPosition;

            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        if (rb != null)
        {
            // Son fizik adýmýndaki küçük kalan mesafeyi MovePosition ile tamamla;
            // rb.position'ý doðrudan deðiþtirmek görüntüde ani sýçrama oluþturabilir.
            rb.MovePosition(end);
            rb.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            rb.linearVelocity = Vector2.zero;
        }
        else
        {
            transform.position = end;
        }

        isRunning = false;
        transform.localScale = originalBossScale;
        PlayDashImpactEffect(end, runDirection);
        PlayDustEffectAt(end);
        PlayFinalBossSound(runDashEndSound, runSoundVolume);

        if (runTrail != null)
            runTrail.emitting = false;

        if (sr != null && !isDead)
            sr.color = Color.white;
    }

    private void CheckRunDashHit(Vector2 previousPosition, Vector2 currentPosition)
    {
        if (runHitThisDash || runHitsThisAttack >= runMaxHitsPerAttack || player == null)
            return;

        Vector2 playerPosition = player.position;
        float bodyDistance = DistancePointToSegment(
            playerPosition,
            previousPosition,
            currentPosition
        );

        float damage = 0f;
        if (bodyDistance <= runHitRadius)
        {
            // Ýç katman: dash gövdesinin doðrudan çarpmasý.
            damage = runDamage;
        }
        else if (bodyDistance <= runWakeRadius)
        {
            // Dýþ katman: daha geniþ fakat daha düþük hasarlý basýnç dalgasý.
            damage = runWakeDamage;
        }
        else
        {
            return;
        }

        // Bu dash oyuncuya yalnýzca bir kez temas edebilir.
        // TakeDamage içindeki Shift dodge/i-frame kontrolü son anda kaçýþý saðlar.
        runHitThisDash = true;

        PlayerMovement playerScript = player.GetComponent<PlayerMovement>();
        if (playerScript == null)
            playerScript = player.GetComponentInParent<PlayerMovement>();
        if (playerScript == null)
            return;

        int healthBefore = playerScript.currentHealth;
        playerScript.TakeDamage(Mathf.RoundToInt(damage));

        if (playerScript.currentHealth < healthBefore)
        {
            runHitsThisAttack++;
            PlayFinalBossSound(runDashHitSound, runSoundVolume);

            Vector2 contactPoint = ClosestPointOnSegment(
                playerPosition,
                previousPosition,
                currentPosition
            );
            PlayDashImpactEffect(contactPoint, runDirection);

            if (KameraTakip.Instance != null)
                KameraTakip.Instance.YonluSars(runDirection, 0.09f, 0.12f);
        }
    }

    private float DistancePointToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 segment = b - a;
        float lengthSquared = segment.sqrMagnitude;

        if (lengthSquared <= 0.0001f)
            return Vector2.Distance(point, a);

        float t = Mathf.Clamp01(Vector2.Dot(point - a, segment) / lengthSquared);
        Vector2 closest = a + segment * t;
        return Vector2.Distance(point, closest);
    }

    private Vector2 ClosestPointOnSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 segment = b - a;
        float lengthSquared = segment.sqrMagnitude;
        if (lengthSquared <= 0.0001f)
            return a;

        float t = Mathf.Clamp01(Vector2.Dot(point - a, segment) / lengthSquared);
        return a + segment * t;
    }

    private void ChooseRunDashPath(out Vector2 start, out Vector2 end, int dashIndex)
    {
        Vector2 rawStart = rb != null
            ? rb.position
            : (Vector2)transform.position;

        // Boss sýnýr dýþýna taþmýþsa konumunu bir karede kenara ýþýnlama.
        // Gerçek mevcut noktasýndan baþlar; yalnýzca dash hedefi güvenli alana alýnýr.
        start = rawStart;
        Vector2 safeBoundaryOrigin = runUseArenaBounds
            ? ClampRunPosition(rawStart)
            : rawStart;

        if (player == null)
        {
            Vector2 safeFallback = Vector2.right;
            end = start + safeFallback * runMinimumDashDistance;
            if (runUseArenaBounds)
                end = ClampRunPosition(end);
            return;
        }

        // Oyuncunun tam mevcut noktasýna deðil, çok kýsa süre sonraki
        // tahmini konumuna yönelir. Böylece oyuncu hareket ediyorsa dash
        // onu takip eder; boþ bir yöne rastgele savrulmaz.
        Vector2 predictedPlayerPosition = (Vector2)player.position +
            GetPlayerVelocity() * Mathf.Clamp(targetPredictionTime, 0f, 0.4f);

        Vector2 toTarget = predictedPlayerPosition - start;
        if (toTarget.sqrMagnitude < 0.001f)
            toTarget = (Vector2)player.position - start;

        Vector2 towardPlayer = toTarget.sqrMagnitude > 0.001f
            ? toTarget.normalized
            : Vector2.right;

        float targetDistance = toTarget.magnitude;
        float desiredTravel = Mathf.Clamp(
            targetDistance + Mathf.Max(0f, runPassBeyondPlayer),
            Mathf.Max(1f, runMinimumDashDistance),
            Mathf.Max(runMinimumDashDistance, runDashDistance)
        );

        // Yalnýzca ufak ve sýralý açý farklarý kullanýlýr. Rastgele 90-180
        // derece dönüþler veya oyuncunun arkasýna boþ dash atma yoktur.
        float[] smallAimOffsets = { 0f, -5f, 5f, 0f, 3f, -3f };
        float aimOffset = smallAimOffsets[Mathf.Abs(dashIndex) % smallAimOffsets.Length];

        Vector2 chosenDirection = RotateDirection(towardPlayer, aimOffset).normalized;
        float bestAvailable = -1f;
        bool foundUsablePath = false;

        // Oyuncuya dönük rotanýn ucu duvara çok yakýnsa, sadece birkaç
        // derecelik düzeltmelerle hâlâ hedef yönünde kalan güvenli rota seçilir.
        float[] boundaryOffsets = { 0f, -7f, 7f, -14f, 14f };
        for (int i = 0; i < boundaryOffsets.Length; i++)
        {
            Vector2 candidate = RotateDirection(
                chosenDirection,
                boundaryOffsets[i]
            ).normalized;

            float available = runUseArenaBounds
                ? DistanceToRunBoundary(safeBoundaryOrigin, candidate)
                : runDashDistance;

            if (available > bestAvailable)
            {
                bestAvailable = available;
                if (!foundUsablePath)
                    chosenDirection = candidate;
            }

            if (available >= Mathf.Min(runMinimumDashDistance, desiredTravel))
            {
                chosenDirection = candidate;
                foundUsablePath = true;
                bestAvailable = available;
                break;
            }
        }

        float travelDistance = Mathf.Min(desiredTravel, Mathf.Max(0.75f, bestAvailable));
        travelDistance = Mathf.Min(travelDistance, runDashDistance);

        end = start + chosenDirection * travelDistance;
        if (runUseArenaBounds)
            end = ClampRunPosition(end);
    }

    private Vector2 GetPlayerVelocity()
    {
        if (player == null)
            return Vector2.zero;

        Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
        if (playerBody == null)
            playerBody = player.GetComponentInParent<Rigidbody2D>();

        return playerBody != null ? playerBody.linearVelocity : Vector2.zero;
    }

    private Vector2 RotateDirection(Vector2 direction, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);

        return new Vector2(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos
        );
    }

    private Vector2 ClampRunPosition(Vector2 position)
    {
        float padding = Mathf.Max(0f, runBoundaryPadding);

        float minX = runArenaMin.x + padding;
        float maxX = runArenaMax.x - padding;
        float minY = runArenaMin.y + padding;
        float maxY = runArenaMax.y - padding;

        if (minX > maxX)
        {
            float centerX = (runArenaMin.x + runArenaMax.x) * 0.5f;
            minX = maxX = centerX;
        }

        if (minY > maxY)
        {
            float centerY = (runArenaMin.y + runArenaMax.y) * 0.5f;
            minY = maxY = centerY;
        }

        return new Vector2(
            Mathf.Clamp(position.x, minX, maxX),
            Mathf.Clamp(position.y, minY, maxY)
        );
    }

    private float DistanceToRunBoundary(Vector2 origin, Vector2 direction)
    {
        Vector2 safeMin = new Vector2(
            runArenaMin.x + runBoundaryPadding,
            runArenaMin.y + runBoundaryPadding
        );

        Vector2 safeMax = new Vector2(
            runArenaMax.x - runBoundaryPadding,
            runArenaMax.y - runBoundaryPadding
        );

        float distance = float.MaxValue;

        if (direction.x > 0.0001f)
            distance = Mathf.Min(distance, (safeMax.x - origin.x) / direction.x);
        else if (direction.x < -0.0001f)
            distance = Mathf.Min(distance, (safeMin.x - origin.x) / direction.x);

        if (direction.y > 0.0001f)
            distance = Mathf.Min(distance, (safeMax.y - origin.y) / direction.y);
        else if (direction.y < -0.0001f)
            distance = Mathf.Min(distance, (safeMin.y - origin.y) / direction.y);

        if (distance == float.MaxValue)
            return runDashDistance;

        return Mathf.Max(0f, distance);
    }

    private void BeginRunPlayerCollisionIgnore()
    {
        if (col == null || playerCollider == null)
            return;

        previousPlayerCollisionIgnored =
            Physics2D.GetIgnoreCollision(col, playerCollider);

        Physics2D.IgnoreCollision(col, playerCollider, true);
        runCollisionIgnoreActive = true;
    }

    private void EndRunPlayerCollisionIgnore()
    {
        if (!runCollisionIgnoreActive)
            return;

        if (col != null && playerCollider != null)
        {
            Physics2D.IgnoreCollision(
                col,
                playerCollider,
                previousPlayerCollisionIgnored
            );
        }

        runCollisionIgnoreActive = false;
    }

    // --------------------------------------------------
    // YAKINLIK AURASI - ORGANÝK, ASÝMETRÝK KATMANLAR
    // --------------------------------------------------

    private void CreateProximityAuraVisual()
    {
        // Önceki aura nesnesi varsa temizle. Her aura katmaný ayrý bir
        // GameObject üzerinde tutulur; ayný GameObject'e birden fazla
        // LineRenderer eklemek bazý Unity sürümlerinde null döndürebilir.
        if (proximityAuraRoot != null)
            Destroy(proximityAuraRoot);

        proximityAuraRoot = new GameObject("FinalBoss_ProximityAura_OrganicLayers");
        if (proximityAuraRoot == null)
        {
            Debug.LogError("FinalBossAI: Yakýnlýk aurasý için root oluþturulamadý.", this);
            proximityAuraLayers = null;
            return;
        }

        proximityAuraRoot.transform.SetParent(transform, false);
        proximityAuraRoot.transform.localPosition = Vector3.zero;
        proximityAuraRoot.transform.localRotation = Quaternion.identity;
        proximityAuraRoot.transform.localScale = Vector3.one;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        if (proximityAuraMaterial == null && shader != null)
            proximityAuraMaterial = new Material(shader);

        proximityAuraLayers = new LineRenderer[4];

        for (int i = 0; i < proximityAuraLayers.Length; i++)
        {
            GameObject layerObject = new GameObject("AuraLayer_" + i);
            if (layerObject == null)
                continue;

            layerObject.transform.SetParent(proximityAuraRoot.transform, false);
            layerObject.transform.localPosition = Vector3.zero;
            layerObject.transform.localRotation = Quaternion.identity;
            layerObject.transform.localScale = Vector3.one;

            LineRenderer lr = layerObject.AddComponent<LineRenderer>();
            if (lr == null)
            {
                Debug.LogWarning(
                    "FinalBossAI: Aura katmaný " + i + " için LineRenderer oluþturulamadý.",
                    this
                );
                Destroy(layerObject);
                continue;
            }

            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = 56;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 3;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;

            if (proximityAuraMaterial != null)
                lr.sharedMaterial = proximityAuraMaterial;

            if (sr != null)
            {
                lr.sortingLayerID = sr.sortingLayerID;
                lr.sortingOrder = sr.sortingOrder - 5 + i;
            }

            proximityAuraLayers[i] = lr;
        }

        // Hiçbir LineRenderer üretilemediyse oyun devam etsin; aura hasar
        // kontrolü bundan baðýmsýzdýr ve görsel güncellemesi null-safe'dir.
        bool hasAnyLayer = false;
        for (int i = 0; i < proximityAuraLayers.Length; i++)
        {
            if (proximityAuraLayers[i] != null)
            {
                hasAnyLayer = true;
                break;
            }
        }

        if (!hasAnyLayer)
            Debug.LogWarning("FinalBossAI: Yakýnlýk aurasý görsel katmanlarý oluþturulamadý.", this);
    }

    private void UpdateProximityAuraVisual()
    {
        if (proximityAuraLayers == null || proximityAuraRoot == null || isDead)
            return;

        Vector2 center = rb != null ? rb.position : (Vector2)transform.position;
        float time = Time.time;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 2.1f);

        float[] radiusFactors = { 0.43f, 0.64f, 0.83f, 1.0f };
        float[] widthFactors = { 0.19f, 0.135f, 0.095f, 0.065f };
        Color[] colors =
        {
            new Color(0.006f, 0.001f, 0.003f, 0.78f),
            new Color(0.045f, 0.003f, 0.010f, 0.67f),
            new Color(0.19f, 0.008f, 0.025f, 0.47f),
            new Color(0.10f, 0.004f, 0.015f, 0.30f)
        };

        for (int layer = 0; layer < proximityAuraLayers.Length; layer++)
        {
            LineRenderer lr = proximityAuraLayers[layer];
            if (lr == null)
                continue;

            float baseRadius = Mathf.Max(0.25f, proximityAuraVisualRadius) *
                radiusFactors[layer] * (1f + pulse * (layer == 0 ? 0.035f : 0.065f));

            lr.startWidth = Mathf.Max(0.025f, proximityAuraVisualRadius * widthFactors[layer]);
            lr.endWidth = lr.startWidth * (0.48f + pulse * 0.12f);

            Color color = colors[layer];
            float phase = time * (0.48f + layer * 0.11f) + layer * 1.73f;
            color.a *= 0.82f + pulse * 0.18f;
            lr.startColor = color;
            lr.endColor = new Color(color.r, color.g, color.b, color.a * 0.42f);

            for (int i = 0; i < lr.positionCount; i++)
            {
                float angle = (i / (float)(lr.positionCount - 1)) * Mathf.PI * 2f;
                float broad = Mathf.Sin(angle * (2.2f + layer * 0.35f) + phase) * 0.075f;
                float jagged = Mathf.Sin(angle * (5.0f + layer) - phase * 1.4f) * 0.035f;
                float broken = Mathf.Sin(angle * 9.0f + phase * 0.7f) * 0.014f;
                float radius = baseRadius * (1f + broad + jagged + broken);

                float xStretch = 1f + Mathf.Sin(phase + layer) * 0.045f;
                float yStretch = 0.78f + Mathf.Cos(phase * 0.8f + layer) * 0.035f;

                Vector3 point = new Vector3(
                    center.x + Mathf.Cos(angle) * radius * xStretch,
                    center.y + Mathf.Sin(angle) * radius * yStretch,
                    transform.position.z + 0.035f + layer * 0.001f
                );
                lr.SetPosition(i, point);
            }

            lr.enabled = true;
        }
    }

    private void CheckProximityAuraDamage()
    {
        if (isDead || isRunning || player == null ||
            Time.time < nextProximityAuraDamageTime)
            return;

        float distance = Vector2.Distance(
            rb != null ? rb.position : (Vector2)transform.position,
            player.position
        );

        if (distance > Mathf.Max(0.1f, proximityAuraDamageRadius))
            return;

        PlayerMovement playerScript = player.GetComponent<PlayerMovement>();
        if (playerScript == null)
            playerScript = player.GetComponentInParent<PlayerMovement>();

        if (playerScript == null)
            return;

        nextProximityAuraDamageTime = Time.time +
            Mathf.Max(0.2f, proximityAuraDamageInterval);

        int healthBefore = playerScript.currentHealth;
        playerScript.TakeDamage(Mathf.RoundToInt(proximityAuraDamage));

        // Dodge aktifken TakeDamage hasarý reddeder; aura zamanlayýcýsý yine
        // ilerler, böylece tek bir dodge sýrasýnda art arda hasar denenmez.
        if (playerScript.currentHealth < healthBefore &&
            KameraTakip.Instance != null)
        {
            Vector2 awayFromBoss =
                ((Vector2)player.position - (Vector2)transform.position).normalized;
            KameraTakip.Instance.YonluSars(awayFromBoss, 0.035f, 0.045f);
        }
    }

    // --------------------------------------------------
    // DASH ÇARPMASI - ÇOK KATMANLI, ASÝMETRÝK ORGANÝK GERÝ BÝLDÝRÝM
    // --------------------------------------------------

    private void PlayDashImpactEffect(Vector2 center, Vector2 direction)
    {
        if (!isDead)
            StartCoroutine(DashImpactEffectRoutine(center, direction));
    }

    private IEnumerator DashImpactEffectRoutine(Vector2 center, Vector2 direction)
    {
        GameObject root = new GameObject("Boss_DashImpact_OrganicBurst");
        if (root == null)
            yield break;

        // Efekt bossun çocuðu olmaz. Boss hareket etmeye devam etse bile darbe
        // tam çarpýþma noktasýnda kalýr; bossun önünde sürüklenmez.
        root.transform.position = new Vector3(center.x, center.y, transform.position.z + 0.045f);
        root.transform.SetParent(null, true);

        const int ringCount = 4;
        const int shardCount = 17;
        const int segmentCount = 34;
        LineRenderer[] rings = new LineRenderer[ringCount];
        LineRenderer[] shards = new LineRenderer[shardCount];

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        Material material = runLaneMaterial != null
            ? runLaneMaterial
            : proximityAuraMaterial;
        bool ownsMaterial = false;

        if (material == null && shader != null)
        {
            material = new Material(shader);
            ownsMaterial = true;
        }

        // Coroutine boss ölümüyle durdurulsa bile baðýmsýz efekt sahnede kalmasýn.
        const float duration = 0.48f;
        Destroy(root, duration + 0.12f);

        if (material == null)
        {
            Debug.LogWarning("FinalBossAI: Dash impact için shader/material bulunamadý.", this);
            yield break;
        }

        Color[] ringColors =
        {
            new Color(0.008f, 0.001f, 0.003f, 0.94f),
            new Color(0.075f, 0.003f, 0.012f, 0.90f),
            new Color(0.24f, 0.007f, 0.028f, 0.80f),
            new Color(0.40f, 0.015f, 0.045f, 0.58f)
        };

        int sortingLayer = sr != null ? sr.sortingLayerID : 0;
        int sortingOrder = sr != null ? sr.sortingOrder : 0;
        float effectZ = transform.position.z + 0.045f;

        for (int i = 0; i < ringCount; i++)
        {
            LineRenderer lr = root.AddComponent<LineRenderer>();
            if (lr == null)
                continue;

            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = segmentCount;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 3;
            lr.alignment = LineAlignment.View;
            lr.sharedMaterial = material;
            lr.sortingLayerID = sortingLayer;
            lr.sortingOrder = sortingOrder - 3 + i;
            lr.startColor = ringColors[i];
            lr.endColor = new Color(ringColors[i].r, ringColors[i].g, ringColors[i].b, 0f);
            rings[i] = lr;
        }

        for (int i = 0; i < shardCount; i++)
        {
            LineRenderer lr = root.AddComponent<LineRenderer>();
            if (lr == null)
                continue;

            lr.useWorldSpace = true;
            lr.loop = false;
            lr.positionCount = 3;
            lr.numCapVertices = 2;
            lr.alignment = LineAlignment.View;
            lr.sharedMaterial = material;
            lr.sortingLayerID = sortingLayer;
            lr.sortingOrder = sortingOrder + 1;
            shards[i] = lr;
        }

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.right;

        float angleBase = Mathf.Atan2(direction.y, direction.x);
        float seed = Mathf.Abs(center.x * 13.7f + center.y * 7.9f) + Time.time * 3.1f;
        float elapsed = 0f;

        while (elapsed < duration && root != null)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 2f);
            float fade = 1f - t;

            for (int ring = 0; ring < ringCount; ring++)
            {
                LineRenderer lr = rings[ring];
                if (lr == null) continue;

                float baseRadius = (0.20f + ring * 0.17f) + ease * (0.92f + ring * 0.39f);
                float ringPhase = seed + ring * 1.91f;
                float width = Mathf.Lerp(0.20f - ring * 0.036f, 0.009f, t);
                lr.startWidth = width;
                lr.endWidth = width * 0.38f;

                Color c = ringColors[ring];
                c.a *= fade;
                lr.startColor = c;
                lr.endColor = new Color(c.r, c.g, c.b, c.a * 0.12f);

                for (int j = 0; j < segmentCount; j++)
                {
                    float a = (j / (float)segmentCount) * Mathf.PI * 2f;
                    float irregular = Mathf.Sin(a * (2.5f + ring) + ringPhase) * 0.15f +
                                      Mathf.Sin(a * 5.7f - ringPhase * 0.8f) * 0.075f +
                                      Mathf.Sin(a * 9.0f + ringPhase) * 0.025f;
                    float radius = baseRadius * (1f + irregular);
                    lr.SetPosition(j, new Vector3(
                        center.x + Mathf.Cos(a) * radius * (1f + ring * 0.08f),
                        center.y + Mathf.Sin(a) * radius * (0.68f + ring * 0.06f),
                        effectZ + ring * 0.001f));
                }
            }

            for (int i = 0; i < shardCount; i++)
            {
                LineRenderer lr = shards[i];
                if (lr == null) continue;

                float angle = angleBase + (i / (float)shardCount) * Mathf.PI * 2f +
                              Mathf.Sin(seed + i * 2.3f) * 0.23f;
                float length = (0.45f + Mathf.Abs(Mathf.Sin(seed * 0.7f + i * 4.1f)) * 1.2f) * ease;
                float side = Mathf.Sin(seed + i * 3.7f) * 0.16f;
                Vector2 tangent = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 p0 = center + dir * (0.22f + ease * 0.22f);
                Vector2 p1 = center + dir * (0.30f + length * 0.55f) + tangent * side;
                Vector2 p2 = center + dir * (0.32f + length) - tangent * side * 0.35f;

                lr.SetPosition(0, new Vector3(p0.x, p0.y, effectZ + 0.01f));
                lr.SetPosition(1, new Vector3(p1.x, p1.y, effectZ + 0.01f));
                lr.SetPosition(2, new Vector3(p2.x, p2.y, effectZ + 0.01f));

                float shardWidth = Mathf.Lerp(0.12f, 0.008f, t);
                lr.startWidth = shardWidth;
                lr.endWidth = 0.006f;
                Color shardColor = (i % 4 == 0)
                    ? new Color(0.012f, 0.001f, 0.003f, fade * 0.95f)
                    : new Color(0.30f, 0.008f, 0.035f, fade * (0.48f + (i % 3) * 0.12f));
                lr.startColor = shardColor;
                lr.endColor = new Color(shardColor.r, shardColor.g, shardColor.b, 0f);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (root != null)
            Destroy(root);
        if (ownsMaterial && material != null)
            Destroy(material);
    }

    // --------------------------------------------------
    // KOÞMA SALDIRISI GÖRSELLERÝ
    // --------------------------------------------------

    private void CreateRunLaneVisual()
    {
        runLaneObject = new GameObject("Boss_RunAttackWarningLane");
        runLaneRenderer = runLaneObject.AddComponent<LineRenderer>();
        runLaneMiddleRenderer = runLaneObject.AddComponent<LineRenderer>();
        runLaneCoreRenderer = runLaneObject.AddComponent<LineRenderer>();

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader != null)
            runLaneMaterial = new Material(shader);

        ConfigureRunLaneRenderer(runLaneRenderer, 0, 0.12f);
        ConfigureRunLaneRenderer(runLaneMiddleRenderer, 1, 0.10f);
        ConfigureRunLaneRenderer(runLaneCoreRenderer, 2, 0.07f);
        runLaneObject.SetActive(false);
    }

    private void ConfigureRunLaneRenderer(LineRenderer renderer, int layer, float endWidth)
    {
        if (renderer == null)
            return;

        renderer.useWorldSpace = true;
        renderer.positionCount = 30;
        renderer.numCapVertices = 6;
        renderer.numCornerVertices = 4;
        renderer.startWidth = endWidth;
        renderer.endWidth = endWidth * 0.55f;
        renderer.alignment = LineAlignment.View;
        if (runLaneMaterial != null)
            renderer.sharedMaterial = runLaneMaterial;

        if (sr != null)
        {
            renderer.sortingLayerID = sr.sortingLayerID;
            renderer.sortingOrder = sr.sortingOrder - 4 + layer;
        }
    }

    private void SetRunLane(Vector2 start, Vector2 end)
    {
        if (runLaneRenderer == null || runLaneMiddleRenderer == null || runLaneCoreRenderer == null)
            return;

        Vector2 direction = (end - start).normalized;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        float seed = Mathf.Abs(start.x * 3.71f + start.y * 8.13f + end.x * 2.17f + end.y * 5.29f);
        const int segments = 30;

        for (int i = 0; i < segments; i++)
        {
            float t = i / (float)(segments - 1);
            Vector2 point = Vector2.Lerp(start, end, t);
            float edgeShape = 0.28f + Mathf.Sin(t * Mathf.PI) * 0.72f;
            float noise = (Mathf.PerlinNoise(seed + t * 9.4f, seed * 0.13f + 0.41f) - 0.5f) * 0.30f;
            float wave = Mathf.Sin(t * 18f + seed) * 0.075f;
            float wobble = (noise + wave) * edgeShape;

            Vector3 outerPoint = new Vector3(point.x + perpendicular.x * wobble, point.y + perpendicular.y * wobble, transform.position.z + 0.025f);
            float middleOffset = wobble * 0.52f + Mathf.Sin(t * 13f + seed * 0.7f) * 0.035f;
            Vector3 middlePoint = new Vector3(point.x + perpendicular.x * middleOffset, point.y + perpendicular.y * middleOffset, transform.position.z + 0.02f);
            float coreOffset = wobble * 0.18f;
            Vector3 corePoint = new Vector3(point.x + perpendicular.x * coreOffset, point.y + perpendicular.y * coreOffset, transform.position.z + 0.015f);

            runLaneRenderer.SetPosition(i, outerPoint);
            runLaneMiddleRenderer.SetPosition(i, middlePoint);
            runLaneCoreRenderer.SetPosition(i, corePoint);
        }

        float outerWidth = Mathf.Max(runLaneWidth * 3.2f, runWakeRadius * 1.9f);
        runLaneRenderer.startWidth = outerWidth;
        runLaneRenderer.endWidth = outerWidth * 0.74f;
        runLaneRenderer.startColor = new Color(0.012f, 0.001f, 0.004f, 0.72f);
        runLaneRenderer.endColor = new Color(0.035f, 0.002f, 0.008f, 0.56f);

        float middleWidth = Mathf.Max(runLaneWidth * 2.0f, runWakeRadius * 1.12f);
        runLaneMiddleRenderer.startWidth = middleWidth;
        runLaneMiddleRenderer.endWidth = middleWidth * 0.68f;
        runLaneMiddleRenderer.startColor = new Color(0.22f, 0.008f, 0.026f, 0.66f);
        runLaneMiddleRenderer.endColor = new Color(0.12f, 0.004f, 0.016f, 0.48f);

        float coreWidth = Mathf.Max(runLaneWidth * 0.72f, runHitRadius * 0.78f);
        runLaneCoreRenderer.startWidth = coreWidth;
        runLaneCoreRenderer.endWidth = coreWidth * 0.38f;
        runLaneCoreRenderer.startColor = new Color(0.46f, 0.025f, 0.052f, 0.82f);
        runLaneCoreRenderer.endColor = new Color(0.25f, 0.008f, 0.024f, 0.60f);

        runLaneRenderer.enabled = true;
        runLaneMiddleRenderer.enabled = true;
        runLaneCoreRenderer.enabled = true;
        runLaneObject.SetActive(true);
    }

    private void UpdateRunLanePulse(float pulse)
    {
        // Üç LineRenderer ayrý ayrý oluþturulduðu için tek birinin kontrolü yeterli deðildir.
        if (runLaneRenderer == null || runLaneMiddleRenderer == null || runLaneCoreRenderer == null)
            return;

        if (!runLaneRenderer.enabled || !runLaneMiddleRenderer.enabled || !runLaneCoreRenderer.enabled)
            return;

        float alphaPulse = Mathf.Lerp(0.72f, 1f, pulse);
        runLaneRenderer.startColor = new Color(0.012f, 0.001f, 0.004f, alphaPulse * 0.82f);
        runLaneMiddleRenderer.startColor = new Color(0.22f, 0.008f, 0.026f, alphaPulse * 0.78f);
        runLaneCoreRenderer.startColor = new Color(0.46f, 0.025f, 0.052f, alphaPulse * 0.92f);
    }

    private void HideRunLane()
    {
        if (runLaneObject != null)
            runLaneObject.SetActive(false);
    }

    private void CreateRunTrail()
    {
        runTrail = GetComponent<TrailRenderer>();
        if (runTrail == null)
            runTrail = gameObject.AddComponent<TrailRenderer>();

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        if (shader != null)
            runTrailMaterial = new Material(shader);

        if (runTrailMaterial != null)
            runTrail.sharedMaterial = runTrailMaterial;

        runTrail.time = 0.22f;
        runTrail.startWidth = 1.0f;
        runTrail.endWidth = 0.08f;
        runTrail.minVertexDistance = 0.08f;
        runTrail.numCornerVertices = 4;
        runTrail.numCapVertices = 4;
        runTrail.alignment = LineAlignment.View;
        runTrail.emitting = false;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.30f, 0.012f, 0.035f), 0f),
                new GradientColorKey(new Color(0.025f, 0.002f, 0.006f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.62f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        runTrail.colorGradient = gradient;

        if (sr != null)
        {
            runTrail.sortingLayerID = sr.sortingLayerID;
            runTrail.sortingOrder = sr.sortingOrder - 1;
        }

        runTrail.Clear();
    }

    private void PlayRunChargeDust(Vector2 position)
    {
        if (dustEffectObject == null || dustEffectAnimator == null || isDead)
            return;

        PlayDustEffectAt(new Vector3(position.x, position.y, transform.position.z));
    }

    // --------------------------------------------------
    // HEDEFLÝ NOVA UYARISI
    // --------------------------------------------------

    private void CreateNovaFanVisual()
    {
        novaFanObject = new GameObject("Boss_NovaFanWarning");
        novaFanRenderer = novaFanObject.AddComponent<LineRenderer>();
        novaFanRenderer.useWorldSpace = true;
        novaFanRenderer.loop = false;
        novaFanRenderer.positionCount = 18;
        novaFanRenderer.startWidth = 0.045f;
        novaFanRenderer.endWidth = 0.026f;
        novaFanRenderer.numCapVertices = 3;
        novaFanRenderer.numCornerVertices = 2;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            novaFanMaterial = new Material(shader);
            novaFanRenderer.sharedMaterial = novaFanMaterial;
        }

        if (sr != null)
        {
            novaFanRenderer.sortingLayerID = sr.sortingLayerID;
            novaFanRenderer.sortingOrder = sr.sortingOrder - 2;
        }

        novaFanObject.SetActive(false);
    }

    private void SetNovaFan(Vector2 direction, float spreadAngle, float length)
    {
        if (novaFanRenderer == null || novaFanObject == null)
            return;

        const int arcSegments = 15;
        Vector2 origin = rb != null ? rb.position : (Vector2)transform.position;
        float centerAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float startAngle = centerAngle - spreadAngle * 0.5f;
        float z = transform.position.z + 0.04f;

        novaFanRenderer.positionCount = arcSegments + 2;
        novaFanRenderer.SetPosition(0, new Vector3(origin.x, origin.y, z));

        for (int i = 0; i <= arcSegments; i++)
        {
            float angle = startAngle + spreadAngle * (i / (float)arcSegments);
            float angleRadians = angle * Mathf.Deg2Rad;
            float organicEdge = Mathf.Sin(angleRadians * 3.7f + 1.2f) * 0.026f
                + Mathf.Sin(angleRadians * 7.4f - 0.5f) * 0.013f;
            float edgeLength = length * (1f + organicEdge);
            Vector2 point = origin + new Vector2(
                Mathf.Cos(angleRadians),
                Mathf.Sin(angleRadians)
            ) * edgeLength;
            novaFanRenderer.SetPosition(i + 1, new Vector3(point.x, point.y, z));
        }

        novaFanRenderer.startColor = new Color(0.18f, 0.008f, 0.026f, 0.54f);
        novaFanRenderer.endColor = new Color(0.035f, 0.002f, 0.008f, 0.20f);
        novaFanObject.SetActive(true);
    }

    private void UpdateNovaFanPulse()
    {
        if (novaFanRenderer == null || !novaFanRenderer.enabled)
            return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
        novaFanRenderer.startColor = new Color(0.22f, 0.012f, 0.03f, Mathf.Lerp(0.42f, 0.60f, pulse));
        novaFanRenderer.endColor = new Color(0.035f, 0.002f, 0.008f, Mathf.Lerp(0.12f, 0.22f, pulse));
    }

    private void HideNovaFan()
    {
        if (novaFanObject != null)
            novaFanObject.SetActive(false);
    }

    // --------------------------------------------------
    // KATMANLI ALAN HÜKMÜ GÖRSELÝ
    // --------------------------------------------------

    private void CreateDominionVisual()
    {
        const int size = 256;
        dominionTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        dominionTexture.name = "FinalBoss_DominionGradient";
        dominionTexture.filterMode = FilterMode.Bilinear;
        dominionTexture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        Color core = new Color(0.035f, 0.0015f, 0.006f, 0.54f);
        Color inner = new Color(0.19f, 0.006f, 0.022f, 0.40f);
        Color middle = new Color(0.30f, 0.018f, 0.045f, 0.24f);
        Color outer = new Color(0.20f, 0.012f, 0.030f, 0.11f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f;
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                float radius = Mathf.Sqrt(nx * nx * 0.92f + ny * ny * 1.08f);
                float angle = Mathf.Atan2(ny, nx);
                float noise = Mathf.PerlinNoise((nx + 2.7f) * 4.6f, (ny + 4.1f) * 4.6f);
                float fineNoise = Mathf.PerlinNoise((nx - 1.8f) * 10.2f, (ny + 3.2f) * 10.2f);
                float broadLobes = Mathf.Sin(angle * 4f + noise * 5f) * 0.075f
                    + Mathf.Sin(angle * 7f - fineNoise * 6f) * 0.038f;
                float asymmetricPull = Mathf.Sin(angle - 0.72f) * 0.045f
                    + Mathf.Cos(angle * 2f + 0.8f) * 0.025f;
                float wobble = (noise - 0.5f) * 0.19f
                    + (fineNoise - 0.5f) * 0.075f + broadLobes + asymmetricPull;
                float d = radius + wobble;

                Color pixel = Color.clear;
                if (d < 0.24f)
                {
                    pixel = Color.Lerp(core, inner, Mathf.SmoothStep(0f, 1f, d / 0.24f));
                }
                else if (d < 0.53f)
                {
                    pixel = Color.Lerp(inner, middle, Mathf.SmoothStep(0f, 1f, (d - 0.24f) / 0.29f));
                }
                else if (d < 0.79f)
                {
                    pixel = Color.Lerp(middle, outer, Mathf.SmoothStep(0f, 1f, (d - 0.53f) / 0.26f));
                }
                else if (d < 1.13f)
                {
                    float fade = 1f - Mathf.SmoothStep(0.79f, 1.13f, d);
                    pixel = new Color(outer.r, outer.g, outer.b, outer.a * fade);
                }

                // Dýþ kenara baðlý, birbirine karýþan kan/kurum çýkýntýlarý.
                float tendrilNoise = Mathf.PerlinNoise((nx + 4.8f) * 13.5f, (ny - 1.6f) * 13.5f);
                float tendrilMask = Mathf.InverseLerp(0.66f, 0.91f, tendrilNoise)
                    * (1f - Mathf.SmoothStep(1.02f, 1.22f, d));
                if (d > 0.72f && tendrilMask > 0.08f)
                {
                    Color tendril = new Color(0.075f, 0.003f, 0.012f, 0.18f * tendrilMask);
                    pixel = Color.Lerp(pixel, tendril, tendrilMask * 0.58f);
                    pixel.a = Mathf.Max(pixel.a, tendril.a);
                }

                // Ýnce, kesintili lekeler; tam bir halka/çember oluþturmaz.
                float brokenVein = Mathf.Sin(angle * 13f + noise * 9f);
                float veinMask = (1f - Mathf.SmoothStep(0.012f, 0.065f, Mathf.Abs(d - (0.57f + brokenVein * 0.035f))))
                    * Mathf.InverseLerp(0.48f, 0.78f, fineNoise) * 0.22f;
                pixel = Color.Lerp(pixel, middle, veinMask);

                pixels[y * size + x] = pixel;
            }
        }

        dominionTexture.SetPixels(pixels);
        dominionTexture.Apply();

        dominionSprite = Sprite.Create(
            dominionTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            128f
        );
        dominionSprite.name = "FinalBoss_DominionGradientSprite";

        dominionObject = new GameObject("Boss_DominionArea");
        dominionRenderer = dominionObject.AddComponent<SpriteRenderer>();
        dominionRenderer.sprite = dominionSprite;
        dominionRenderer.color = Color.white;

        if (sr != null)
        {
            dominionRenderer.sortingLayerID = sr.sortingLayerID;
            dominionRenderer.sortingOrder = sr.sortingOrder - 4;
        }

        dominionObject.SetActive(false);
    }

    private IEnumerator DominionAttackRoutine()
    {
        isAttacking = true;
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetTrigger(TurnAttackHash);
        PlayOverlay(TurnOverlayHash);
        PlayFinalBossSound(dominionWindupSound, dominionSoundVolume);

        Vector2 center = rb != null ? rb.position : (Vector2)transform.position;
        if (dominionObject != null)
        {
            dominionObject.transform.position = new Vector3(center.x, center.y, transform.position.z + 0.06f);
            dominionObject.transform.localScale = Vector3.one * 0.12f;
            dominionRenderer.color = Color.white;
            dominionObject.SetActive(true);
        }

        float elapsed = 0f;
        float warningDuration = Mathf.Max(0.65f, dominionWarningDuration);
        while (elapsed < warningDuration && !isDead)
        {
            float progress = Mathf.Clamp01(elapsed / warningDuration);
            float eased = Mathf.SmoothStep(0.12f, 1f, progress);
            float pulse = 0.90f + Mathf.Sin(Time.time * 8f) * 0.06f;

            if (dominionObject != null)
            {
                dominionObject.transform.position = new Vector3(center.x, center.y, transform.position.z + 0.06f);
                dominionObject.transform.localScale = Vector3.one * Mathf.Max(0.12f, dominionRadius * eased * pulse);
                dominionRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.68f, 0.92f, progress));
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (isDead)
            yield break;

        if (dominionObject != null)
            dominionObject.transform.localScale = Vector3.one * dominionRadius;

        PlayFinalBossSound(dominionImpactSound, dominionSoundVolume);

        float playerDistance = player != null
            ? Vector2.Distance(player.position, center)
            : float.MaxValue;

        float damage = 0f;
        if (playerDistance <= Mathf.Max(0.2f, dominionCoreRadius))
            damage = dominionCoreDamage;
        else if (playerDistance <= Mathf.Max(dominionCoreRadius, dominionMiddleRadius))
            damage = dominionMiddleDamage;
        else if (playerDistance <= dominionRadius)
            damage = dominionOuterDamage;

        if (damage > 0f)
            ApplyDamageToPlayer(damage);

        if (impactEffectObject != null)
        {
            StartCoroutine(PlayOneShotEffect(
                impactEffectObject,
                impactEffectAnimator,
                "Boss_ImpactEffect",
                impactEffectDuration,
                new Vector3(center.x, center.y, transform.position.z)
            ));
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.13f, 0.06f);

        float fadeElapsed = 0f;
        float fadeDuration = Mathf.Max(0.15f, dominionFadeDuration);
        while (fadeElapsed < fadeDuration && !isDead)
        {
            float fade = 1f - Mathf.Clamp01(fadeElapsed / fadeDuration);
            if (dominionRenderer != null)
                dominionRenderer.color = new Color(1f, 1f, 1f, fade * 0.88f);
            fadeElapsed += Time.deltaTime;
            yield return null;
        }

        if (dominionObject != null)
            dominionObject.SetActive(false);

        if (!isDead && currentPhase == FinalBossPhase.Ruin)
            QueueFollowupAttack(FollowupAttack.Nova);

        isAttacking = false;
        attackCoroutine = null;
    }

    // --------------------------------------------------
    // MERMÝ SALDIRISI
    // --------------------------------------------------

    private ProjectilePattern GetNextProjectilePattern()
    {
        ProjectilePattern[] available;
        if (currentPhase == FinalBossPhase.Judgment)
        {
            // Ýlk aþamada okunabilir temel atýþlar ve bir spiral saldýrý.
            available = new ProjectilePattern[]
            {
                ProjectilePattern.AimedFan,
                ProjectilePattern.ScatterBurst,
                ProjectilePattern.HomingNeedles,
                ProjectilePattern.CurvedVolley,
                ProjectilePattern.SpiralSweep,
                ProjectilePattern.PredatorHunt
            };
        }
        else if (currentPhase == FinalBossPhase.Wrath)
        {
            // Ýkinci aþamada dalgalý ve hýzlanan atýþlar ile çift halka eklenir.
            available = new ProjectilePattern[]
            {
                ProjectilePattern.AimedFan,
                ProjectilePattern.ScatterBurst,
                ProjectilePattern.HomingNeedles,
                ProjectilePattern.CurvedVolley,
                ProjectilePattern.HeavyExploders,
                ProjectilePattern.EdgeCrossfire,
                ProjectilePattern.SpiralSweep,
                ProjectilePattern.SineWaveBarrage,
                ProjectilePattern.AcceleratingLances,
                ProjectilePattern.DoubleRing,
                ProjectilePattern.RapidNeedleStream,
                ProjectilePattern.ZigZagWeave,
                ProjectilePattern.PredatorHunt,
                ProjectilePattern.ColossalBloom,
                ProjectilePattern.RicochetPursuit
            };
        }
        else
        {
            // Son aþama: tüm desenler, mayýnlar ve parçalanan aðýr mermiler.
            available = new ProjectilePattern[]
            {
                ProjectilePattern.AimedFan,
                ProjectilePattern.ScatterBurst,
                ProjectilePattern.HomingNeedles,
                ProjectilePattern.CurvedVolley,
                ProjectilePattern.HeavyExploders,
                ProjectilePattern.EdgeCrossfire,
                ProjectilePattern.SpiralSweep,
                ProjectilePattern.SineWaveBarrage,
                ProjectilePattern.AcceleratingLances,
                ProjectilePattern.DoubleRing,
                ProjectilePattern.Minefield,
                ProjectilePattern.SplitFan,
                ProjectilePattern.RapidNeedleStream,
                ProjectilePattern.ZigZagWeave,
                ProjectilePattern.ColossalCore,
                ProjectilePattern.PredatorHunt,
                ProjectilePattern.ColossalBloom,
                ProjectilePattern.RicochetPursuit
            };
        }

        if (projectilePatternBag.Length != available.Length || projectilePatternIndex >= projectilePatternBag.Length)
        {
            projectilePatternBag = (ProjectilePattern[])available.Clone();
            for (int i = projectilePatternBag.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                ProjectilePattern swap = projectilePatternBag[i];
                projectilePatternBag[i] = projectilePatternBag[j];
                projectilePatternBag[j] = swap;
            }

            if (hasLastProjectilePattern && projectilePatternBag.Length > 1 &&
                projectilePatternBag[0] == lastProjectilePattern)
            {
                ProjectilePattern swap = projectilePatternBag[0];
                projectilePatternBag[0] = projectilePatternBag[1];
                projectilePatternBag[1] = swap;
            }
            projectilePatternIndex = 0;
        }

        ProjectilePattern selected = projectilePatternBag[projectilePatternIndex++];
        lastProjectilePattern = selected;
        hasLastProjectilePattern = true;
        return selected;
    }

    private Vector2 GetPredictedPlayerPosition(float multiplier = 1f)
    {
        if (player == null)
            return transform.position;

        float prediction = Mathf.Clamp(targetPredictionTime * multiplier, 0f, 0.42f);
        return (Vector2)player.position + GetPlayerVelocity() * prediction;
    }

    private float GetPhaseProjectileDamage(float multiplier = 1f)
    {
        float phaseMultiplier = currentPhase == FinalBossPhase.Ruin ? 1.22f :
            currentPhase == FinalBossPhase.Wrath ? 1.10f : 1f;
        return Mathf.Max(1f, projectileDamage * multiplier * phaseMultiplier);
    }

    private BossBulletShape GetNextProjectileShape(BossBulletShape requested, float scale)
    {
        // Dev çekirdekler ve çok küçük hýzlý iðneler kendi okunabilir siluet ailelerinde kalýr.
        if (scale >= 1.55f)
            return requested == BossBulletShape.Core || requested == BossBulletShape.Heavy
                ? requested : BossBulletShape.Core;

        if (scale <= 0.36f)
        {
            BossBulletShape[] tiny = { BossBulletShape.Needle, BossBulletShape.Fang,
                BossBulletShape.Comet, BossBulletShape.BloodDrop, BossBulletShape.Diamond };
            return tiny[Random.Range(0, tiny.Length)];
        }

        if (projectileShapeBag == null || projectileShapeBag.Length == 0 ||
            projectileShapeIndex >= projectileShapeBag.Length)
        {
            projectileShapeBag = new BossBulletShape[]
            {
                BossBulletShape.Orb, BossBulletShape.Needle, BossBulletShape.Shard,
                BossBulletShape.Heavy, BossBulletShape.Mine, BossBulletShape.Wisp,
                BossBulletShape.Crescent, BossBulletShape.Thorn, BossBulletShape.BloodDrop,
                BossBulletShape.Core, BossBulletShape.Barb, BossBulletShape.Comet,
                BossBulletShape.Diamond, BossBulletShape.Fang, BossBulletShape.Ring,
                BossBulletShape.Cross, BossBulletShape.Star, BossBulletShape.Capsule,
                BossBulletShape.SplitCrystal, BossBulletShape.Eye, BossBulletShape.Hook,
                BossBulletShape.Saw, BossBulletShape.Flame
            };
            for (int i = projectileShapeBag.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                BossBulletShape swap = projectileShapeBag[i];
                projectileShapeBag[i] = projectileShapeBag[j];
                projectileShapeBag[j] = swap;
            }
            projectileShapeIndex = 0;
        }

        BossBulletShape next = projectileShapeBag[projectileShapeIndex++];
        // Ýstenen þekil de arada korunur; ancak mermilerin çoðu farklý siluet alýr.
        return Random.value < 0.22f ? requested : next;
    }

    private BossBulletPalette GetBulletPalette(int index, int offset = 0)
    {
        int paletteIndex = (index + offset) % 5;
        if (paletteIndex < 0)
            paletteIndex += 5;
        return (BossBulletPalette)paletteIndex;
    }

    private BossBullet SpawnBossBullet(
        Vector2 spawnPosition,
        Vector2 direction,
        float speed,
        float damage,
        float scale,
        BossBulletMovement movement,
        BossBulletPalette palette,
        float turnRate = 0f,
        float trackingDuration = 0f,
        float lifeTime = 6f,
        bool splitOnEnd = false,
        int fragments = 0,
        BossBulletShape shape = BossBulletShape.Orb,
        float movementStrength = 0.36f,
        float movementFrequency = 2.2f)
    {
        if (bossBulletPrefab == null || isDead)
            return null;

        // Arena geniþ olduðundan, özellikle yavaþ/aðýr mermiler oyuncuya ulaþmadan
        // silinmesin. Orbit mermilerinin kýsa yörünge süresi korunur.
        if (movement != BossBulletMovement.Orbit)
        {
            float targetDistance = player != null
                ? Vector2.Distance(spawnPosition, player.position)
                : 0f;
            float effectiveSpeed = Mathf.Max(1.8f, speed * 0.72f);
            float requiredTravelTime = targetDistance / effectiveSpeed + 1.15f;
            lifeTime = Mathf.Clamp(Mathf.Max(lifeTime, requiredTravelTime), 3.5f, 12f);
        }

        GameObject bulletObject = Instantiate(
            bossBulletPrefab,
            new Vector3(spawnPosition.x, spawnPosition.y, transform.position.z),
            Quaternion.identity
        );

        BossBullet bulletScript = bulletObject.GetComponent<BossBullet>();
        if (bulletScript == null)
            bulletScript = bulletObject.AddComponent<BossBullet>();

        shape = GetNextProjectileShape(shape, scale);

        bulletScript.Configure(
            player,
            direction,
            speed,
            damage,
            scale,
            movement,
            palette,
            turnRate,
            trackingDuration,
            lifeTime,
            splitOnEnd,
            fragments,
            bossBulletPrefab,
            shape,
            movementStrength,
            movementFrequency
        );

        if (movement == BossBulletMovement.Ricochet)
            bulletScript.SetRicochetBounds(runArenaMin, runArenaMax, runBoundaryPadding + 0.20f);

        return bulletScript;
    }

    private IEnumerator ShootNovaRoutine()
    {
        isAttacking = true;
        // Ýlk önce boss kýsa süre durup niþan alýr; böylece uyarý ve mermi
        // çýkýþ noktasý saldýrý baþlamadan önce yer deðiþtirmez.
        isRangedAttacking = false;

        if (animator != null)
            animator.SetTrigger(ProjectileThrowHash);
        PlayOverlay(ProjectileOverlayHash);
        PlayFinalBossSound(projectileWindupSound, projectileSoundVolume);

        ProjectilePattern pattern = GetNextProjectilePattern();
        Vector2 bossPosition = rb != null ? rb.position : (Vector2)transform.position;
        Vector2 predictedTarget = GetPredictedPlayerPosition(0.75f);
        Vector2 aimDirection = (predictedTarget - bossPosition).normalized;
        if (aimDirection.sqrMagnitude < 0.001f)
            aimDirection = Vector2.right;

        float warningRadius = pattern == ProjectilePattern.DoubleRing ? 3.25f :
            pattern == ProjectilePattern.Minefield ? 2.85f :
            pattern == ProjectilePattern.EdgeCrossfire ? 2.25f :
            pattern == ProjectilePattern.ColossalBloom ? 2.55f :
            pattern == ProjectilePattern.RicochetPursuit ? 2.05f :
            pattern == ProjectilePattern.PredatorHunt ? 1.65f :
            pattern == ProjectilePattern.ColossalCore ? 1.95f :
            pattern == ProjectilePattern.HeavyExploders || pattern == ProjectilePattern.SplitFan ? 1.70f :
            pattern == ProjectilePattern.ZigZagWeave ? 1.45f : 1.15f;
        float warningMinimum = pattern == ProjectilePattern.ColossalCore ||
            pattern == ProjectilePattern.ColossalBloom ? 0.90f : 0.50f;
        float warningDuration = Mathf.Max(warningMinimum, attackWindup);
        Vector2 warningCenter = pattern == ProjectilePattern.DoubleRing
            ? bossPosition
            : predictedTarget;
        SetTelegraph(warningCenter, warningRadius, projectileIndicatorColor);

        if (pattern == ProjectilePattern.AimedFan || pattern == ProjectilePattern.ScatterBurst ||
            pattern == ProjectilePattern.CurvedVolley || pattern == ProjectilePattern.SpiralSweep ||
            pattern == ProjectilePattern.SineWaveBarrage || pattern == ProjectilePattern.AcceleratingLances ||
            pattern == ProjectilePattern.RapidNeedleStream || pattern == ProjectilePattern.ZigZagWeave ||
            pattern == ProjectilePattern.HeavyExploders || pattern == ProjectilePattern.SplitFan ||
            pattern == ProjectilePattern.ColossalCore || pattern == ProjectilePattern.HomingNeedles ||
            pattern == ProjectilePattern.PredatorHunt || pattern == ProjectilePattern.RicochetPursuit ||
            pattern == ProjectilePattern.ColossalBloom)
        {
            float spread = pattern == ProjectilePattern.AimedFan ? 126f :
                pattern == ProjectilePattern.RapidNeedleStream ? 28f :
                pattern == ProjectilePattern.ZigZagWeave ? 116f :
                pattern == ProjectilePattern.ColossalCore || pattern == ProjectilePattern.ColossalBloom ? 16f :
                pattern == ProjectilePattern.HeavyExploders ? 18f :
                pattern == ProjectilePattern.PredatorHunt ? 30f :
                pattern == ProjectilePattern.RicochetPursuit ? 42f :
                pattern == ProjectilePattern.HomingNeedles ? 42f :
                pattern == ProjectilePattern.SplitFan ? (currentPhase == FinalBossPhase.Ruin ? 40f : 26f) : 86f;
            if (currentPhase == FinalBossPhase.Ruin)
                spread += 18f;
            SetNovaFan(aimDirection, spread, Mathf.Clamp(Vector2.Distance(bossPosition, predictedTarget) + 4f, 8f, 27f));
        }

        float elapsed = 0f;
        while (elapsed < warningDuration && !isDead)
        {
            UpdateTelegraphPulse(warningRadius, 8f);
            UpdateNovaFanPulse();
            elapsed += Time.deltaTime;
            yield return null;
        }

        HideTelegraph();
        HideNovaFan();

        if (isDead)
            yield break;

        // Uyarý tamamlandý; mermiler çýktýktan sonra boss yeniden yavaþça yürüyebilir.
        isRangedAttacking = true;
        PlayFinalBossSound(projectileFireSound, projectileSoundVolume);

        switch (pattern)
        {
            case ProjectilePattern.AimedFan:
                FireAimedFan(aimDirection);
                break;

            case ProjectilePattern.ScatterBurst:
                yield return StartCoroutine(FireScatterBursts(aimDirection));
                break;

            case ProjectilePattern.HomingNeedles:
                FireHomingNeedles(predictedTarget, aimDirection);
                break;

            case ProjectilePattern.CurvedVolley:
                FireCurvedVolley(aimDirection);
                break;

            case ProjectilePattern.HeavyExploders:
                FireHeavyExploders(predictedTarget, aimDirection);
                break;

            case ProjectilePattern.EdgeCrossfire:
                FireEdgeCrossfire(predictedTarget);
                break;

            case ProjectilePattern.SpiralSweep:
                yield return StartCoroutine(FireSpiralSweep(aimDirection));
                break;

            case ProjectilePattern.SineWaveBarrage:
                FireSineWaveBarrage(aimDirection);
                break;

            case ProjectilePattern.AcceleratingLances:
                FireAcceleratingLances(aimDirection);
                break;

            case ProjectilePattern.DoubleRing:
                yield return StartCoroutine(FireDoubleRing());
                break;

            case ProjectilePattern.Minefield:
                FireMinefield(predictedTarget);
                break;

            case ProjectilePattern.SplitFan:
                FireSplitFan(aimDirection);
                break;

            case ProjectilePattern.RapidNeedleStream:
                yield return StartCoroutine(FireRapidNeedleStream(aimDirection));
                break;

            case ProjectilePattern.ZigZagWeave:
                FireZigZagWeave(aimDirection);
                break;

            case ProjectilePattern.ColossalCore:
                FireColossalCore(predictedTarget, aimDirection);
                break;

            case ProjectilePattern.PredatorHunt:
                yield return StartCoroutine(FirePredatorHunt(aimDirection));
                break;

            case ProjectilePattern.ColossalBloom:
                yield return StartCoroutine(FireColossalBloom(aimDirection));
                break;

            case ProjectilePattern.RicochetPursuit:
                FireRicochetPursuit(aimDirection);
                break;
        }

        nextAttackTime = Time.time + GetAdjustedCooldown(attackCooldown);
        isRangedAttacking = false;
        isAttacking = false;
        attackCoroutine = null;
    }

    private void FireAimedFan(Vector2 aimDirection)
    {
        int count = Mathf.Clamp(bulletCount + (currentPhase == FinalBossPhase.Ruin ? 3 : 0), 7, 15);
        float spread = novaSpreadAngle;
        if (currentPhase == FinalBossPhase.Wrath) spread += 12f;
        if (currentPhase == FinalBossPhase.Ruin) spread += 24f;

        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        float first = center - spread * 0.5f;
        float step = count > 1 ? spread / (count - 1) : 0f;
        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.22f;

        for (int i = 0; i < count; i++)
        {
            float angle = first + step * i;
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            BossBulletPalette palette = GetBulletPalette(i, 1);
            float speed = bulletSpeed * Random.Range(0.92f, 1.18f);
            float scale = Random.Range(0.66f, 0.94f);
            BossBulletShape shape = i % 4 == 0 ? BossBulletShape.Needle :
                i % 4 == 1 ? BossBulletShape.Thorn :
                i % 4 == 2 ? BossBulletShape.Shard : BossBulletShape.Comet;
            SpawnBossBullet(origin, direction, speed, GetPhaseProjectileDamage(0.92f), scale,
                BossBulletMovement.Straight, palette, 0f, 0f, 6.5f,
                false, 0, shape);
        }
    }

    private IEnumerator FireScatterBursts(Vector2 aimDirection)
    {
        int waves = currentPhase == FinalBossPhase.Ruin ? 4 : 3;
        int perWave = currentPhase == FinalBossPhase.Ruin ? 6 : 5;
        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.20f;
        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;

        for (int wave = 0; wave < waves && !isDead; wave++)
        {
            float spread = 58f + wave * 8f;
            float first = center - spread * 0.5f;
            float step = spread / Mathf.Max(1, perWave - 1);
            for (int i = 0; i < perWave; i++)
            {
                float angle = first + step * i + Random.Range(-3.0f, 3.0f);
                Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                BossBulletPalette palette = GetBulletPalette(i + wave, 2);
                BossBulletShape shape = (i + wave) % 4 == 0 ? BossBulletShape.Shard :
                    (i + wave) % 4 == 1 ? BossBulletShape.Barb :
                    (i + wave) % 4 == 2 ? BossBulletShape.BloodDrop : BossBulletShape.Crescent;
                BossBulletMovement burstMotion = wave % 4 == 0 ? BossBulletMovement.Straight :
                    wave % 4 == 1 ? BossBulletMovement.SineWave :
                    wave % 4 == 2 ? BossBulletMovement.Jitter : BossBulletMovement.Accelerating;
                SpawnBossBullet(origin, direction, bulletSpeed * Random.Range(0.78f, 1.14f),
                    GetPhaseProjectileDamage(0.74f), Random.Range(0.50f, 0.72f),
                    burstMotion, palette, 0f, 0f, 5.8f,
                    false, 0, shape, Random.Range(0.22f, 0.52f), Random.Range(1.2f, 2.8f));
            }
            if (wave < waves - 1)
                yield return new WaitForSeconds(0.15f);
        }
    }

    private void FireHomingNeedles(Vector2 predictedTarget, Vector2 aimDirection)
    {
        int count = currentPhase == FinalBossPhase.Ruin ? 5 : currentPhase == FinalBossPhase.Wrath ? 4 : 3;
        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        Vector2 perpendicular = new Vector2(-aimDirection.y, aimDirection.x);
        Vector2 origin = (Vector2)transform.position;

        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * 0.18f;
            float angle = center + (i - (count - 1) * 0.5f) * 10f;
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector2 spawn = origin + perpendicular * offset;
            BossBulletPalette palette = GetBulletPalette(i, 1);
            BossBulletShape shape = i % 3 == 0 ? BossBulletShape.Needle :
                i % 3 == 1 ? BossBulletShape.BloodDrop : BossBulletShape.Comet;
            SpawnBossBullet(spawn, direction, bulletSpeed * 1.03f, GetPhaseProjectileDamage(0.80f), 0.54f,
                BossBulletMovement.Homing, palette, 105f, 1.15f, 6.2f,
                false, 0, shape);
        }
    }

    private void FireCurvedVolley(Vector2 aimDirection)
    {
        int count = currentPhase == FinalBossPhase.Ruin ? 8 : 6;
        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        float spread = currentPhase == FinalBossPhase.Ruin ? 112f : 94f;
        Vector2 origin = (Vector2)transform.position;

        for (int i = 0; i < count; i++)
        {
            float angle = center - spread * 0.5f + spread * i / Mathf.Max(1f, count - 1f);
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            BossBulletPalette palette = GetBulletPalette(i, 0);
            BossBulletShape shape = i % 3 == 0 ? BossBulletShape.Wisp :
                i % 3 == 1 ? BossBulletShape.Crescent : BossBulletShape.BloodDrop;
            BossBulletMovement curveStyle = i % 3 == 0 ? BossBulletMovement.Curved :
                i % 3 == 1 ? BossBulletMovement.Orbit : BossBulletMovement.Boomerang;
            SpawnBossBullet(origin, direction, bulletSpeed * 0.90f, GetPhaseProjectileDamage(0.88f), 0.68f,
                curveStyle, palette, 62f + (i % 3) * 15f, 0f, 5.8f,
                false, 0, shape);
        }
    }

    private void FireHeavyExploders(Vector2 predictedTarget, Vector2 aimDirection)
    {
        Vector2 perpendicular = new Vector2(-aimDirection.y, aimDirection.x);
        Vector2 origin = (Vector2)transform.position;
        for (int i = -1; i <= 1; i += 2)
        {
            Vector2 spawn = origin + perpendicular * (0.30f * i);
            Vector2 direction = RotateDirection(aimDirection, i * 7f);
            SpawnBossBullet(spawn, direction, bulletSpeed * 0.66f, GetPhaseProjectileDamage(1.18f), 1.62f,
                BossBulletMovement.Curved, GetBulletPalette(i + 2),
                24f, 0f, 3.25f, true, 10, i < 0 ? BossBulletShape.Heavy : BossBulletShape.Core);
        }
    }

    private void FireEdgeCrossfire(Vector2 predictedTarget)
    {
        Vector2 min = runArenaMin + Vector2.one * 0.42f;
        Vector2 max = runArenaMax - Vector2.one * 0.42f;
        Vector2[] edgeSpawns = new Vector2[]
        {
            new Vector2(min.x, Mathf.Clamp(predictedTarget.y + 1.6f, min.y, max.y)),
            new Vector2(max.x, Mathf.Clamp(predictedTarget.y - 1.6f, min.y, max.y)),
            new Vector2(Mathf.Clamp(predictedTarget.x + 1.8f, min.x, max.x), max.y),
            new Vector2(Mathf.Clamp(predictedTarget.x - 1.8f, min.x, max.x), min.y)
        };

        for (int i = 0; i < edgeSpawns.Length; i++)
        {
            Vector2 spawn = edgeSpawns[i];
            if (Vector2.Distance(spawn, predictedTarget) < 4.2f)
                continue;

            Vector2 direction = (predictedTarget - spawn).normalized;
            BossBulletPalette palette = GetBulletPalette(i, 1);
            BossBulletShape shape = i % 3 == 0 ? BossBulletShape.Mine :
                i % 3 == 1 ? BossBulletShape.Needle : BossBulletShape.Thorn;
            SpawnBossBullet(spawn, direction, bulletSpeed * 1.08f, GetPhaseProjectileDamage(0.92f), 0.78f,
                i % 2 == 0 ? BossBulletMovement.Homing : BossBulletMovement.Straight,
                palette, 82f, 0.75f, 6.0f,
                false, 0, shape);
        }
    }

    private IEnumerator FireSpiralSweep(Vector2 aimDirection)
    {
        int waves = currentPhase == FinalBossPhase.Ruin ? 3 : 2;
        int count = currentPhase == FinalBossPhase.Ruin ? 8 : 6;
        float baseAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        float turnSign = Random.value < 0.5f ? -1f : 1f;
        Vector2 origin = (Vector2)transform.position;

        for (int wave = 0; wave < waves && !isDead; wave++)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = baseAngle + i * (360f / count) + wave * 19f;
                Vector2 direction = new Vector2(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    Mathf.Sin(angle * Mathf.Deg2Rad)
                );
                BossBulletPalette palette = GetBulletPalette(i + wave, 0);

                SpawnBossBullet(
                    origin, direction, bulletSpeed * 0.72f,
                    GetPhaseProjectileDamage(0.76f), 0.66f,
                    BossBulletMovement.Curved, palette,
                    turnSign * (42f + (i % 3) * 9f), 0f, 6.4f,
                    false, 0, (i + wave) % 3 == 0 ? BossBulletShape.Shard :
                        (i + wave) % 3 == 1 ? BossBulletShape.Thorn : BossBulletShape.Crescent
                );
            }

            turnSign *= -1f;
            if (wave < waves - 1)
                yield return new WaitForSeconds(0.28f);
        }
    }

    private void FireSineWaveBarrage(Vector2 aimDirection)
    {
        int count = currentPhase == FinalBossPhase.Ruin ? 8 : 6;
        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        float spread = currentPhase == FinalBossPhase.Ruin ? 78f : 66f;
        Vector2 origin = (Vector2)transform.position;

        for (int i = 0; i < count; i++)
        {
            float t = count > 1 ? (float)i / (count - 1) : 0.5f;
            float angle = center - spread * 0.5f + spread * t;
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            BossBulletPalette palette = GetBulletPalette(i, 3);

            SpawnBossBullet(
                origin, direction, bulletSpeed * 0.88f,
                GetPhaseProjectileDamage(0.82f), 0.72f,
                BossBulletMovement.SineWave, palette,
                0f, 0f, 6.1f,
                false, 0, i % 3 == 0 ? BossBulletShape.Wisp :
                    i % 3 == 1 ? BossBulletShape.Crescent : BossBulletShape.Comet,
                0.42f + (i % 3) * 0.10f,
                1.35f + (i % 2) * 0.55f
            );
        }
    }

    private void FireAcceleratingLances(Vector2 aimDirection)
    {
        int count = currentPhase == FinalBossPhase.Ruin ? 5 : 3;
        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        float spread = currentPhase == FinalBossPhase.Ruin ? 34f : 24f;
        Vector2 origin = (Vector2)transform.position;

        for (int i = 0; i < count; i++)
        {
            float t = count > 1 ? (float)i / (count - 1) : 0.5f;
            float angle = center - spread * 0.5f + spread * t;
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            BossBulletPalette palette = GetBulletPalette(i, 2);

            SpawnBossBullet(
                origin, direction, bulletSpeed * 0.52f,
                GetPhaseProjectileDamage(1.02f), 0.78f,
                BossBulletMovement.Accelerating, palette,
                0f, 0f, 5.5f,
                false, 0, i % 2 == 0 ? BossBulletShape.Needle : BossBulletShape.Comet
            );
        }
    }

    private IEnumerator FireDoubleRing()
    {
        Vector2 origin = (Vector2)transform.position;
        int firstCount = currentPhase == FinalBossPhase.Ruin ? 12 : 10;
        int secondCount = currentPhase == FinalBossPhase.Ruin ? 14 : 10;
        float offset = Random.Range(0f, 360f);

        for (int i = 0; i < firstCount; i++)
        {
            float angle = offset + i * (360f / firstCount);
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            SpawnBossBullet(
                origin, direction, bulletSpeed * 0.78f,
                GetPhaseProjectileDamage(0.72f), 0.62f,
                BossBulletMovement.Straight,
                GetBulletPalette(i, 0),
                0f, 0f, 5.8f,
                false, 0, i % 3 == 0 ? BossBulletShape.Orb :
                    i % 3 == 1 ? BossBulletShape.Core : BossBulletShape.Mine
            );
        }

        yield return new WaitForSeconds(0.42f);
        if (isDead)
            yield break;

        for (int i = 0; i < secondCount; i++)
        {
            float angle = offset + 18f + i * (360f / secondCount);
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            SpawnBossBullet(
                origin, direction, bulletSpeed * 1.02f,
                GetPhaseProjectileDamage(0.82f), 0.48f,
                BossBulletMovement.Straight,
                GetBulletPalette(i, 1),
                0f, 0f, 5.2f,
                false, 0, i % 3 == 0 ? BossBulletShape.Shard :
                    i % 3 == 1 ? BossBulletShape.Barb : BossBulletShape.Thorn
            );
        }
    }

    private void FireMinefield(Vector2 predictedTarget)
    {
        int count = currentPhase == FinalBossPhase.Ruin ? 7 : 5;
        Vector2 origin = (Vector2)transform.position;
        Vector2 min = runArenaMin + Vector2.one * 1.0f;
        Vector2 max = runArenaMax - Vector2.one * 1.0f;
        float ringRadius = currentPhase == FinalBossPhase.Ruin ? 2.7f : 2.3f;
        float rotation = Random.Range(0f, 360f);

        for (int i = 0; i < count; i++)
        {
            float angle = rotation + i * (360f / count) + Random.Range(-9f, 9f);
            Vector2 radial = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            Vector2 minePoint = predictedTarget + radial * ringRadius;
            minePoint.x = Mathf.Clamp(minePoint.x, min.x, max.x);
            minePoint.y = Mathf.Clamp(minePoint.y, min.y, max.y);

            Vector2 launch = (minePoint - origin).normalized;
            if (launch.sqrMagnitude < 0.001f)
                launch = radial;

            SpawnBossBullet(
                origin, launch, bulletSpeed * 1.08f,
                GetPhaseProjectileDamage(0.92f), 0.94f,
                BossBulletMovement.Mine,
                GetBulletPalette(i, 3),
                0f, 0f, 3.15f,
                true, 7, BossBulletShape.Mine,
                0.7f, 1.85f
            );
        }
    }

    private void FireSplitFan(Vector2 aimDirection)
    {
        Vector2 origin = (Vector2)transform.position;
        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        int count = currentPhase == FinalBossPhase.Ruin ? 5 : 3;
        float spread = currentPhase == FinalBossPhase.Ruin ? 40f : 26f;

        for (int i = 0; i < count; i++)
        {
            float t = count > 1 ? (float)i / (count - 1) : 0.5f;
            float angle = center - spread * 0.5f + spread * t;
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            SpawnBossBullet(
                origin, direction, bulletSpeed * 0.72f,
                GetPhaseProjectileDamage(0.98f), 1.08f,
                BossBulletMovement.Curved,
                GetBulletPalette(i, 4),
                (i % 2 == 0 ? 1f : -1f) * 18f,
                0f, 2.7f,
                true, 8, i % 3 == 0 ? BossBulletShape.Heavy :
                    i % 3 == 1 ? BossBulletShape.Core : BossBulletShape.Comet
            );
        }
    }

    private IEnumerator FireRapidNeedleStream(Vector2 aimDirection)
    {
        // Kýsa aralýklarla gelen, küçük ve çok hýzlý iðne kümeleri.
        int volleys = currentPhase == FinalBossPhase.Ruin ? 5 : 4;
        int perVolley = currentPhase == FinalBossPhase.Ruin ? 5 : 4;
        Vector2 origin = (Vector2)transform.position;
        Vector2 perpendicular = new Vector2(-aimDirection.y, aimDirection.x);
        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;

        for (int volley = 0; volley < volleys && !isDead; volley++)
        {
            float volleyOffset = (volley - (volleys - 1) * 0.5f) * 3.5f;
            for (int i = 0; i < perVolley; i++)
            {
                float spreadOffset = (i - (perVolley - 1) * 0.5f) * 5.5f;
                float angle = center + volleyOffset + spreadOffset;
                Vector2 direction = new Vector2(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    Mathf.Sin(angle * Mathf.Deg2Rad)
                );
                Vector2 spawn = origin + perpendicular * ((i - (perVolley - 1) * 0.5f) * 0.10f);
                SpawnBossBullet(
                    spawn, direction, bulletSpeed * Random.Range(1.38f, 1.68f),
                    GetPhaseProjectileDamage(0.56f), Random.Range(0.28f, 0.39f),
                    BossBulletMovement.Straight, GetBulletPalette(i + volley, 1),
                    0f, 0f, 4.4f, false, 0,
                    i % 2 == 0 ? BossBulletShape.Needle : BossBulletShape.Comet
                );
            }

            if (volley < volleys - 1)
                yield return new WaitForSeconds(0.16f);
        }
    }

    private void FireZigZagWeave(Vector2 aimDirection)
    {
        // Geniþ bir yelpazeye yayýlan, saða-sola kýrýlan organik mermi dizisi.
        int count = currentPhase == FinalBossPhase.Ruin ? 13 : 10;
        float center = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        float spread = currentPhase == FinalBossPhase.Ruin ? 118f : 104f;
        Vector2 origin = (Vector2)transform.position;

        for (int i = 0; i < count; i++)
        {
            float t = count > 1 ? (float)i / (count - 1) : 0.5f;
            float angle = center - spread * 0.5f + spread * t;
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            BossBulletMovement motion = i % 5 == 0 ? BossBulletMovement.ZigZag :
                i % 5 == 1 ? BossBulletMovement.Jitter :
                i % 5 == 2 ? BossBulletMovement.Drift :
                i % 5 == 3 ? BossBulletMovement.Orbit : BossBulletMovement.Curved;
            SpawnBossBullet(
                origin, direction, bulletSpeed * Random.Range(0.76f, 0.91f),
                GetPhaseProjectileDamage(0.78f), Random.Range(0.49f, 0.66f),
                motion, GetBulletPalette(i, 2),
                0f, 0f, 5.8f, false, 0,
                i % 3 == 0 ? BossBulletShape.Thorn :
                    i % 3 == 1 ? BossBulletShape.Wisp : BossBulletShape.Barb,
                Random.Range(0.56f, 0.82f), Random.Range(0.85f, 1.35f)
            );
        }
    }

    private void FireColossalCore(Vector2 predictedTarget, Vector2 aimDirection)
    {
        // Tek, çok büyük ve yavaþ çekirdek; sona ulaþtýðýnda küçük parçalara ayrýlýr.
        Vector2 origin = (Vector2)transform.position;
        Vector2 direction = (predictedTarget - origin).sqrMagnitude > 0.001f
            ? (predictedTarget - origin).normalized
            : aimDirection;

        SpawnBossBullet(
            origin, direction, bulletSpeed * 0.52f,
            GetPhaseProjectileDamage(1.48f), 2.05f,
            BossBulletMovement.Grow, BossBulletPalette.Wine,
            22f, 2.1f, 8.0f, true, 14,
            BossBulletShape.Core, 0.31f, 0.72f
        );
    }

    // --------------------------------------------------
    // OYUNCU ODAKLI MERMÝ DÝZÝLERÝ
    // --------------------------------------------------

    private IEnumerator FirePredatorHunt(Vector2 initialAimDirection)
    {
        // Dar ve hýzlý kümeler oyuncunun mevcut/tahmini konumuna kilitlenir.
        // Geniþ rastgele saçýlma yerine son anda yön deðiþtirebilen takip mermileri kullanýlýr.
        int waves = currentPhase == FinalBossPhase.Ruin ? 4 : 3;
        int perWave = currentPhase == FinalBossPhase.Ruin ? 4 : 3;
        Vector2 origin = (Vector2)transform.position;
        Vector2 perpendicular = new Vector2(-initialAimDirection.y, initialAimDirection.x);

        for (int wave = 0; wave < waves && !isDead; wave++)
        {
            Vector2 predicted = GetPredictedPlayerPosition(0.55f);
            Vector2 aim = (predicted - origin).sqrMagnitude > 0.001f
                ? (predicted - origin).normalized
                : initialAimDirection;
            float center = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

            for (int i = 0; i < perWave; i++)
            {
                float lane = i - (perWave - 1) * 0.5f;
                float angle = center + lane * (currentPhase == FinalBossPhase.Ruin ? 8.5f : 10.5f);
                Vector2 direction = new Vector2(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    Mathf.Sin(angle * Mathf.Deg2Rad)
                );
                Vector2 spawn = origin + perpendicular * lane * 0.13f;
                BossBulletMovement motion = (wave + i) % 3 == 0
                    ? BossBulletMovement.HomingWave
                    : BossBulletMovement.Homing;
                BossBulletShape shape = (wave + i) % 3 == 0
                    ? BossBulletShape.Fang
                    : (wave + i) % 3 == 1 ? BossBulletShape.Needle : BossBulletShape.BloodDrop;

                SpawnBossBullet(
                    spawn, direction, bulletSpeed * Random.Range(1.12f, 1.42f),
                    GetPhaseProjectileDamage(0.70f), Random.Range(0.56f, 0.72f),
                    motion, GetBulletPalette(i + wave, 1),
                    Random.Range(135f, 185f), Random.Range(1.15f, 1.65f), 6.4f,
                    false, 0, shape, 0.22f, Random.Range(1.8f, 2.8f)
                );
            }

            if (wave < waves - 1)
                yield return new WaitForSeconds(0.24f);
        }
    }

    private IEnumerator FireColossalBloom(Vector2 initialAimDirection)
    {
        // Ýki aðýr çekirdek aralýklý gelir: ilki büyür, ikincisi yavaþça takip eder.
        // Her biri hedefe ulaþtýðýnda veya ömrü bittiðinde parçalanýr.
        Vector2 origin = (Vector2)transform.position;

        for (int shot = 0; shot < 2 && !isDead; shot++)
        {
            Vector2 predicted = GetPredictedPlayerPosition(shot == 0 ? 0.70f : 0.42f);
            Vector2 aim = (predicted - origin).sqrMagnitude > 0.001f
                ? (predicted - origin).normalized
                : initialAimDirection;
            float angleOffset = shot == 0 ? -5.5f : 5.5f;
            Vector2 direction = RotateDirection(aim, angleOffset).normalized;

            SpawnBossBullet(
                origin, direction, bulletSpeed * (shot == 0 ? 0.60f : 0.54f),
                GetPhaseProjectileDamage(shot == 0 ? 1.30f : 1.38f),
                shot == 0 ? 2.05f : 2.28f,
                shot == 0 ? BossBulletMovement.Grow : BossBulletMovement.SlowHeavy,
                shot == 0 ? BossBulletPalette.Wine : BossBulletPalette.Obsidian,
                shot == 0 ? 26f : 18f, 2.3f, 8.5f,
                true, shot == 0 ? 12 : 14,
                shot == 0 ? BossBulletShape.Core : BossBulletShape.Heavy,
                0.18f, 0.72f
            );

            if (shot == 0)
                yield return new WaitForSeconds(0.38f);
        }
    }

    private void FireRicochetPursuit(Vector2 initialAimDirection)
    {
        // Mermiler oyuncuya dönük çýkar, arena kenarlarýndan sekip rotasýný deðiþtirir
        // ve son sekmeden sonra küçük parçalara ayrýlýr.
        int count = currentPhase == FinalBossPhase.Ruin ? 4 : 3;
        Vector2 origin = (Vector2)transform.position;
        float center = Mathf.Atan2(initialAimDirection.y, initialAimDirection.x) * Mathf.Rad2Deg;

        for (int i = 0; i < count; i++)
        {
            float lane = i - (count - 1) * 0.5f;
            float angle = center + lane * 13f;
            Vector2 direction = new Vector2(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                Mathf.Sin(angle * Mathf.Deg2Rad)
            );
            BossBulletShape shape = i % 3 == 0 ? BossBulletShape.Saw :
                i % 3 == 1 ? BossBulletShape.Hook : BossBulletShape.SplitCrystal;

            SpawnBossBullet(
                origin, direction, bulletSpeed * Random.Range(0.88f, 1.04f),
                GetPhaseProjectileDamage(0.76f), Random.Range(0.78f, 0.94f),
                BossBulletMovement.Ricochet, GetBulletPalette(i, 2),
                0f, 0f, 7.2f, true, 8, shape, 0.24f, 1.6f
            );
        }
    }

    // --------------------------------------------------
    // ZIPLAMA SALDIRISI
    // --------------------------------------------------

    private IEnumerator JumpAttackRoutine()
    {
        isAttacking = true;
        isJumping = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        Vector2 startPosition = rb != null
            ? rb.position
            : (Vector2)transform.position;

        Vector2 trackedTarget = ClampJumpTarget(player.position, startPosition);

        SetTelegraph(trackedTarget, jumpLandingRadius, jumpIndicatorColor);
        PlayDustEffectAt(startPosition);
        PlayFinalBossSound(jumpWindupSound, jumpSoundVolume);

        if (animator != null)
        {
            animator.SetFloat(SpeedHash, 0f);
            animator.SetTrigger(JumpAttackHash);
        }

        PlayOverlay(JumpOverlayHash);

        float windupElapsed = 0f;
        while (windupElapsed < jumpWindup && !isDead)
        {
            if (player != null)
            {
                trackedTarget = ClampJumpTarget(player.position, startPosition);
                SetTelegraph(trackedTarget, jumpLandingRadius, jumpIndicatorColor);
                UpdateTelegraphPulse(jumpLandingRadius, 6f);
            }

            windupElapsed += Time.deltaTime;
            yield return null;
        }

        if (isDead)
            yield break;

        float distance = Vector2.Distance(startPosition, trackedTarget);
        float distanceDuration = distance / Mathf.Max(0.1f, jumpSpeed);
        float flightDuration = Mathf.Max(
            0.55f,
            Mathf.Min(jumpTravelDuration, distanceDuration)
        );

        float effectiveJumpTracking = Mathf.Min(
            jumpTargetTrackingPercent,
            currentPhase == FinalBossPhase.Ruin ? 0.52f : 0.60f
        );

        float trackingDuration = Mathf.Clamp(
            flightDuration * effectiveJumpTracking,
            0.2f,
            flightDuration - 0.12f
        );

        bool colliderWasEnabled = col != null && col.enabled;
        float originalGravity = rb != null ? rb.gravityScale : 0f;

        if (col != null)
            col.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
        }

        isJumping = true;

        if (sr != null)
            sr.sortingOrder = originalSortingOrder + 3;

        if (shadowObject != null)
            shadowObject.SetActive(true);

        Vector2 groundPosition = startPosition;
        Vector2 landingStart = startPosition;
        Vector2 lockedTarget = trackedTarget;
        bool targetLocked = false;
        float elapsed = 0f;

        while (elapsed < flightDuration && !isDead)
        {
            float progress = Mathf.Clamp01(elapsed / flightDuration);

            if (!targetLocked && elapsed < trackingDuration)
            {
                if (player != null)
                    trackedTarget = ClampJumpTarget(player.position, startPosition);

                float movementProgress = Mathf.SmoothStep(
                    0f, 1f, elapsed / trackingDuration
                );

                groundPosition = Vector2.Lerp(
                    startPosition,
                    trackedTarget,
                    movementProgress
                );

                SetTelegraph(trackedTarget, jumpLandingRadius, jumpIndicatorColor);
            }
            else
            {
                if (!targetLocked)
                {
                    targetLocked = true;
                    lockedTarget = player != null
                        ? ClampJumpTarget(player.position, startPosition)
                        : trackedTarget;
                    landingStart = groundPosition;
                }

                float landingDuration = Mathf.Max(
                    0.01f,
                    flightDuration - trackingDuration
                );

                float landingProgress = Mathf.Clamp01(
                    (elapsed - trackingDuration) / landingDuration
                );
                landingProgress = Mathf.SmoothStep(0f, 1f, landingProgress);

                groundPosition = Vector2.Lerp(
                    landingStart,
                    lockedTarget,
                    landingProgress
                );

                SetTelegraph(lockedTarget, jumpLandingRadius, jumpIndicatorColor);
            }

            float jumpArc = Mathf.Sin(progress * Mathf.PI) * jumpVisualHeight;
            Vector2 visualPosition = groundPosition + Vector2.up * jumpArc;

            if (rb != null)
                rb.MovePosition(visualPosition);
            else
                transform.position = visualPosition;

            float scaleAmount = Mathf.Sin(progress * Mathf.PI);
            transform.localScale = Vector3.Lerp(
                originalBossScale,
                originalBossScale * jumpLiftScale,
                scaleAmount
            );

            UpdateJumpShadow(groundPosition);
            UpdateTelegraphPulse(jumpLandingRadius, 6f);

            yield return new WaitForFixedUpdate();
            elapsed += Time.fixedDeltaTime;
        }

        if (isDead)
            yield break;

        if (!targetLocked)
        {
            lockedTarget = player != null
                ? ClampJumpTarget(player.position, startPosition)
                : trackedTarget;
        }

        if (rb != null)
        {
            rb.MovePosition(lockedTarget);
            rb.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = originalGravity;
        }
        else
        {
            transform.position = lockedTarget;
        }

        transform.localScale = originalBossScale;
        isJumping = false;

        if (sr != null)
            sr.sortingOrder = originalSortingOrder;

        if (col != null)
            col.enabled = colliderWasEnabled;

        if (shadowObject != null)
            shadowObject.SetActive(false);

        HideTelegraph();
        PlayDustEffectAt(lockedTarget);
        PlayFinalBossSound(jumpLandingSound, jumpSoundVolume);

        if (impactEffectObject != null)
        {
            StartCoroutine(PlayOneShotEffect(
                impactEffectObject,
                impactEffectAnimator,
                "Boss_ImpactEffect",
                impactEffectDuration,
                new Vector3(lockedTarget.x, lockedTarget.y, transform.position.z)
            ));
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.09f, 0.045f);

        if (player != null)
        {
            float playerDistance = Vector2.Distance(player.position, lockedTarget);
            if (playerDistance <= jumpLandingRadius)
                ApplyDamageToPlayer(jumpLandingDamage);
        }

        yield return new WaitForSeconds(jumpLandingRecovery);

        if (!isDead && currentPhase == FinalBossPhase.Ruin)
            QueueFollowupAttack(FollowupAttack.Spike);

        isAttacking = false;
        attackCoroutine = null;
    }

    private Vector2 ClampJumpTarget(Vector2 desiredPosition, Vector2 origin)
    {
        Vector2 difference = desiredPosition - origin;

        if (difference.magnitude > jumpMaxDistance)
            difference = difference.normalized * jumpMaxDistance;

        return origin + difference;
    }

    // --------------------------------------------------
    // DÖNÜÞ SALDIRISI
    // --------------------------------------------------

    private IEnumerator TurnAttackRoutine()
    {
        isAttacking = true;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetTrigger(TurnAttackHash);

        PlayOverlay(TurnOverlayHash);
        PlayFinalBossSound(turnWindupSound, meleeSoundVolume);

        Vector2 attackCenter = rb != null
            ? rb.position
            : (Vector2)transform.position;

        SetTelegraph(attackCenter, turnAttackRange, turnIndicatorColor);

        float elapsed = 0f;
        while (elapsed < turnAttackWindup && !isDead)
        {
            UpdateTelegraphPulse(turnAttackRange, 5f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        HideTelegraph();
        if (isDead)
            yield break;

        if (player != null)
        {
            float distance = Vector2.Distance(attackCenter, player.position);
            if (distance <= turnAttackRange)
                ApplyDamageToPlayer(turnAttackDamage);
        }

        PlaySlashEffect();

        float remainingDuration = Mathf.Max(
            0f,
            turnAttackDuration - turnAttackWindup
        );
        yield return new WaitForSeconds(remainingDuration);

        isAttacking = false;
        attackCoroutine = null;
    }

    // --------------------------------------------------
    // DÝKEN SALDIRISI
    // --------------------------------------------------

    private IEnumerator SpikeAttackRoutine()
    {
        isAttacking = true;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetTrigger(SpikeSummonHash);

        PlayOverlay(SpikeOverlayHash);
        PlayFinalBossSound(spikeWindupSound, spikeSoundVolume);

        Vector2 targetPosition = player.position;
        bool targetLocked = false;
        float elapsed = 0f;
        float effectiveSpikeTracking = Mathf.Clamp(
            spikeTargetTrackingPercent,
            0.35f,
            currentPhase == FinalBossPhase.Ruin ? 0.48f : 0.55f
        );
        float lockTime = spikeWindup * effectiveSpikeTracking;

        while (elapsed < spikeWindup && !isDead)
        {
            if (!targetLocked && elapsed < lockTime)
            {
                if (player != null)
                    targetPosition = player.position;
            }
            else
            {
                targetLocked = true;
            }

            SetTelegraph(targetPosition, spikeAttackRadius, spikeIndicatorColor);
            UpdateTelegraphPulse(spikeAttackRadius, 6f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (isDead)
            yield break;

        if (!targetLocked && player != null)
            targetPosition = player.position;

        HideTelegraph();
        PlayFinalBossSound(spikeBurstSound, spikeSoundVolume);

        if (spikeEffectObject != null)
        {
            StartCoroutine(PlayOneShotEffect(
                spikeEffectObject,
                spikeEffectAnimator,
                "Boss_SpikeEffect",
                spikeEffectDuration,
                new Vector3(targetPosition.x, targetPosition.y, transform.position.z)
            ));
        }

        if (player != null)
        {
            float distance = Vector2.Distance(player.position, targetPosition);
            if (distance <= spikeAttackRadius)
                ApplyDamageToPlayer(spikeAttackDamage);
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.07f, 0.035f);

        yield return new WaitForSeconds(spikeEffectDuration);

        // Ýkinci aþamada dikenlerin kilitlediði alan oyuncuyu konum deðiþtirir;
        // ardýndan gelen nova bu hareketi sýnar. Son aþamada jump -> spike zinciri
        // kullanýldýðý için burada ikinci bir takip saldýrýsý eklenmez.
        if (!isDead && currentPhase == FinalBossPhase.Wrath)
            QueueFollowupAttack(FollowupAttack.Nova);

        isAttacking = false;
        attackCoroutine = null;
    }

    // --------------------------------------------------
    // ORTAK HASAR UYGULAMA
    // --------------------------------------------------

    private void ApplyDamageToPlayer(float damage)
    {
        if (player == null || isDead)
            return;

        PlayerMovement playerScript = player.GetComponent<PlayerMovement>();
        if (playerScript == null)
            playerScript = player.GetComponentInParent<PlayerMovement>();

        if (playerScript != null)
            playerScript.TakeDamage(Mathf.RoundToInt(damage));
    }

    // --------------------------------------------------
    // SALDIRI ALANI GÖRSELÝ
    // --------------------------------------------------

    private void CreateAttackTelegraph()
    {
        telegraphObject = new GameObject("Boss_AttackTelegraph");
        telegraphRenderer = telegraphObject.AddComponent<SpriteRenderer>();

        const int size = 160;
        telegraphTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        telegraphTexture.filterMode = FilterMode.Bilinear;
        telegraphTexture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f;
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                float radius = Mathf.Sqrt(nx * nx * 0.94f + ny * ny * 1.06f);
                float angle = Mathf.Atan2(ny, nx);

                float warpA = Mathf.PerlinNoise((nx + 3.7f) * 4.4f, (ny - 2.1f) * 4.4f);
                float warpB = Mathf.PerlinNoise((nx - 1.4f) * 9.2f, (ny + 4.3f) * 9.2f);
                float broadLobes = Mathf.Sin(angle * 5f + warpA * 5.5f) * 0.075f
                    + Mathf.Sin(angle * 9f - warpB * 4f) * 0.032f;
                float asymmetry = Mathf.Sin(angle - 0.9f) * 0.04f + Mathf.Cos(angle * 2f) * 0.022f;
                float d = radius + (warpA - 0.5f) * 0.19f
                    + (warpB - 0.5f) * 0.075f + broadLobes + asymmetry;

                float core = 1f - Mathf.SmoothStep(0.08f, 0.34f, d);
                float inner = 1f - Mathf.SmoothStep(0.22f, 0.57f, d);
                float middle = 1f - Mathf.SmoothStep(0.43f, 0.84f, d);
                float outer = 1f - Mathf.SmoothStep(0.70f, 1.15f, d);
                float fleck = Mathf.PerlinNoise((nx + 1.2f) * 14f, (ny - 2.6f) * 14f);
                float tendril = Mathf.PerlinNoise((nx - 2.3f) * 18f, (ny + 3.1f) * 18f);
                float fleckAlpha = (fleck > 0.68f && d > 0.62f)
                    ? Mathf.InverseLerp(0.68f, 0.94f, fleck) * 0.16f : 0f;
                float tendrilAlpha = (d > 0.72f && tendril > 0.70f)
                    ? Mathf.InverseLerp(0.70f, 0.94f, tendril) * 0.13f : 0f;

                // Merkez okunur ama zemini kapatmaz; opaklýk dýþa doðru katmanlý azalýr.
                float alpha = Mathf.Max(core * 0.38f, inner * 0.26f);
                alpha = Mathf.Max(alpha, middle * 0.18f);
                alpha = Mathf.Max(alpha, outer * 0.09f);
                alpha = Mathf.Max(alpha, fleckAlpha);
                alpha = Mathf.Max(alpha, tendrilAlpha);

                // Kaçýþ alaný tek parça sis gibi görünmesin: dýþ çember net,
                // iç çember ise kesik ve organik bir ikinci sýnýr oluþturur.
                float outerRing = 1f - Mathf.SmoothStep(0.010f, 0.052f, Mathf.Abs(d - 0.91f));
                float innerRing = 1f - Mathf.SmoothStep(0.012f, 0.042f, Mathf.Abs(d - 0.70f));
                float angleTicks = 1f - Mathf.SmoothStep(0.035f, 0.15f, Mathf.Abs(Mathf.Sin(angle * 8f)));
                float tickBand = Mathf.Clamp01(innerRing * angleTicks);
                alpha = Mathf.Max(alpha, outerRing * 0.94f);
                alpha = Mathf.Max(alpha, innerRing * 0.34f);
                alpha = Mathf.Max(alpha, tickBand * 0.56f);
                alpha *= 1f - Mathf.SmoothStep(1.08f, 1.24f, radius);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }
        }

        telegraphTexture.SetPixels(pixels);
        telegraphTexture.Apply();
        telegraphSprite = Sprite.Create(
            telegraphTexture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            80f
        );
        telegraphRenderer.sprite = telegraphSprite;

        if (sr != null)
        {
            telegraphRenderer.sortingLayerID = sr.sortingLayerID;
            telegraphRenderer.sortingOrder = sr.sortingOrder - 3;
        }

        telegraphObject.SetActive(false);
    }

    private void SetTelegraph(Vector2 position, float radius, Color color)
    {
        if (telegraphObject == null || telegraphRenderer == null)
            return;

        telegraphObject.transform.position = new Vector3(
            position.x,
            position.y,
            transform.position.z + 0.05f
        );

        telegraphObject.transform.localScale =
            Vector3.one * Mathf.Max(0.1f, radius);

        telegraphBaseColor = new Color(
            Mathf.Clamp01(color.r * 1.55f + 0.10f),
            Mathf.Clamp01(color.g * 1.28f + 0.008f),
            Mathf.Clamp01(color.b * 1.32f + 0.018f),
            1f
        );
        telegraphRenderer.color = telegraphBaseColor;

        if (!telegraphObject.activeSelf)
            telegraphObject.SetActive(true);
    }

    private void UpdateTelegraphPulse(float radius, float pulseSpeed)
    {
        if (telegraphObject == null || !telegraphObject.activeSelf)
            return;

        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
        float pulse = 1f + (wave - 0.5f) * 0.075f;
        telegraphObject.transform.localScale = Vector3.one * radius * pulse;
        telegraphRenderer.color = new Color(
            Mathf.Clamp01(telegraphBaseColor.r * (0.90f + wave * 0.18f)),
            Mathf.Clamp01(telegraphBaseColor.g * (0.90f + wave * 0.18f)),
            Mathf.Clamp01(telegraphBaseColor.b * (0.90f + wave * 0.18f)),
            Mathf.Lerp(0.82f, 1f, wave)
        );
    }

    private void HideTelegraph()
    {
        if (telegraphObject != null)
            telegraphObject.SetActive(false);
    }

    // --------------------------------------------------
    // ZIPLAMA GÖLGESÝ
    // --------------------------------------------------

    private void CreateJumpShadow()
    {
        shadowObject = new GameObject("Boss_JumpShadow");
        shadowRenderer = shadowObject.AddComponent<SpriteRenderer>();

        shadowTexture = new Texture2D(
            128,
            128,
            TextureFormat.RGBA32,
            false
        );

        shadowTexture.filterMode = FilterMode.Bilinear;
        shadowTexture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[128 * 128];

        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float dx = (x - 63.5f) / 64f;
                float dy = (y - 63.5f) / 64f;
                float ellipseDistance = Mathf.Sqrt(dx * dx + (dy * dy) / 0.10f);
                float alpha = 0f;

                if (ellipseDistance < 1f)
                {
                    alpha = Mathf.Lerp(
                        0.42f,
                        0f,
                        Mathf.SmoothStep(0.55f, 1f, ellipseDistance)
                    );
                }

                pixels[y * 128 + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        shadowTexture.SetPixels(pixels);
        shadowTexture.Apply();

        shadowSprite = Sprite.Create(
            shadowTexture,
            new Rect(0, 0, 128, 128),
            new Vector2(0.5f, 0.5f),
            64f
        );

        shadowRenderer.sprite = shadowSprite;
        shadowRenderer.color = new Color(0f, 0f, 0f, 0.7f);

        if (sr != null)
        {
            shadowRenderer.sortingLayerID = sr.sortingLayerID;
            shadowRenderer.sortingOrder = sr.sortingOrder - 1;

            Vector2 bossSize = sr.bounds.size;
            shadowObject.transform.localScale = new Vector3(
                bossSize.x * 0.55f / 2f,
                bossSize.y * 0.14f / 2f,
                1f
            );
        }

        shadowObject.SetActive(false);
    }

    private void UpdateJumpShadow(Vector2 groundPosition)
    {
        if (shadowObject == null)
            return;

        shadowObject.transform.position = new Vector3(
            groundPosition.x,
            groundPosition.y - 0.1f,
            transform.position.z + 0.03f
        );
    }

    // --------------------------------------------------
    // EFEKT OYNATICILARI
    // --------------------------------------------------

    private IEnumerator PlayOneShotEffect(
        GameObject effectObject,
        Animator effectAnimator,
        string clipName,
        float fallbackDuration,
        Vector3? worldPosition = null)
    {
        if (isDead || effectObject == null || effectAnimator == null)
            yield break;

        Transform effectTransform = effectObject.transform;
        Vector3 originalLocalPosition = effectTransform.localPosition;
        Quaternion originalLocalRotation = effectTransform.localRotation;
        Vector3 originalLocalScale = effectTransform.localScale;

        if (worldPosition.HasValue)
            effectTransform.position = worldPosition.Value;

        effectObject.SetActive(true);
        effectAnimator.Play(clipName, 0, 0f);
        effectAnimator.Update(0f);

        float duration = GetClipLength(
            effectAnimator,
            clipName,
            fallbackDuration
        );

        yield return new WaitForSeconds(duration);

        if (effectObject != null)
        {
            effectObject.SetActive(false);
            if (worldPosition.HasValue)
            {
                effectTransform.localPosition = originalLocalPosition;
                effectTransform.localRotation = originalLocalRotation;
                effectTransform.localScale = originalLocalScale;
            }
        }
    }

    private void RestoreSlashEffectTransform()
    {
        if (!slashEffectTransformCached || slashEffectObject == null)
            return;

        Transform t = slashEffectObject.transform;
        t.SetParent(slashEffectOriginalParent, false);
        t.localPosition = slashEffectOriginalLocalPosition;
        t.localRotation = slashEffectOriginalLocalRotation;
        t.localScale = slashEffectOriginalLocalScale;
    }

    private void RestoreDustEffectTransform()
    {
        if (!dustEffectTransformCached || dustEffectObject == null)
            return;

        Transform t = dustEffectObject.transform;
        t.SetParent(dustEffectOriginalParent, false);
        t.localPosition = dustEffectOriginalLocalPosition;
        t.localRotation = dustEffectOriginalLocalRotation;
        t.localScale = dustEffectOriginalLocalScale;
    }

    // --------------------------------------------------
    // SLASH EFEKTÝ
    // --------------------------------------------------

    private void PlaySlashEffect()
    {
        if (isDead || slashEffectObject == null || slashEffectAnimator == null)
            return;

        if (slashEffectCoroutine != null)
        {
            StopCoroutine(slashEffectCoroutine);
            RestoreSlashEffectTransform();
        }

        Vector2 attackDirection = player != null
            ? (Vector2)player.position - (Vector2)transform.position
            : (sr != null && sr.flipX ? Vector2.left : Vector2.right);
        if (attackDirection.sqrMagnitude < 0.001f)
            attackDirection = sr != null && sr.flipX ? Vector2.left : Vector2.right;

        slashEffectCoroutine = StartCoroutine(SlashEffectRoutine(attackDirection.normalized));
    }

    private IEnumerator SlashEffectRoutine(Vector2 attackDirection)
    {
        Transform effectTransform = slashEffectObject.transform;
        RestoreSlashEffectTransform();

        float forwardOffset = Mathf.Clamp(slashForwardOffset, 0.15f, 1.25f);
        float verticalOffset = Mathf.Clamp(slashHeightOffset, -0.25f, 0.25f);
        Vector2 effectPosition = (Vector2)transform.position +
            attackDirection * forwardOffset + Vector2.up * verticalOffset;

        effectTransform.position = new Vector3(effectPosition.x, effectPosition.y, transform.position.z - 0.02f);
        float angle = Mathf.Atan2(attackDirection.y, attackDirection.x) * Mathf.Rad2Deg;
        effectTransform.rotation = Quaternion.Euler(0f, 0f, angle);
        slashEffectObject.SetActive(true);
        slashEffectAnimator.Play("Boss_SlashEffect", 0, 0f);
        slashEffectAnimator.Update(0f);

        PlayFinalBossSound(turnSlashSound, meleeSoundVolume);

        float duration = GetClipLength(
            slashEffectAnimator,
            "Boss_SlashEffect",
            slashEffectDuration
        );

        yield return new WaitForSeconds(duration);

        if (slashEffectObject != null)
        {
            slashEffectObject.SetActive(false);
            RestoreSlashEffectTransform();
        }

        slashEffectCoroutine = null;
    }

    // --------------------------------------------------
    // DUST EFEKTÝ
    // --------------------------------------------------

    private void PlayDustEffect()
    {
        PlayDustEffectAt(transform.position);
    }

    private void PlayDustEffectAt(Vector3 worldPosition)
    {
        if (isDead || dustEffectObject == null || dustEffectAnimator == null)
            return;

        if (dustEffectCoroutine != null)
        {
            StopCoroutine(dustEffectCoroutine);
            RestoreDustEffectTransform();
        }

        dustEffectCoroutine = StartCoroutine(DustEffectRoutine(worldPosition));
    }

    private IEnumerator DustEffectRoutine(Vector3 worldPosition)
    {
        Transform effectTransform = dustEffectObject.transform;
        RestoreDustEffectTransform();
        effectTransform.position = new Vector3(worldPosition.x, worldPosition.y, transform.position.z - 0.015f);
        effectTransform.rotation = Quaternion.identity;
        dustEffectObject.SetActive(true);

        dustEffectAnimator.Play("Boss_DustEffect", 0, 0f);
        dustEffectAnimator.Update(0f);

        float duration = GetClipLength(
            dustEffectAnimator,
            "Boss_DustEffect",
            0.5f
        );

        yield return new WaitForSeconds(duration);

        if (dustEffectObject != null)
        {
            dustEffectObject.SetActive(false);
            RestoreDustEffectTransform();
        }

        dustEffectCoroutine = null;
    }

    // --------------------------------------------------
    // HASAR ALMA
    // --------------------------------------------------

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, Vector2.zero);
    }

    public void TakeDamage(float amount, Vector2 knockbackDir)
    {
        if (isDead)
            return;

        health -= amount;
        health = Mathf.Max(0f, health);

        if (bossHealthFill != null)
            bossHealthFill.fillAmount = Mathf.Clamp01(health / maxHealth);

        if (Time.time >= nextDamageSoundTime)
        {
            PlayFinalBossSound(damageSound, damageSoundVolume);
            nextDamageSoundTime = Time.time + Mathf.Max(0.04f, damageSoundRepeatInterval);
        }

        if (hasarYazisiPrefab != null)
        {
            Vector3 position = transform.position + new Vector3(0f, -1.8f, 0f);
            GameObject textObject = Instantiate(
                hasarYazisiPrefab,
                position,
                Quaternion.identity
            );

            FloatingText ft = textObject.GetComponent<FloatingText>();
            if (ft != null)
                ft.Kurulum((int)amount);
        }

        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                transform.position,
                Quaternion.identity
            );
        }

        StartCoroutine(FlashRed());
        CheckEnrage();

        if (health <= 0f)
            Die();
    }

    private IEnumerator FlashRed()
    {
        if (sr == null)
            yield break;

        sr.color = new Color(1f, 0.22f, 0.22f, 1f);
        yield return new WaitForSeconds(0.1f);

        if (sr != null && !isDead && !isRunning && !isAttacking)
            sr.color = Color.white;
    }

    // --------------------------------------------------
    // TEMAS HASARI
    // --------------------------------------------------

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (isDead || isRunning || isJumping || isAttacking)
            return;

        if (collision.gameObject.CompareTag("Player") &&
            Time.time >= nextContactTime)
        {
            nextContactTime = Time.time + contactCooldown;

            PlayerMovement playerScript =
                collision.gameObject.GetComponent<PlayerMovement>();

            if (playerScript == null)
                playerScript = collision.gameObject.GetComponentInParent<PlayerMovement>();

            if (playerScript != null)
            {
                if (animator != null)
                {
                    animator.SetTrigger(ClawAttackHash);
                    PlaySlashEffect();
                }

                playerScript.TakeDamage((int)contactDamage);
            }
        }
    }

    // --------------------------------------------------
    // ÖLÜM
    // --------------------------------------------------

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        isAttacking = false;
        isJumping = false;
        isRunning = false;
        isRangedAttacking = false;
        pendingFollowupAttack = FollowupAttack.None;

        PlayFinalBossSound(deathSound, deathSoundVolume);

        StopAllCoroutines();

        attackCoroutine = null;
        slashEffectCoroutine = null;
        dustEffectCoroutine = null;

        EndRunPlayerCollisionIgnore();
        HideTelegraph();
        HideRunLane();
        HideNovaFan();

        if (dominionObject != null)
            dominionObject.SetActive(false);

        if (runTrail != null)
        {
            runTrail.emitting = false;
            runTrail.Clear();
        }

        if (shadowObject != null)
            shadowObject.SetActive(false);

        if (slashEffectObject != null)
        {
            slashEffectObject.SetActive(false);
            RestoreSlashEffectTransform();
        }

        if (dustEffectObject != null)
        {
            dustEffectObject.SetActive(false);
            RestoreDustEffectTransform();
        }

        if (impactEffectObject != null)
            impactEffectObject.SetActive(false);

        if (spikeEffectObject != null)
            spikeEffectObject.SetActive(false);

        if (auraEffectObject != null)
            auraEffectObject.SetActive(false);

        if (bossOverlayObject != null)
            bossOverlayObject.SetActive(false);

        if (bossBarPanel != null)
            bossBarPanel.SetActive(false);

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Static;
        }

        if (col != null)
            col.enabled = false;

        if (sr != null)
        {
            sr.color = Color.white;
            sr.sortingOrder = originalSortingOrder;
        }

        transform.localScale = originalBossScale;

        if (animator != null)
        {
            animator.ResetTrigger(ProjectileThrowHash);
            animator.ResetTrigger(ClawAttackHash);
            animator.ResetTrigger(JumpAttackHash);
            animator.ResetTrigger(TurnAttackHash);
            animator.ResetTrigger(SpikeSummonHash);
            animator.ResetTrigger(EnrageHash);
            animator.SetFloat(SpeedHash, 0f);
            animator.SetTrigger(DeathHash);
        }

        WaveManager wm = FindFirstObjectByType<WaveManager>();
        if (wm != null)
            wm.EnemyDied();

        if (GameManager.Instance != null)
            GameManager.Instance.AddKill();

        if (player != null)
        {
            PlayerMovement playerScript = player.GetComponent<PlayerMovement>();
            if (playerScript != null)
                playerScript.AddGold(dropGold);
        }

        if (kanBirikintisiPrefablari != null && kanBirikintisiPrefablari.Length > 0)
        {
            for (int i = 0; i < 3; i++)
            {
                int index = Random.Range(0, kanBirikintisiPrefablari.Length);
                if (kanBirikintisiPrefablari[index] != null)
                {
                    Vector3 offset = (Vector3)Random.insideUnitCircle * 0.7f;
                    Instantiate(
                        kanBirikintisiPrefablari[index],
                        transform.position + offset,
                        Quaternion.identity
                    );
                }
            }
        }

        if (xpKristaliPrefab != null)
        {
            for (int i = 0; i < dropXpCount; i++)
            {
                Vector3 offset = (Vector3)Random.insideUnitCircle * 0.8f;
                Instantiate(
                    xpKristaliPrefab,
                    transform.position + offset,
                    Quaternion.identity
                );
            }
        }

        this.enabled = false;
        Destroy(gameObject, deathAnimationDuration);
    }

    // --------------------------------------------------
    // TEMÝZLÝK
    // --------------------------------------------------

    private void OnDestroy()
    {
        EndRunPlayerCollisionIgnore();

        if (telegraphObject != null)
            Destroy(telegraphObject);

        if (shadowObject != null)
            Destroy(shadowObject);

        if (runLaneObject != null)
            Destroy(runLaneObject);

        if (proximityAuraRoot != null)
            Destroy(proximityAuraRoot);

        if (proximityAuraMaterial != null)
            Destroy(proximityAuraMaterial);

        if (novaFanObject != null)
            Destroy(novaFanObject);

        if (dominionObject != null)
            Destroy(dominionObject);

        if (dominionSprite != null)
            Destroy(dominionSprite);

        if (dominionTexture != null)
            Destroy(dominionTexture);

        if (telegraphSprite != null)
            Destroy(telegraphSprite);

        if (shadowSprite != null)
            Destroy(shadowSprite);

        if (telegraphTexture != null)
            Destroy(telegraphTexture);

        if (shadowTexture != null)
            Destroy(shadowTexture);

        if (runLaneMaterial != null)
            Destroy(runLaneMaterial);

        if (runTrailMaterial != null)
            Destroy(runTrailMaterial);

        if (novaFanMaterial != null)
            Destroy(novaFanMaterial);
    }
}