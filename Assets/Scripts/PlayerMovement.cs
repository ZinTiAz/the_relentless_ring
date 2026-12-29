using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.HID;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerMovement : MonoBehaviour, IDamageable
{
    [Header("Hareket Ayarları")]
    public float moveSpeed = 5.0f;
    public float maxMoveSpeed = 8.0f;
    public float moveAcceleration = 38f;
    public float moveDeceleration = 46f;
    public float walkLeanAngle = 4f;
    public float footstepEffectInterval = 0.18f;
    public float footstepYOffset = -0.34f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private bool canMove = true;
    private float footstepTimer;

    [Header("Karakter Sesleri")]
    [SerializeField] private float footstepVolume = 0.30f;
    [SerializeField] private float dodgeSoundVolume = 0.70f;
    [SerializeField] private float rangedAttackVolume = 0.55f;
    [SerializeField] private float meleeAttackVolume = 0.70f;
    [SerializeField] private float hitSoundVolume = 0.75f;
    [SerializeField] private float damageSoundVolume = 0.85f;
    [SerializeField] private float pickupSoundVolume = 0.65f;
    [SerializeField] private float deathSoundVolume = 1f;
    [SerializeField] private float healSoundVolume = 0.65f;
    [SerializeField] private float levelUpSoundVolume = 0.80f;

    [Header("Karakter Döngülü Sesleri")]
    [SerializeField] private float lowHealthHeartbeatVolume = 0.35f;
    [SerializeField] private float tiredBreathVolume = 0.25f;
    [SerializeField, Range(0.05f, 0.5f)]
    private float lowHealthThreshold = 0.25f;
    [SerializeField] private float healSoundCooldown = 0.4f;

    private bool heartbeatLoopPlaying;
    private bool tiredBreathLoopPlaying;
    private float nextHealSoundTime;

    [Header("Başlangıç Güvenli Alanı")]
    public bool baslangictaKonumaAl = false;
    public Vector2 baslangicKonumu = Vector2.zero;
    public float baslangicDokunulmazlikSuresi = 0.8f;
    public float baslangicGuvenliYaricap = 3.0f;
    public float baslangicItmeGucu = 7.0f;

    [Header("Dodge / Atılma (Space veya Shift)")]
    public float dodgeSpeed = 16.5f;
    public float dodgeDuration = 0.22f;
    public float dodgeCooldown = 1.05f;
    public float dodgeExtraIFrame = 0.10f;
    public Color dodgeIzRengi = new Color(0.58f, 0.48f, 0.82f, 0.48f);
    public Color perfectDodgeRengi = new Color(1f, 0.72f, 0.25f, 0.95f);
    public float dodgeTrailInterval = 0.035f;
    public float dodgeTrailLifetime = 0.24f;

    private bool isDodging;
    private bool perfectDodgeTetiklendi;
    private float nextDodgeTime;
    private float dodgeBufferTime = -1f;
    private float dodgeIFrameBitis = -1f;
    private float perfectDodgeBuffBitis = -1f;
    private Vector2 dodgeDir = Vector2.zero;

    [Header("Tehdit Algılamalı Dodge")]
    [Tooltip("Yön tuşu basılı değilken kaçış yönünü belirlemek için yakındaki tehditleri tarar.")]
    public float dodgeThreatDetectionRadius = 7.0f;
    [Tooltip("Dodge yönü seçilirken duvara çarpmadan kullanılabilir mesafeyi ölçer.")]
    public float dodgeSpaceCheckDistance = 3.8f;

    [Header("Temel Menzilli Saldırı (Sol Tık)")]
    public float fireRate = 0.30f;
    public float minFireRate = 0.12f;
    public GameObject bulletPrefab;
    public float mermiHasari = 10f;
    public float mermiHizi = 16.5f;
    public float muzzleFlashLength = 0.62f;
    public float muzzleFlashDuration = 0.075f;
    public Color muzzleFlashColor = new Color(0.83f, 0.48f, 0.92f, 0.95f);

    private float nextFireTime;

    [Header("Temel Yakın Alan Vuruşu (Sağ Tık)")]
    public float meleeDamage = 24f;
    public float meleeCooldown = 1.10f;
    public float minMeleeCooldown = 0.35f;
    public Vector2 meleeBoxSize = new Vector2(2.2f, 1.65f);
    public float meleeOffset = 1.05f;

    [Range(25f, 110f)]
    public float yarimCemberYariAcisi = 68f;

    public float damageDelay = 0.065f;
    public Color meleeYayRengi = new Color(1f, 0.78f, 0.76f, 0.96f);
    public Color meleeIcDalgaRengi = new Color(0.72f, 0.12f, 0.20f, 0.78f);
    public float meleeSlashDuration = 0.23f;
    public float meleeSlashRadius = 1.48f;
    public float meleeSlashWidth = 0.24f;
    public float meleeHitShake = 0.09f;

    private float nextMeleeTime;

    [Header("Genel Pasif Çarpanlar (Level-Up & Eşyalar)")]
    public float xpCarpani = 1f;
    public float genelHasarCarpani = 1f;
    public float genelHizCarpani = 1f;
    public float beklemeCarpani = 1f;
    public float kanCarpani = 1f;
    public float kritikSans = 0.05f;
    public float kritikHasarCarpani = 1.75f;

    [Header("14 İstatistik Sistemi")]
    [Range(0f, 0.75f)]
    public float zirh = 0f;

    [Range(0f, 0.75f)]
    public float kacınmaSansı = 0f;

    [Range(0f, 0.5f)]
    public float canCalmaOrani = 0f;

    public float etkiAlaniCarpani = 1f;
    public float sureCarpani = 1f;
    public float toplamaMenziliCarpani = 1f;

    [Range(1.05f, 1.4f)]
    public float xpSeviyeBuyumeCarpani = 1.18f;

    [Header("Can Sistemi & Hasar Tepkisi")]
    public int maxHealth = 100;
    public int currentHealth;
    public bool yeniDalgadaCanYenile = true;
    public float canYenilemeSaniyede = 0f;
    public float hasarDokunulmazlikSuresi = 0.45f;
    public float knockbackDirenci = 0.75f;

    private float sonHasarZamani = -10f;
    private float canYenilemeBirikimi;
    private float canCalmaBirikimi;
    private Vector2 knockbackVelocity = Vector2.zero;
    private int sonYenilenenDalga = -1;

    public Image healthBarFill;
    public TMP_Text healthText;

    [Header("XP ve Seviye UI")]
    public Slider xpSlider;
    public TMP_Text levelText;
    public int toplamPuan;
    public int level = 1;
    public int sonrakiSeviyeXP = 150;

    [Header("Ekonomi (Kan - Yedek/Yerel)")]
    public int currentBlood;
    public TMP_Text bloodText;

    [Header("Eşya Çarpanları")]
    public float esyaHasarCarpani = 0.25f;
    public float esyaBeklemeCarpani = 1f;

    public int AktifKan =>
        BloodManager.Instance != null
            ? BloodManager.Instance.CurrentBlood
            : currentBlood;

    public int currentGold
    {
        get => AktifKan;
        set
        {
            if (BloodManager.Instance != null)
            {
                int fark = value - BloodManager.Instance.CurrentBlood;

                if (fark > 0)
                    BloodManager.Instance.AddBlood(fark);
                else if (fark < 0)
                    BloodManager.Instance.SpendBlood(-fark);
            }
            else
            {
                currentBlood = Mathf.Max(0, value);
                UpdateBloodUI();
            }
        }
    }

    public TMP_Text goldText
    {
        get => bloodText;
        set => bloodText = value;
    }

    [Header("Upgrade & Panel Bağlantıları")]
    public UpgradeManager upgradeManager;
    public GameObject gameOverPanel;

    private Animator anim;
    private SpriteRenderer sprite;
    private Collider2D playerCollider;
    private Camera anaKamera;
    private Coroutine hasarFlasRoutine;

    private Color orijinalRenk = Color.white;
    private Vector3 temelScale = Vector3.one;

    private static Material ortakSpriteMat;

    // --------------------------------------------------
    // SES YARDIMCILARI
    // --------------------------------------------------

    private void KarakterSesiCal(string clipName, float volume)
    {
        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySFX(clipName, volume);
    }

    private void KarakterDonguSesleriniGuncelle(
        bool hareketEdiyor,
        bool oyunAktif)
    {
        if (AudioManager.Instance == null)
            return;

        bool dusukCan =
            oyunAktif &&
            canMove &&
            currentHealth > 0 &&
            maxHealth > 0 &&
            (float)currentHealth / maxHealth <= lowHealthThreshold;

        if (dusukCan && !heartbeatLoopPlaying)
        {
            AudioManager.Instance.PlayLoop(
                "kalp_atisi_dusuk_can_loop",
                lowHealthHeartbeatVolume
            );

            heartbeatLoopPlaying = true;
        }
        else if (!dusukCan && heartbeatLoopPlaying)
        {
            AudioManager.Instance.StopLoop(
                "kalp_atisi_dusuk_can_loop"
            );

            heartbeatLoopPlaying = false;
        }

        bool nefesGerekli =
            oyunAktif &&
            canMove &&
            currentHealth > 0 &&
            !hareketEdiyor;

        if (nefesGerekli && !tiredBreathLoopPlaying)
        {
            AudioManager.Instance.PlayLoop(
                "yorgun_nefes_loop",
                tiredBreathVolume
            );

            tiredBreathLoopPlaying = true;
        }
        else if (!nefesGerekli && tiredBreathLoopPlaying)
        {
            AudioManager.Instance.StopLoop("yorgun_nefes_loop");
            tiredBreathLoopPlaying = false;
        }
    }

    private void KarakterDonguSesleriniDurdur()
    {
        if (AudioManager.Instance != null)
        {
            if (heartbeatLoopPlaying)
            {
                AudioManager.Instance.StopLoop(
                    "kalp_atisi_dusuk_can_loop",
                    0f
                );
            }

            if (tiredBreathLoopPlaying)
            {
                AudioManager.Instance.StopLoop(
                    "yorgun_nefes_loop",
                    0f
                );
            }
        }

        heartbeatLoopPlaying = false;
        tiredBreathLoopPlaying = false;
    }

    // Eski Inspector değerleri de güvenli boss-dodge aralığına çekilir.
    private void OnValidate()
    {
        dodgeSpeed = Mathf.Clamp(dodgeSpeed, 15.5f, 17.5f);
        dodgeDuration = Mathf.Clamp(dodgeDuration, 0.20f, 0.24f);
        dodgeCooldown = Mathf.Clamp(dodgeCooldown, 0.95f, 1.35f);
        dodgeExtraIFrame = Mathf.Clamp(dodgeExtraIFrame, 0.09f, 0.14f);
        dodgeThreatDetectionRadius = Mathf.Clamp(dodgeThreatDetectionRadius, 3f, 10f);
        dodgeSpaceCheckDistance = Mathf.Clamp(dodgeSpaceCheckDistance, 2f, 5f);
    }

    // --------------------------------------------------
    // BAŞLANGIÇ VE KURULUM
    // --------------------------------------------------

    private void Start()
    {
        dodgeSpeed = Mathf.Clamp(dodgeSpeed, 15.5f, 17.5f);
        dodgeDuration = Mathf.Clamp(dodgeDuration, 0.20f, 0.24f);
        dodgeCooldown = Mathf.Clamp(dodgeCooldown, 0.95f, 1.35f);
        dodgeExtraIFrame = Mathf.Clamp(dodgeExtraIFrame, 0.09f, 0.14f);
        dodgeThreatDetectionRadius = Mathf.Clamp(dodgeThreatDetectionRadius, 3f, 10f);
        dodgeSpaceCheckDistance = Mathf.Clamp(dodgeSpaceCheckDistance, 2f, 5f);

        TryGetComponent(out rb);
        TryGetComponent(out anim);
        TryGetComponent(out sprite);
        TryGetComponent(out playerCollider);
        anaKamera = Camera.main;

        currentHealth = maxHealth;

        WaveManager wm = FindFirstObjectByType<WaveManager>();
        if (wm != null)
            sonYenilenenDalga = Mathf.Max(1, wm.CurrentWave);

        temelScale = transform.localScale;
        if (Mathf.Approximately(temelScale.z, 0f))
            temelScale.z = 1f;

        transform.localScale = temelScale;

        if (sprite != null)
            orijinalRenk = sprite.color;

        if (ortakSpriteMat == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s != null)
                ortakSpriteMat = new Material(s);
        }

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        if (BloodManager.Instance != null)
            BloodManager.Instance.bloodMultiplier = Mathf.Max(0.1f, kanCarpani);

        Time.timeScale = 1f;

        if (levelText != null)
            levelText.text = "LV. " + level;

        if (xpSlider != null)
        {
            xpSlider.maxValue = sonrakiSeviyeXP;
            xpSlider.value = toplamPuan;
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        UpdateHealthUI();
        UpdateBloodUI();
        BaslangicGuvenliginiUygula();
    }

    private void OnDisable()
    {
        KarakterDonguSesleriniDurdur();

        if (hasarFlasRoutine != null)
        {
            StopCoroutine(hasarFlasRoutine);
            hasarFlasRoutine = null;
        }

        if (sprite != null)
            sprite.color = orijinalRenk;
    }

    private void BaslangicGuvenliginiUygula()
    {
        if (baslangictaKonumaAl)
        {
            transform.position = new Vector3(
                baslangicKonumu.x,
                baslangicKonumu.y,
                transform.position.z
            );
        }

        if (baslangicDokunulmazlikSuresi > 0f)
        {
            dodgeIFrameBitis = Mathf.Max(
                dodgeIFrameBitis,
                Time.time + baslangicDokunulmazlikSuresi
            );
        }

        if (baslangicGuvenliYaricap <= 0.1f || baslangicItmeGucu <= 0.01f)
            return;

        Collider2D[] yakinlar = Physics2D.OverlapCircleAll(
            transform.position,
            baslangicGuvenliYaricap
        );

        for (int i = 0; i < yakinlar.Length; i++)
        {
            Collider2D col = yakinlar[i];
            if (col == null || !col.enabled || col.transform.root == transform.root)
                continue;

            if (!IsEnemyCollider(col))
                continue;

            Vector2 fark = (Vector2)(col.transform.position - transform.position);
            Vector2 yon = fark.sqrMagnitude > 0.001f
                ? fark.normalized
                : Vector2.right;

            Rigidbody2D dRb = col.GetComponentInParent<Rigidbody2D>();
            if (dRb == null)
                col.TryGetComponent(out dRb);

            if (dRb != null)
            {
#if UNITY_6000_0_OR_NEWER
                dRb.linearVelocity = yon * baslangicItmeGucu;
#else
                dRb.velocity = yon * baslangicItmeGucu;
#endif
            }
            else
            {
                col.transform.position += (Vector3)(yon * 0.65f);
            }
        }
    }

    private static bool IsEnemyCollider(Collider2D col)
    {
        if (col == null)
            return false;

        Transform current = col.transform;
        while (current != null)
        {
            if (current.CompareTag("Enemy"))
                return true;

            current = current.parent;
        }

        return false;
    }

    private static IDamageable GetEnemyDamageable(Collider2D col)
    {
        if (col == null || !IsEnemyCollider(col))
            return null;

        IDamageable damageable = col.GetComponentInParent<IDamageable>();
        if (damageable == null)
            damageable = col.GetComponent<IDamageable>();

        return damageable;
    }

    private void DalgaCanYenilemesiniKontrolEt()
    {
        if (!yeniDalgadaCanYenile || !canMove)
            return;

        WaveManager wm = FindFirstObjectByType<WaveManager>();
        if (wm == null)
            return;

        int aktifDalga = Mathf.Max(1, wm.CurrentWave);
        if (aktifDalga > sonYenilenenDalga)
        {
            sonYenilenenDalga = aktifDalga;
            YeniDalgaIcinCanYenile();
        }
    }

    public void YeniDalgaIcinCanYenile()
    {
        currentHealth = Mathf.Max(1, maxHealth);
        canYenilemeBirikimi = 0f;
        UpdateHealthUI();
    }

    // --------------------------------------------------
    // ANA GÜNCELLEME
    // --------------------------------------------------

    private void Update()
    {
        DalgaCanYenilemesiniKontrolEt();

        if (!canMove || Time.timeScale == 0f)
        {
            SetRunningAnimation(false);
            KarakterDonguSesleriniGuncelle(false, false);
            return;
        }

        PasifCanYenile();

        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        KarakterDonguSesleriniGuncelle(
            moveInput.sqrMagnitude > 0.01f || isDodging,
            true
        );

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift))
            dodgeBufferTime = Time.time + 0.12f;

        if (!isDodging && Time.time <= dodgeBufferTime && Time.time >= nextDodgeTime)
        {
            dodgeBufferTime = -1f;
            StartCoroutine(DodgeRoutine());
        }

        if (!isDodging)
        {
            UpdateFacingAndBodyMotion();
            UpdateFootstepEffects();

            if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
                ShootAtMouse();

            if (Input.GetMouseButtonDown(1) && Time.time >= nextMeleeTime)
                StartCoroutine(MeleeAttackRoutine());
        }

        SetRunningAnimation(isDodging || moveInput.sqrMagnitude > 0.01f);
    }

    private void UpdateFacingAndBodyMotion()
    {
        if (sprite != null)
        {
            if (moveInput.x < -0.05f)
                sprite.flipX = true;
            else if (moveInput.x > 0.05f)
                sprite.flipX = false;
        }

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            temelScale,
            13f * Time.deltaTime
        );

        float lean = -moveInput.x * walkLeanAngle;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, lean);

        transform.rotation = Quaternion.Lerp(
            transform.rotation,
            targetRotation,
            12f * Time.deltaTime
        );

        if (sprite != null && hasarFlasRoutine == null)
        {
            if (Time.time < perfectDodgeBuffBitis)
            {
                float pulse = 0.25f + Mathf.Sin(Time.time * 12f) * 0.10f;
                sprite.color = Color.Lerp(orijinalRenk, perfectDodgeRengi, pulse);
            }
            else if (currentHealth <= maxHealth * 0.25f)
            {
                float pulse = (Mathf.Sin(Time.time * 7f) + 1f) * 0.5f;
                sprite.color = Color.Lerp(
                    orijinalRenk,
                    new Color(0.8f, 0.22f, 0.25f, 1f),
                    pulse * 0.30f
                );
            }
            else
            {
                sprite.color = orijinalRenk;
            }
        }
    }

    private void UpdateFootstepEffects()
    {
        if (moveInput.sqrMagnitude < 0.05f)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer += Time.deltaTime;
        if (footstepTimer >= footstepEffectInterval)
        {
            footstepTimer = 0f;
            CreateFootDust();

            // adim_1, adim_2, adim_3 veya adim_4 rastgele seçilir.
            KarakterSesiCal("adim", footstepVolume);
        }
    }

    private void SetRunningAnimation(bool running)
    {
        if (anim == null || !HasAnimatorParameter("isRunning"))
            return;

        anim.SetBool("isRunning", running);
    }

    private void FixedUpdate()
    {
        if (!canMove || Time.timeScale == 0f || rb == null)
            return;

        if (isDodging)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = dodgeDir * dodgeSpeed;
#else
            rb.velocity = dodgeDir * dodgeSpeed;
#endif
            return;
        }

        float hizCarpani = Mathf.Clamp(genelHizCarpani, 0.5f, 2.2f);
        float aktifHiz = Mathf.Min(moveSpeed * hizCarpani, maxMoveSpeed * hizCarpani);

        if (Time.time < perfectDodgeBuffBitis)
            aktifHiz *= 1.15f;

        Vector2 hedefHiz = moveInput * aktifHiz + knockbackVelocity;
        float ivme = moveInput.sqrMagnitude > 0.01f
            ? moveAcceleration
            : moveDeceleration;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = Vector2.MoveTowards(
            rb.linearVelocity,
            hedefHiz,
            ivme * Time.fixedDeltaTime
        );
#else
        rb.velocity = Vector2.MoveTowards(
            rb.velocity,
            hedefHiz,
            ivme * Time.fixedDeltaTime
        );
#endif

        knockbackVelocity = Vector2.Lerp(
            knockbackVelocity,
            Vector2.zero,
            12f * Time.fixedDeltaTime
        );
    }

    // --------------------------------------------------
    // HAREKET EFEKTLERİ
    // --------------------------------------------------

    private void CreateFootDust()
    {
        if (sprite == null)
            return;

        Vector3 position = transform.position + new Vector3(0f, footstepYOffset, 0f);
        Color dustColor = new Color(0.48f, 0.43f, 0.43f, 0.34f);
        StartCoroutine(ExpandingRingRoutine(
            position,
            0.07f,
            0.23f,
            0.19f,
            dustColor,
            dustColor,
            10,
            0.025f,
            sprite.sortingOrder - 1
        ));
    }

    private void CreateDodgeBurst(Color color)
    {
        Vector3 position = transform.position + new Vector3(0f, -0.12f, 0f);
        StartCoroutine(ExpandingRingRoutine(
            position,
            0.12f,
            0.62f,
            0.22f,
            color,
            new Color(color.r, color.g, color.b, 0f),
            22,
            0.055f,
            sprite != null ? sprite.sortingOrder + 2 : 12
        ));
    }

    private IEnumerator ExpandingRingRoutine(
        Vector3 center,
        float startRadius,
        float endRadius,
        float duration,
        Color startColor,
        Color endColor,
        int segments,
        float width,
        int sortingOrder)
    {
        GameObject ringObject = new GameObject("Player_DustRing");
        LineRenderer line = ringObject.AddComponent<LineRenderer>();
        ConfigureLine(line, sortingOrder);
        line.loop = true;
        line.positionCount = segments;
        line.startWidth = width;
        line.endWidth = width * 0.55f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float radius = Mathf.Lerp(startRadius, endRadius, t);
                Color color = Color.Lerp(startColor, endColor, t);
                line.startColor = color;
                line.endColor = color;

                for (int i = 0; i < segments; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    line.SetPosition(i, center + new Vector3(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius * 0.48f,
                        0f
                    ));
                }
            }

            yield return null;
        }

        if (ringObject != null)
            Destroy(ringObject);
    }

    private void DodgeIziOlustur(Color renk)
    {
        if (sprite == null || sprite.sprite == null)
            return;

        GameObject iz = new GameObject("Player_DodgeIzi");
        iz.transform.SetPositionAndRotation(transform.position, transform.rotation);
        iz.transform.localScale = transform.localScale;

        SpriteRenderer sr = iz.AddComponent<SpriteRenderer>();
        sr.sprite = sprite.sprite;
        sr.flipX = sprite.flipX;
        sr.sortingLayerID = sprite.sortingLayerID;
        sr.sortingOrder = sprite.sortingOrder - 1;
        sr.sharedMaterial = sprite.sharedMaterial;
        sr.color = renk;

        StartCoroutine(IzSondur(sr, dodgeTrailLifetime));
    }

    private static IEnumerator IzSondur(SpriteRenderer sr, float sure)
    {
        float elapsed = 0f;
        Color start = sr != null ? sr.color : Color.clear;

        while (elapsed < sure && sr != null)
        {
            if (Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / sure);
                sr.color = new Color(
                    start.r,
                    start.g,
                    start.b,
                    Mathf.Lerp(start.a, 0f, t)
                );
            }

            yield return null;
        }

        if (sr != null)
            Destroy(sr.gameObject);
    }

    // --------------------------------------------------
    // DODGE
    // --------------------------------------------------

    private Vector2 DodgeYonuBelirle()
    {
        Vector2 tercih = Vector2.zero;

        if (moveInput.sqrMagnitude > 0.01f)
        {
            tercih = moveInput.normalized;
        }
        else
        {
            Collider2D[] threats = Physics2D.OverlapCircleAll(
                transform.position,
                Mathf.Max(1.5f, dodgeThreatDetectionRadius));

            MiniBossAI nearestBoss = null;
            float nearestBossDistance = float.MaxValue;
            Vector2 repulsion = Vector2.zero;

            for (int i = 0; i < threats.Length; i++)
            {
                Collider2D candidate = threats[i];
                if (candidate == null || candidate.transform.root == transform.root)
                    continue;

                MiniBossAI boss = candidate.GetComponentInParent<MiniBossAI>();
                if (boss != null)
                {
                    float distance = Vector2.Distance(transform.position, boss.transform.position);
                    if (distance < nearestBossDistance)
                    {
                        nearestBossDistance = distance;
                        nearestBoss = boss;
                    }
                    continue;
                }

                if (!IsEnemyCollider(candidate))
                    continue;

                Vector2 away = (Vector2)transform.position - candidate.ClosestPoint(transform.position);
                float sqrDistance = away.sqrMagnitude;
                if (sqrDistance > 0.04f)
                    repulsion += away.normalized / Mathf.Max(0.35f, sqrDistance);
            }

            if (nearestBoss != null)
            {
                Vector2 toBoss = ((Vector2)nearestBoss.transform.position - (Vector2)transform.position).normalized;
                Vector2 sideA = new Vector2(-toBoss.y, toBoss.x);
                Vector2 sideB = -sideA;
                tercih = DuvarBoslugu(sideA) >= DuvarBoslugu(sideB) ? sideA : sideB;
            }
            else if (repulsion.sqrMagnitude > 0.001f)
            {
                tercih = repulsion.normalized;
            }
            else
            {
                tercih = (sprite != null && sprite.flipX) ? Vector2.left : Vector2.right;
            }
        }

        return DodgeYonunuDuvaraGoreDuzelt(tercih);
    }

    private Vector2 DodgeYonunuDuvaraGoreDuzelt(Vector2 preferred)
    {
        if (preferred.sqrMagnitude < 0.001f)
            preferred = Vector2.right;
        preferred.Normalize();

        float directSpace = DuvarBoslugu(preferred);
        if (directSpace >= Mathf.Min(1.25f, dodgeSpaceCheckDistance * 0.40f))
            return preferred;

        Vector2 sideA = new Vector2(-preferred.y, preferred.x);
        Vector2 sideB = -sideA;
        Vector2 back = -preferred;

        Vector2[] candidates = { sideA, sideB, back };
        Vector2 best = preferred;
        float bestScore = directSpace - 10f;

        for (int i = 0; i < candidates.Length; i++)
        {
            float space = DuvarBoslugu(candidates[i]);
            float alignment = Vector2.Dot(preferred, candidates[i]);
            float score = space + alignment * 0.30f;
            if (score > bestScore)
            {
                bestScore = score;
                best = candidates[i];
            }
        }

        return best.normalized;
    }

    private float DuvarBoslugu(Vector2 direction)
    {
        float maxDistance = Mathf.Max(1f, dodgeSpaceCheckDistance);
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, direction, maxDistance);
        float available = maxDistance;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i].collider;
            if (hit == null || hit.isTrigger || hit.transform.root == transform.root)
                continue;

            if (hit.tag == "Ground" || hit.tag == "Enemy" || hit.tag == "Player")
                continue;

            if (hit.tag == "Wall" || hit.gameObject.layer == LayerMask.NameToLayer("Wall"))
                available = Mathf.Min(available, Mathf.Max(0f, hits[i].distance - 0.12f));
        }

        return available;
    }

    private IEnumerator DodgeRoutine()
    {
        isDodging = true;
        perfectDodgeTetiklendi = false;
        knockbackVelocity = Vector2.zero;

        nextDodgeTime = Time.time + HesaplaBeklemeSuresi(dodgeCooldown, 0.62f);
        dodgeIFrameBitis = Time.time + dodgeDuration + dodgeExtraIFrame;

        dodgeDir = DodgeYonuBelirle();

        if (sprite != null)
        {
            if (dodgeDir.x < -0.05f)
                sprite.flipX = true;
            else if (dodgeDir.x > 0.05f)
                sprite.flipX = false;
        }

        CreateDodgeBurst(dodgeIzRengi);

        // atilma_1 veya atilma_2 rastgele çalınır.
        KarakterSesiCal("atilma", dodgeSoundVolume);

        transform.localScale = new Vector3(
            temelScale.x * 1.13f,
            temelScale.y * 0.88f,
            temelScale.z
        );

        float egim = dodgeDir.x >= 0f ? -8f : 8f;
        transform.rotation = Quaternion.Euler(0f, 0f, egim);

        if (sprite != null && hasarFlasRoutine == null)
            sprite.color = new Color(
                orijinalRenk.r,
                orijinalRenk.g,
                orijinalRenk.b,
                0.58f
            );

        float elapsed = 0f;
        float trailTimer = 0f;

        while (elapsed < dodgeDuration)
        {
            if (!canMove)
                break;

            if (Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;
                trailTimer += Time.deltaTime;

                if (trailTimer >= dodgeTrailInterval)
                {
                    trailTimer = 0f;
                    DodgeIziOlustur(
                        perfectDodgeTetiklendi
                            ? perfectDodgeRengi
                            : dodgeIzRengi
                    );
                }
            }

            yield return null;
        }

        isDodging = false;

        if (sprite != null && hasarFlasRoutine == null)
            sprite.color = orijinalRenk;

        if (perfectDodgeTetiklendi)
            CreateDodgeBurst(perfectDodgeRengi);
    }

    private void TetiklePerfectDodge()
    {
        if (perfectDodgeTetiklendi)
            return;

        perfectDodgeTetiklendi = true;

        float kalan = Mathf.Max(0f, nextDodgeTime - Time.time);
        nextDodgeTime = Time.time + kalan * 0.5f;
        perfectDodgeBuffBitis = Time.time + 1.6f;

        StartCoroutine(PerfectDodgeEfekti());
    }

    private IEnumerator PerfectDodgeEfekti()
    {
        float eski = Time.timeScale;
        if (eski <= 0.01f)
            yield break;

        Time.timeScale = 0.18f;
        yield return new WaitForSecondsRealtime(0.04f);

        if (Time.timeScale < 0.5f)
            Time.timeScale = eski;
    }

    // --------------------------------------------------
    // MENZİLLİ SALDIRI - SOL TIK
    // --------------------------------------------------

    private Vector2 MouseYonuAl()
    {
        if (anaKamera == null)
            anaKamera = Camera.main;

        if (anaKamera != null)
        {
            Vector3 mousePos = anaKamera.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0f;
            Vector2 fark = (Vector2)(mousePos - transform.position);

            if (fark.sqrMagnitude > 0.0001f)
                return fark.normalized;
        }

        return (sprite != null && sprite.flipX)
            ? Vector2.left
            : Vector2.right;
    }

    private void ShootAtMouse()
    {
        if (bulletPrefab == null)
            return;

        Vector2 yon = MouseYonuAl();
        float spread = Random.Range(-1.4f, 1.4f);
        yon = (Quaternion.Euler(0f, 0f, spread) * yon).normalized;

        if (sprite != null && Mathf.Abs(yon.x) > 0.05f)
            sprite.flipX = yon.x < 0f;

        Vector3 dogumNoktasi = transform.position + (Vector3)(yon * 0.55f);
        GameObject bullet = Instantiate(
            bulletPrefab,
            dogumNoktasi,
            Quaternion.identity
        );

        if (bullet.TryGetComponent(out Rigidbody2D bulletRb))
        {
#if UNITY_6000_0_OR_NEWER
            bulletRb.linearVelocity = yon * mermiHizi;
#else
            bulletRb.velocity = yon * mermiHizi;
#endif
        }

        if (bullet.TryGetComponent(out Bullet bScript))
            bScript.damage = HesaplaHasar(mermiHasari);

        // ates_1, ates_2 veya ates_3 rastgele çalınır.
        KarakterSesiCal("ates", rangedAttackVolume);

        StartCoroutine(MuzzleFlashRoutine(dogumNoktasi, yon));

        transform.localScale = new Vector3(
            temelScale.x * 1.045f,
            temelScale.y * 0.97f,
            temelScale.z
        );

        nextFireTime = Time.time + HesaplaBeklemeSuresi(
            fireRate,
            minFireRate
        );
    }

    private IEnumerator MuzzleFlashRoutine(Vector3 origin, Vector2 direction)
    {
        GameObject flashObject = new GameObject("Player_BloodMuzzleFlash");
        LineRenderer[] lines = new LineRenderer[4];

        for (int i = 0; i < lines.Length; i++)
        {
            GameObject lineObject = new GameObject("FlashStroke_" + i);
            lineObject.transform.SetParent(flashObject.transform);
            lines[i] = lineObject.AddComponent<LineRenderer>();
            ConfigureLine(
                lines[i],
                sprite != null ? sprite.sortingOrder + 4 : 14
            );
            lines[i].positionCount = 2;
            lines[i].startWidth = i == 0 ? 0.13f : 0.065f;
            lines[i].endWidth = 0.008f;
        }

        Vector2 side = new Vector2(-direction.y, direction.x);
        Vector3 tip = origin + (Vector3)(direction * muzzleFlashLength);

        lines[0].SetPosition(0, origin);
        lines[0].SetPosition(1, tip);

        lines[1].SetPosition(0, origin + (Vector3)(side * 0.08f));
        lines[1].SetPosition(1, origin + (Vector3)(direction * muzzleFlashLength * 0.70f) + (Vector3)(side * 0.19f));

        lines[2].SetPosition(0, origin - (Vector3)(side * 0.08f));
        lines[2].SetPosition(1, origin + (Vector3)(direction * muzzleFlashLength * 0.70f) - (Vector3)(side * 0.19f));

        lines[3].SetPosition(0, origin - (Vector3)(direction * 0.08f));
        lines[3].SetPosition(1, origin + (Vector3)(direction * 0.20f));
        lines[3].startWidth = 0.16f;

        float elapsed = 0f;
        while (elapsed < muzzleFlashDuration)
        {
            if (Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / muzzleFlashDuration);
                float alpha = 1f - t;

                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i] == null)
                        continue;

                    Color c = muzzleFlashColor;
                    c.a *= alpha;
                    lines[i].startColor = c;
                    lines[i].endColor = new Color(1f, 0.82f, 0.9f, alpha);
                }
            }

            yield return null;
        }

        if (flashObject != null)
            Destroy(flashObject);
    }

    // --------------------------------------------------
    // YAKIN ALAN SALDIRISI - SAĞ TIK
    // --------------------------------------------------

    private IEnumerator MeleeAttackRoutine()
    {
        if (!canMove)
            yield break;

        Vector2 vurusYonu = MouseYonuAl();
        if (sprite != null && Mathf.Abs(vurusYonu.x) > 0.12f)
            sprite.flipX = vurusYonu.x < 0f;

        nextMeleeTime = Time.time + HesaplaBeklemeSuresi(
            meleeCooldown,
            minMeleeCooldown
        );

        // yakin_savurma_1, _2 veya _3 rastgele çalınır.
        KarakterSesiCal("yakin_savurma", meleeAttackVolume);

        if (anim != null && HasAnimatorParameter("MeleeAttack"))
        {
            anim.ResetTrigger("MeleeAttack");
            anim.SetTrigger("MeleeAttack");
        }

        float aci = Mathf.Atan2(vurusYonu.y, vurusYonu.x) * Mathf.Rad2Deg;
        float egim = Mathf.Clamp(-vurusYonu.y * 7f, -7f, 7f);

        transform.rotation = Quaternion.Euler(0f, 0f, egim);
        transform.localScale = new Vector3(
            temelScale.x * 1.09f,
            temelScale.y * 0.91f,
            temelScale.z
        );

        StartCoroutine(MeleeKavisEfekti(transform.position, vurusYonu));

        yield return new WaitForSeconds(damageDelay);

        if (!canMove)
            yield break;

        float range = Mathf.Max(
            meleeOffset + meleeBoxSize.x * 0.35f,
            meleeSlashRadius
        );

        float guncelHasar = HesaplaHasar(meleeDamage);
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(
            transform.position,
            range
        );

        HashSet<IDamageable> vurulanDusmanlar = new HashSet<IDamageable>();
        bool dusmanaVurdu = false;

        for (int i = 0; i < hitEnemies.Length; i++)
        {
            Collider2D enemyCollider = hitEnemies[i];
            if (enemyCollider == null || !enemyCollider.enabled)
                continue;

            Vector2 hedef = enemyCollider.ClosestPoint(transform.position);
            Vector2 fark = hedef - (Vector2)transform.position;
            float mesafe = fark.magnitude;

            if (mesafe > range || mesafe < 0.05f)
                continue;

            float hedefAcisi = Vector2.Angle(vurusYonu, fark);
            if (hedefAcisi > yarimCemberYariAcisi)
                continue;

            IDamageable damageable = GetEnemyDamageable(enemyCollider);
            if (damageable == null || !vurulanDusmanlar.Add(damageable))
                continue;

            Vector2 knockbackDir = fark.normalized;
            damageable.TakeDamage(guncelHasar, knockbackDir);
            CanCalmaUygula(guncelHasar);
            SpawnHitBurst(enemyCollider.ClosestPoint(transform.position), knockbackDir);
            dusmanaVurdu = true;
        }

        if (dusmanaVurdu)
        {
            // Yakın saldırının isabet sesi bir saldırıda bir kez çalınır.
            KarakterSesiCal("yakin_isabet", hitSoundVolume);

            if (KameraTakip.Instance != null)
                KameraTakip.Instance.YonluSars(vurusYonu, meleeHitShake, 0.11f);
        }
    }

    private IEnumerator MeleeKavisEfekti(Vector2 merkez, Vector2 yon)
    {
        float merkezAci = Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg;
        float baslangicAci = merkezAci - yarimCemberYariAcisi;
        float toplamAci = yarimCemberYariAcisi * 2f;

        int sortingOrder = sprite != null
            ? sprite.sortingOrder + 5
            : 15;

        GameObject effectRoot = new GameObject("Player_BloodCrescentSlash");

        LineRenderer mainLine = CreateChildLine(
            effectRoot.transform,
            sortingOrder,
            meleeYayRengi,
            0.28f,
            0.018f
        );

        LineRenderer innerLine = CreateChildLine(
            effectRoot.transform,
            sortingOrder + 1,
            meleeIcDalgaRengi,
            0.12f,
            0.008f
        );

        const int segments = 22;
        float drawDuration = meleeSlashDuration * 0.62f;
        float elapsed = 0f;

        while (elapsed < meleeSlashDuration)
        {
            if (Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;

                float progress = Mathf.Clamp01(elapsed / drawDuration);
                float fade = elapsed <= drawDuration
                    ? 1f
                    : 1f - Mathf.Clamp01((elapsed - drawDuration) / (meleeSlashDuration - drawDuration));

                int count = Mathf.Clamp(
                    Mathf.CeilToInt(segments * Mathf.Max(0.08f, progress)),
                    2,
                    segments
                );

                float radius = meleeSlashRadius * Mathf.Lerp(0.82f, 1.08f, progress);
                float innerRadius = radius * 0.82f;

                mainLine.positionCount = count;
                innerLine.positionCount = count;

                Color mainColor = meleeYayRengi;
                mainColor.a *= fade;
                Color innerColor = meleeIcDalgaRengi;
                innerColor.a *= fade * 0.85f;

                mainLine.startColor = mainColor;
                mainLine.endColor = new Color(1f, 0.94f, 0.85f, fade * 0.8f);
                innerLine.startColor = innerColor;
                innerLine.endColor = new Color(1f, 0.36f, 0.36f, fade * 0.05f);

                mainLine.startWidth = meleeSlashWidth * (1f - progress * 0.18f);
                mainLine.endWidth = 0.012f;
                innerLine.startWidth = meleeSlashWidth * 0.43f;
                innerLine.endWidth = 0.005f;

                Vector3 merkez3D = new Vector3(merkez.x, merkez.y, 0f);

                for (int i = 0; i < count; i++)
                {
                    float normalized = count <= 1 ? 1f : i / (float)(count - 1);
                    float angle = (baslangicAci + toplamAci * progress * normalized) * Mathf.Deg2Rad;

                    Vector3 offset = new Vector3(
                        Mathf.Cos(angle),
                        Mathf.Sin(angle),
                        0f
                    );

                    mainLine.SetPosition(i, merkez3D + offset * radius);
                    innerLine.SetPosition(i, merkez3D + offset * innerRadius);
                }
            }

            yield return null;
        }

        if (effectRoot != null)
            Destroy(effectRoot);
    }

    private void SpawnHitBurst(Vector2 position, Vector2 incomingDirection)
    {
        GameObject burstRoot = new GameObject("Player_MeleeHitSparks");
        const int rayCount = 6;
        LineRenderer[] rays = new LineRenderer[rayCount];

        float baseAngle = Mathf.Atan2(incomingDirection.y, incomingDirection.x) * Mathf.Rad2Deg;

        for (int i = 0; i < rayCount; i++)
        {
            float angle = baseAngle - 65f + (130f / (rayCount - 1)) * i;
            float radians = angle * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

            float length = Random.Range(0.12f, 0.29f);
            LineRenderer ray = CreateChildLine(
                burstRoot.transform,
                sprite != null ? sprite.sortingOrder + 7 : 17,
                i % 2 == 0 ? meleeYayRengi : meleeIcDalgaRengi,
                0.065f,
                0.008f
            );

            ray.positionCount = 2;
            ray.SetPosition(0, position);
            ray.SetPosition(1, position + direction * length);
            rays[i] = ray;
        }

        StartCoroutine(FadeLineGroup(burstRoot, rays, 0.13f));
    }

    // --------------------------------------------------
    // LINE RENDERER / VFX YARDIMCILARI
    // --------------------------------------------------

    private LineRenderer CreateChildLine(
        Transform parent,
        int sortingOrder,
        Color color,
        float startWidth,
        float endWidth)
    {
        GameObject lineObject = new GameObject("EffectLine");
        lineObject.transform.SetParent(parent);

        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        ConfigureLine(line, sortingOrder);

        line.startColor = color;
        line.endColor = color;
        line.startWidth = startWidth;
        line.endWidth = endWidth;

        return line;
    }

    private void ConfigureLine(LineRenderer line, int sortingOrder)
    {
        line.useWorldSpace = true;
        line.sharedMaterial = GetSharedSpriteMaterial();
        line.numCornerVertices = 4;
        line.numCapVertices = 4;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.sortingOrder = sortingOrder;

        if (sprite != null)
            line.sortingLayerID = sprite.sortingLayerID;
    }

    private IEnumerator FadeLineGroup(
        GameObject root,
        LineRenderer[] lines,
        float duration)
    {
        float elapsed = 0f;
        List<Color> startColors = new List<Color>();

        for (int i = 0; i < lines.Length; i++)
            startColors.Add(lines[i] != null ? lines[i].startColor : Color.clear);

        while (elapsed < duration)
        {
            if (Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;
                float alpha = 1f - Mathf.Clamp01(elapsed / duration);

                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i] == null)
                        continue;

                    Color c = startColors[i];
                    c.a *= alpha;
                    lines[i].startColor = c;
                    lines[i].endColor = new Color(c.r, c.g, c.b, 0f);
                }
            }

            yield return null;
        }

        if (root != null)
            Destroy(root);
    }

    private static Material GetSharedSpriteMaterial()
    {
        if (ortakSpriteMat == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
                ortakSpriteMat = new Material(shader);
        }

        return ortakSpriteMat;
    }

    // --------------------------------------------------
    // ANİMASYON / HASAR / İSTATİSTİK
    // --------------------------------------------------

    private bool HasAnimatorParameter(string paramName)
    {
        if (anim == null)
            return false;

        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == paramName)
                return true;
        }

        return false;
    }

    public float HesaplaHasar(float temelHasar)
    {
        float buff = Time.time < perfectDodgeBuffBitis ? 1.25f : 1f;
        float kartHasarCarpani = upgradeManager != null
            ? Mathf.Pow(1.10f, upgradeManager.hasarSeviyesi)
            : 1f;

        float aktifCarpani = Mathf.Max(genelHasarCarpani, kartHasarCarpani);
        float hasar = temelHasar * Mathf.Max(0.1f, aktifCarpani) * buff;

        if (Random.value < Mathf.Clamp01(kritikSans))
            hasar *= Mathf.Max(1.25f, kritikHasarCarpani);

        return hasar;
    }

    public float HesaplaEsyaHasari(float temelEsyaHasari)
    {
        return HesaplaHasar(temelEsyaHasari) * Mathf.Max(0.1f, esyaHasarCarpani);
    }

    public float HesaplaBeklemeSuresi(float temelCooldown, float minCooldown)
    {
        float hareket = Mathf.Clamp(genelHizCarpani, 0.5f, 2.2f);
        float bekleme = Mathf.Clamp(beklemeCarpani, 0.25f, 1.5f);
        return Mathf.Max(minCooldown, temelCooldown * bekleme / hareket);
    }

    public float HesaplaEsyaBeklemeSuresi(float temelCooldown, float minCooldown)
    {
        float hareket = Mathf.Clamp(genelHizCarpani, 0.5f, 2.2f);
        float bekleme = Mathf.Clamp(beklemeCarpani, 0.25f, 1.5f);
        float esya = Mathf.Clamp(esyaBeklemeCarpani, 0.5f, 1.5f);
        return Mathf.Max(minCooldown, temelCooldown * bekleme * esya / hareket);
    }

    public float HesaplaEtkiAlani(float temelAlan)
    {
        return temelAlan * Mathf.Max(0.1f, etkiAlaniCarpani);
    }

    public float HesaplaSure(float temelSure)
    {
        return temelSure * Mathf.Max(0.1f, sureCarpani);
    }

    public float HesaplaToplamaMenzili(float temelMenzil)
    {
        return temelMenzil * Mathf.Max(0.1f, toplamaMenziliCarpani);
    }

    private void PasifCanYenile()
    {
        if (canYenilemeSaniyede <= 0f || currentHealth >= maxHealth)
            return;

        canYenilemeBirikimi += canYenilemeSaniyede * Time.deltaTime;

        if (canYenilemeBirikimi >= 1f)
        {
            int eklenecek = Mathf.FloorToInt(canYenilemeBirikimi);
            canYenilemeBirikimi -= eklenecek;
            Heal(eklenecek);
        }
    }

    public void CanCalmaUygula(float verilenHasar)
    {
        if (canCalmaOrani <= 0f || verilenHasar <= 0f || currentHealth >= maxHealth)
            return;

        canCalmaBirikimi += verilenHasar * canCalmaOrani;

        if (canCalmaBirikimi >= 1f)
        {
            int iyilesme = Mathf.FloorToInt(canCalmaBirikimi);
            canCalmaBirikimi -= iyilesme;
            Heal(iyilesme);
        }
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
        ApplyDamageInternal(
            Mathf.Max(1, Mathf.RoundToInt(amount)),
            knockbackDir
        );
    }

    public void TakeDamage(int damage)
    {
        ApplyDamageInternal(damage, Vector2.zero);
    }

    private void ApplyDamageInternal(int damage, Vector2 knockbackDir)
    {
        if (!canMove || damage <= 0)
            return;

        if (isDodging || Time.time < dodgeIFrameBitis)
        {
            if (isDodging)
                TetiklePerfectDodge();

            return;
        }

        if (Time.time < sonHasarZamani + hasarDokunulmazlikSuresi)
            return;

        if (Random.value < Mathf.Clamp01(kacınmaSansı))
            return;

        float zirhCarpani = 1f - Mathf.Clamp(zirh, 0f, 0.75f);
        int gercekHasar = Mathf.Max(1, Mathf.RoundToInt(damage * zirhCarpani));

        sonHasarZamani = Time.time;
        currentHealth = Mathf.Max(0, currentHealth - gercekHasar);
        UpdateHealthUI();

        // Karakter gerçekten hasar aldığında ses çalınır.
        // hasar_1, hasar_2 veya hasar_3 rastgele seçilir.
        KarakterSesiCal("hasar", damageSoundVolume);

        if (knockbackDir.sqrMagnitude > 0.01f)
        {
            float itmeGucu = 6.5f * Mathf.Clamp01(1.3f - knockbackDirenci);
            knockbackVelocity = knockbackDir.normalized * itmeGucu;
        }

        if (KameraTakip.Instance != null)
        {
            if (knockbackDir.sqrMagnitude > 0.01f)
                KameraTakip.Instance.YonluSars(knockbackDir, 0.10f, 0.16f);
            else
                KameraTakip.Instance.Sars(0.10f, 0.15f);
        }

        if (sprite != null)
        {
            if (hasarFlasRoutine != null)
                StopCoroutine(hasarFlasRoutine);

            hasarFlasRoutine = StartCoroutine(HasarGeriBildirimRutini());
        }

        if (currentHealth <= 0)
        {
            Die();
        }
        else if (anim != null && HasAnimatorParameter("TakeDamage"))
        {
            anim.ResetTrigger("TakeDamage");
            anim.SetTrigger("TakeDamage");
        }
    }

    private IEnumerator HasarGeriBildirimRutini()
    {
        float bitis = Time.time + hasarDokunulmazlikSuresi;
        bool kirmizi = true;

        while (Time.time < bitis)
        {
            if (sprite != null)
            {
                sprite.color = kirmizi
                    ? new Color(1f, 0.30f, 0.30f, 0.90f)
                    : new Color(orijinalRenk.r, orijinalRenk.g, orijinalRenk.b, 0.58f);

                kirmizi = !kirmizi;
            }

            yield return new WaitForSeconds(0.07f);
        }

        if (sprite != null)
            sprite.color = orijinalRenk;

        hasarFlasRoutine = null;
    }

    public void Heal(int miktar)
    {
        if (!canMove || miktar <= 0)
            return;

        int oncekiCan = currentHealth;
        currentHealth = Mathf.Min(maxHealth, currentHealth + miktar);

        if (currentHealth > oncekiCan &&
            Time.time >= nextHealSoundTime)
        {
            KarakterSesiCal("can_yenilenme", healSoundVolume);
            nextHealSoundTime = Time.time + healSoundCooldown;
        }

        UpdateHealthUI();
    }

    public void UpdateHealthUI()
    {
        if (healthBarFill != null && maxHealth > 0)
            healthBarFill.fillAmount = (float)currentHealth / maxHealth;

        if (healthText != null)
            healthText.text = $"{Mathf.Max(0, currentHealth)} / {Mathf.Max(1, maxHealth)}";
    }

    // --------------------------------------------------
    // ÖLÜM VE SAHNE YÖNETİMİ
    // --------------------------------------------------

    private void Die()
    {
        canMove = false;
        isDodging = false;
        knockbackVelocity = Vector2.zero;

        KarakterDonguSesleriniDurdur();

        // Ölüm sesi bir kez çalınır.
        KarakterSesiCal("olum", deathSoundVolume);

        transform.localScale = temelScale;
        transform.rotation = Quaternion.identity;

        if (hasarFlasRoutine != null)
        {
            StopCoroutine(hasarFlasRoutine);
            hasarFlasRoutine = null;
        }

        if (sprite != null)
            sprite.color = orijinalRenk;

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector2.zero;
#else
            rb.velocity = Vector2.zero;
#endif
        }

        if (anim != null && HasAnimatorParameter("isDead"))
            anim.SetTrigger("isDead");

        if (playerCollider != null)
            playerCollider.enabled = false;

        StartCoroutine(ShowGameOverRoutine());
    }

    private IEnumerator ShowGameOverRoutine()
    {
        yield return new WaitForSecondsRealtime(1.1f);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (GameManager.Instance != null)
            GameManager.Instance.SetState(GameManager.GameState.GameOver);
        else
            Time.timeScale = 0f;
    }

    public void YenidenBasla()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void AnaMenuyeDon()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    // --------------------------------------------------
    // KAN / XP / SEVİYE SİSTEMİ
    // --------------------------------------------------

    public void AddXP(int amount)
    {
        if (amount <= 0)
            return;

        // XP toplama sesi.
        KarakterSesiCal("xp_topla", pickupSoundVolume);

        int kazanilanXP = Mathf.RoundToInt(amount * xpCarpani);
        toplamPuan += Mathf.Max(0, kazanilanXP);

        while (toplamPuan >= sonrakiSeviyeXP)
        {
            toplamPuan -= sonrakiSeviyeXP;
            LevelUp();
        }

        if (xpSlider != null)
            xpSlider.value = toplamPuan;
    }

    public void PuanEkle(int miktar)
    {
        AddXP(miktar);
    }

    public void AddBlood(int amount)
    {
        if (amount <= 0)
            return;

        // Kan kazanma/toplama sesi.
        KarakterSesiCal("kan_topla", pickupSoundVolume);

        if (BloodManager.Instance != null)
        {
            BloodManager.Instance.bloodMultiplier = Mathf.Max(0.1f, kanCarpani);
            BloodManager.Instance.AddBlood(amount);
            return;
        }

        int kazanilan = Mathf.Max(1, Mathf.RoundToInt(amount * kanCarpani));
        currentBlood += kazanilan;
        UpdateBloodUI();

        if (GameManager.Instance != null)
            GameManager.Instance.RegisterGoldEarned(kazanilan);
    }

    public bool SpendBlood(int amount)
    {
        if (amount <= 0)
            return true;

        if (BloodManager.Instance != null)
            return BloodManager.Instance.SpendBlood(amount);

        if (currentBlood >= amount)
        {
            currentBlood -= amount;
            UpdateBloodUI();
            return true;
        }

        return false;
    }

    public void AddGold(int amount)
    {
        AddBlood(amount);
    }

    public bool SpendGold(int amount)
    {
        return SpendBlood(amount);
    }

    private void UpdateBloodUI()
    {
        if (BloodManager.Instance != null)
        {
            BloodManager.Instance.RefreshUI();
            return;
        }

        if (bloodText != null)
            bloodText.text = currentBlood.ToString();
    }

    private void LevelUp()
    {
        level++;

        // Seviye atlama sesi.
        KarakterSesiCal("seviye_atlama", levelUpSoundVolume);

        sonrakiSeviyeXP = Mathf.Min(
            1500,
            Mathf.RoundToInt(
                sonrakiSeviyeXP * Mathf.Clamp(xpSeviyeBuyumeCarpani, 1.05f, 1.4f)
            )
        );

        if (levelText != null)
            levelText.text = "LV. " + level;

        if (xpSlider != null)
        {
            xpSlider.maxValue = sonrakiSeviyeXP;
            xpSlider.value = toplamPuan;
        }

        if (upgradeManager != null)
            upgradeManager.MenuyuAcVeKartlariSec();

        RelentlessShopUI shopUI = FindFirstObjectByType<RelentlessShopUI>();
        if (shopUI != null)
            shopUI.RefreshAllUI();
    }

    // --------------------------------------------------
    // GİZMO
    // --------------------------------------------------

    private void OnDrawGizmosSelected()
    {
        Vector2 yon = MouseYonuAl();
        float aci = Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg;

        Gizmos.color = Color.cyan;
        Vector2 attackPoint = (Vector2)transform.position + yon * meleeOffset;

        Matrix4x4 eskiMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(
            attackPoint,
            Quaternion.Euler(0f, 0f, aci),
            Vector3.one
        );

        Gizmos.DrawWireCube(Vector3.zero, meleeBoxSize);
        Gizmos.matrix = eskiMatrix;
    }
}