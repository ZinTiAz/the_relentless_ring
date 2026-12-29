
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class TankEnemyAI : MonoBehaviour, IDamageable
{
    [Header("Tank Nitelikleri")]
    public float health = 180f;
    public float moveSpeed = 1.25f;
    public float attackCooldown = 1.8f;
    public float slamRadius = 1.60f;
    public Vector2 slamOffset = new Vector2(1.30f, -1.05f);
    public float slamHitDelay = 0.40f;
    public float slamRecoveryDelay = 0.55f;
    public float slamKnockback = 4.2f;
    public float cesetKalmaSuresi = 10f;
    public float knockbackLength = 0.08f;

    [Range(0f, 1f)]
    public float knockbackResistance = 0.85f;

    public int damage = 25;

    [Header("Dash -> Slam Ritim ve Denge")]
    public float dashSlamCooldown = 4.1f;
    public float dashTriggerRange = 4.4f;
    public float minDashDistance = 1.8f;
    public float slamStopDistance = 1.55f;
    public float dashWindup = 0.38f;
    public float dashSpeed = 10.2f;
    public float dashDuration = 0.27f;
    public float dashIzAraligi = 0.045f;
    public float dashIzSuresi = 0.14f;

    public Color dashIzRengi =
        new Color(0.42f, 0.49f, 0.58f, 0.28f);

    [Header("Saldýrý Zamanlamasý")]
    public float ilkDashGecikmeMin = 0.65f;
    public float ilkDashGecikmeMax = 1.45f;
    public float cooldownCarpaniMin = 0.90f;
    public float cooldownCarpaniMax = 1.15f;

    [Header("Dash Hazýrlýk Görseli")]
    public Color dashUyariRengi =
        new Color(0.72f, 0.78f, 0.86f, 1f);

    [Range(0f, 1f)]
    public float dashUyariRenkGucu = 0.32f;

    public float dashUyariBuyume = 1.035f;
    public float dashUyariSikisma = 0.96f;

    [Header("Düþük Can Öfke ve Sürü Ayrýlmasý")]
    public bool ofkeAktif = true;

    [Range(0.05f, 0.7f)]
    public float ofkeCanOrani = 0.30f;

    public float ofkeCooldownCarpani = 0.82f;
    public float ayrilmaMesafesi = 1.15f;
    public float ayrilmaGucu = 1.35f;

    // =========================================================
    // SESLER
    // =========================================================

    [Header("Sesler")]

    [Range(0f, 1f)]
    public float adimSesSeviyesi = 0.55f;

    [Range(0f, 1f)]
    public float nefesSesSeviyesi = 0.35f;

    [Range(0f, 1f)]
    public float saldiriHazirlikSesSeviyesi = 0.75f;

    [Range(0f, 1f)]
    public float dashSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float yereVurusSesSeviyesi = 0.95f;

    [Range(0f, 1f)]
    public float kukremeSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float hasarSesSeviyesi = 0.8f;

    [Range(0f, 1f)]
    public float olumSesSeviyesi = 0.95f;

    [Tooltip("Tankýn iki adýmý arasýndaki süre.")]
    public float adimSesAraligi = 0.62f;

    [Tooltip("Tankýn dinlenirken nefes sesi için minimum bekleme.")]
    public float nefesMinAraligi = 5f;

    [Tooltip("Tankýn dinlenirken nefes sesi için maksimum bekleme.")]
    public float nefesMaxAraligi = 8f;

    [Header("Görsel Geri Bildirim")]
    public bool varsayilanSagaBakiyor = true;
    public bool showSlamImpactWave = false;
    public float slamScreenShake = 0.12f;
    public int impactSortingOrder = 4;
    public bool kulEfektiIleSonme = true;

    [Range(0.5f, 1f)]
    public float olumKuculmeOrani = 0.90f;

    [Header("Ekonomi (Altýn ve XP)")]
    public int minGold = 3;
    public int maxGold = 6;
    public float xpDagilmaYaricapi = 0.40f;

    [Range(0f, 1f)]
    public float ekstraKristalSansi = 0.35f;

    [Header("Efektler")]
    public GameObject vurusEfektiPrefab;
    public GameObject xpKristaliPrefab;
    public GameObject hasarYazisiPrefab;
    public GameObject[] kanBirikintisiPrefablari;

    private Transform player;
    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;
    private Collider2D col;

    private LineRenderer impactWave;
    private Material impactWaveMat;

    private bool hasIsWalking;
    private bool hasHurt;
    private bool hasSlam;
    private bool hasIsDead;

    private float baslangicCani = 180f;
    private Vector3 temelOlcek = Vector3.one;
    private Color orijinalRenk = Color.white;

    private float knockbackCount;
    private float lastAttackTime;
    private float lastDashSlamTime = -999f;
    private float nextDashSlamTime;

    private bool isPerformingCombo;
    private bool isDead;

    private bool dashWarningActive;
    private bool hurtFlashActive;
    private float dashWarningAmount;

    // Ses zamanlayýcýlarý.
    private float sonrakiAdimSesiZamani;
    private float sonrakiNefesSesiZamani;
    private bool adimSesiAktif;
    private bool ofkeKukremesiCalindi;

    private Coroutine comboRoutine;
    private Coroutine flashRoutine;
    private Coroutine waveRoutine;
    private Coroutine shakeRoutine;
    private Coroutine corpseRoutine;

    private readonly Collider2D[] ayrilmaBuffer =
        new Collider2D[24];


    // =========================================================
    // SES SÝSTEMÝ
    // =========================================================

    private void SesCal(string sesAdi, float sesSeviyesi)
    {
        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySFX(
            sesAdi,
            sesSeviyesi
        );
    }


    private void AdimSesiniGuncelle(float hareketHizi)
    {
        bool yuruyor = hareketHizi > 0.15f;

        if (!yuruyor || isDead || isPerformingCombo)
        {
            adimSesiAktif = false;
            return;
        }

        if (!adimSesiAktif)
        {
            adimSesiAktif = true;

            sonrakiAdimSesiZamani =
                Time.time + Random.Range(0.05f, 0.20f);
        }

        if (Time.time < sonrakiAdimSesiZamani)
            return;

        SesCal(
            "tank_adim",
            adimSesSeviyesi
        );

        sonrakiAdimSesiZamani =
            Time.time +
            Mathf.Max(0.2f, adimSesAraligi) *
            Random.Range(0.88f, 1.12f);
    }


    private void NefesSesiniGuncelle()
    {
        if (
            isDead ||
            isPerformingCombo ||
            adimSesiAktif
        )
            return;

        if (Time.time < sonrakiNefesSesiZamani)
            return;

        SesCal(
            "tank_nefes",
            nefesSesSeviyesi
        );

        float minSure = Mathf.Max(
            1f,
            nefesMinAraligi
        );

        float maxSure = Mathf.Max(
            minSure,
            nefesMaxAraligi
        );

        sonrakiNefesSesiZamani =
            Time.time + Random.Range(minSure, maxSure);
    }


    private void HareketSesleriniDurdur()
    {
        adimSesiAktif = false;
    }


    // =========================================================
    // DALGA ÖLÇEKLEME
    // =========================================================

    public void DalgaOlcekle(
        float canCarpani,
        float hasarCarpani,
        float hizCarpani)
    {
        health *= Mathf.Max(0.05f, canCarpani);
        baslangicCani = Mathf.Max(1f, health);

        damage = Mathf.Max(
            1,
            Mathf.RoundToInt(
                damage * Mathf.Max(0.05f, hasarCarpani)
            )
        );

        moveSpeed *= Mathf.Max(0.05f, hizCarpani);
    }


    // =========================================================
    // BAÞLANGIÇ
    // =========================================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        sprite = GetComponentInChildren<SpriteRenderer>();

        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();

        col = GetComponent<Collider2D>();

        baslangicCani = Mathf.Max(1f, health);

        temelOlcek = transform.localScale;

        if (temelOlcek.sqrMagnitude < 0.0001f)
            temelOlcek = Vector3.one;

        if (sprite != null)
            orijinalRenk = sprite.color;

        if (rb != null)
        {
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        CacheAnimatorParameters();
    }


    private void Start()
    {
        OyuncuyuBul();

        // Her tank oyuna ayný saldýrý zamanlamasýyla baþlamasýn.
        nextDashSlamTime = Time.time + Random.Range(
            ilkDashGecikmeMin,
            ilkDashGecikmeMax
        );

        // Ayak ve nefes seslerinin ilk zamanlarýný farklýlaþtýr.
        sonrakiAdimSesiZamani =
            Time.time + Random.Range(0.1f, 0.4f);

        sonrakiNefesSesiZamani =
            Time.time + Random.Range(2f, 4f);

        if (showSlamImpactWave)
            SetupImpactWave();
    }


    private void OyuncuyuBul()
    {
        if (player != null)
            return;

        GameObject p =
            GameObject.FindGameObjectWithTag("Player");

        if (p != null)
            player = p.transform;
    }


    private void CacheAnimatorParameters()
    {
        hasIsWalking = false;
        hasHurt = false;
        hasSlam = false;
        hasIsDead = false;

        if (
            anim == null ||
            anim.runtimeAnimatorController == null
        )
        {
            return;
        }

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (
                param.name == "IsWalking" &&
                param.type == AnimatorControllerParameterType.Bool
            )
            {
                hasIsWalking = true;
            }
            else if (
                param.name == "Hurt" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
            {
                hasHurt = true;
            }
            else if (
                param.name == "Slam" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
            {
                hasSlam = true;
            }
            else if (
                param.name == "isDead" &&
                param.type == AnimatorControllerParameterType.Bool
            )
            {
                hasIsDead = true;
            }
        }
    }


    // =========================================================
    // TEMEL DAVRANIÞLAR
    // =========================================================

    private float AktifDashSlamCooldown()
    {
        if (
            ofkeAktif &&
            health <= baslangicCani * ofkeCanOrani
        )
        {
            return dashSlamCooldown * ofkeCooldownCarpani;
        }

        return dashSlamCooldown;
    }


    private float GetFacingSign()
    {
        if (sprite == null)
            return 1f;

        bool solaBakiyor = varsayilanSagaBakiyor
            ? sprite.flipX
            : !sprite.flipX;

        return solaBakiyor ? -1f : 1f;
    }


    private void FaceDirection(Vector2 direction)
    {
        if (sprite == null)
            return;

        if (direction.x > 0.05f)
            sprite.flipX = !varsayilanSagaBakiyor;
        else if (direction.x < -0.05f)
            sprite.flipX = varsayilanSagaBakiyor;
    }


    private void FaceTarget(float targetX)
    {
        float dx = targetX - transform.position.x;

        FaceDirection(new Vector2(dx, 0f));
    }


    private Vector3 GetSlamCenter(float facingSign)
    {
        return transform.position +
               new Vector3(
                   slamOffset.x * facingSign,
                   slamOffset.y,
                   0f
               );
    }


    private bool CanStartDashSlam()
    {
        if (player == null)
            return false;

        if (Time.time < nextDashSlamTime)
            return false;

        float distToPlayer = Vector2.Distance(
            transform.position,
            player.position
        );

        return distToPlayer <= dashTriggerRange;
    }


    private void ScheduleNextDashSlam()
    {
        float cooldown = AktifDashSlamCooldown();

        float randomMultiplier = Random.Range(
            cooldownCarpaniMin,
            cooldownCarpaniMax
        );

        nextDashSlamTime =
            Time.time + cooldown * randomMultiplier;
    }


    private Vector2 HesaplaAyrilma()
    {
        if (
            ayrilmaMesafesi <= 0.01f ||
            ayrilmaGucu <= 0.01f
        )
        {
            return Vector2.zero;
        }

        int yakinSayisi = Physics2D.OverlapCircleNonAlloc(
            transform.position,
            ayrilmaMesafesi,
            ayrilmaBuffer
        );

        if (yakinSayisi <= 1)
            return Vector2.zero;

        Vector2 itme = Vector2.zero;
        int komsuSayisi = 0;

        for (int i = 0; i < yakinSayisi; i++)
        {
            Collider2D yakin = ayrilmaBuffer[i];

            if (
                yakin == null ||
                !yakin.enabled ||
                yakin.gameObject == gameObject
            )
            {
                continue;
            }

            IDamageable damageable =
                yakin.GetComponentInParent<IDamageable>();

            if (damageable == null)
                damageable = yakin.GetComponent<IDamageable>();

            if (damageable == null)
                continue;

            Vector2 fark =
                (Vector2)(transform.position - yakin.transform.position);

            float mesafe = fark.magnitude;

            if (
                mesafe > 0.001f &&
                mesafe < ayrilmaMesafesi
            )
            {
                itme += (fark / mesafe) *
                        (1f - mesafe / ayrilmaMesafesi);

                komsuSayisi++;
            }
        }

        if (komsuSayisi == 0)
            return Vector2.zero;

        return (itme / komsuSayisi) * ayrilmaGucu;
    }


    // =========================================================
    // SLAM DALGASI
    // =========================================================

    private void SetupImpactWave()
    {
        GameObject waveObj =
            new GameObject("SlamImpactWave");

        waveObj.transform.SetParent(transform, false);

        impactWave = waveObj.AddComponent<LineRenderer>();

        impactWave.useWorldSpace = true;
        impactWave.loop = true;
        impactWave.positionCount = 36;
        impactWave.startWidth = 0.035f;
        impactWave.endWidth = 0.035f;
        impactWave.sortingOrder = impactSortingOrder;

        if (
            sprite != null &&
            sprite.sharedMaterial != null
        )
        {
            impactWaveMat =
                new Material(sprite.sharedMaterial);

            impactWave.sharedMaterial = impactWaveMat;
        }

        impactWave.enabled = false;
    }


    private IEnumerator PlayImpactWave(
        Vector3 center,
        float maxRadius)
    {
        if (impactWave == null || isDead)
        {
            waveRoutine = null;
            yield break;
        }

        impactWave.enabled = true;

        float duration = 0.14f;
        float elapsed = 0f;

        while (
            elapsed < duration &&
            !isDead &&
            impactWave != null
        )
        {
            if (Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    elapsed / duration
                );

                float r = Mathf.Lerp(
                    maxRadius * 0.3f,
                    maxRadius,
                    t
                );

                float alpha = Mathf.Lerp(0.35f, 0f, t);

                Color c = new Color(
                    0.55f,
                    0.63f,
                    0.72f,
                    alpha
                );

                impactWave.startColor = c;
                impactWave.endColor = c;

                impactWave.startWidth =
                    Mathf.Lerp(0.04f, 0.012f, t);

                impactWave.endWidth =
                    impactWave.startWidth;

                int count = impactWave.positionCount;
                float step = Mathf.PI * 2f / count;

                for (int i = 0; i < count; i++)
                {
                    float angle = i * step;

                    float x =
                        center.x + Mathf.Cos(angle) * r;

                    float y =
                        center.y + Mathf.Sin(angle) * r * 0.4f;

                    impactWave.SetPosition(
                        i,
                        new Vector3(x, y, 0f)
                    );
                }
            }

            yield return null;
        }

        if (impactWave != null)
            impactWave.enabled = false;

        waveRoutine = null;
    }


    // =========================================================
    // ANA UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
            return;

        if (isPerformingCombo)
        {
            HareketSesleriniDurdur();
            UpdateMoveAnim(0f);
            return;
        }

        if (knockbackCount > 0f)
        {
            knockbackCount -= Time.deltaTime;
            HareketSesleriniDurdur();
            NefesSesiniGuncelle();
            UpdateMoveAnim(0f);
            return;
        }

        if (player == null)
            OyuncuyuBul();

        if (player == null)
        {
            SetVelocity(Vector2.zero);
            HareketSesleriniDurdur();
            NefesSesiniGuncelle();
            UpdateMoveAnim(0f);
            return;
        }

        FaceTarget(player.position.x);

        if (CanStartDashSlam())
        {
            if (comboRoutine != null)
                StopCoroutine(comboRoutine);

            comboRoutine =
                StartCoroutine(DashThenSlamRoutine());

            HareketSesleriniDurdur();
            return;
        }

        Vector2 dir =
            ((Vector2)player.position -
             (Vector2)transform.position).normalized;

        float currentSpeed =
            Time.time < lastDashSlamTime +
            AktifDashSlamCooldown() * 0.25f
                ? moveSpeed * 0.5f
                : moveSpeed;

        Vector2 vel =
            (dir * currentSpeed) + HesaplaAyrilma();

        SetVelocity(vel);

        UpdateMoveAnim(vel.magnitude);

        // Yürürken adým, dururken nefes sesi.
        AdimSesiniGuncelle(vel.magnitude);

        NefesSesiniGuncelle();
    }


    // =========================================================
    // DASH HAZIRLIK GÖRSELÝ
    // =========================================================

    private void UpdateDashWarning(float progress)
    {
        if (isDead)
            return;

        dashWarningActive = true;

        // Hazýrlýk sýrasýnda iki hafif nabýz.
        float pulse = 0.5f +
            0.5f * Mathf.Sin(progress * Mathf.PI * 4f);

        dashWarningAmount =
            dashUyariRenkGucu *
            Mathf.Lerp(0.55f, 1f, pulse);

        ApplySpriteFeedbackColor();

        float scaleX = Mathf.Lerp(
            1f,
            dashUyariBuyume,
            pulse
        );

        float scaleY = Mathf.Lerp(
            1f,
            dashUyariSikisma,
            pulse
        );

        transform.localScale = Vector3.Scale(
            temelOlcek,
            new Vector3(scaleX, scaleY, 1f)
        );
    }


    private void ClearDashWarning()
    {
        dashWarningActive = false;
        dashWarningAmount = 0f;

        if (!isDead)
            transform.localScale = temelOlcek;

        ApplySpriteFeedbackColor();
    }


    private void ApplySpriteFeedbackColor()
    {
        if (sprite == null)
            return;

        if (hurtFlashActive)
        {
            sprite.color = new Color(
                1f,
                0.55f,
                0.55f,
                orijinalRenk.a
            );
        }
        else if (dashWarningActive)
        {
            sprite.color = Color.Lerp(
                orijinalRenk,
                dashUyariRengi,
                dashWarningAmount
            );
        }
        else
        {
            sprite.color = orijinalRenk;
        }
    }


    private void KomboyuBitir()
    {
        if (!isDead)
        {
            isPerformingCombo = false;
            ClearDashWarning();
        }

        comboRoutine = null;
    }


    // =========================================================
    // DASH + SLAM KOMBOSU
    // =========================================================

    private IEnumerator DashThenSlamRoutine()
    {
        isPerformingCombo = true;

        lastDashSlamTime = Time.time;
        lastAttackTime = Time.time;

        ScheduleNextDashSlam();

        SetVelocity(Vector2.zero);
        UpdateMoveAnim(0f);

        // Saldýrý hazýrlýk sesi.
        SesCal(
            "tank_saldiri_hazirlik",
            saldiriHazirlikSesSeviyesi
        );

        // Dash yönü hazýrlýðýn baþýnda belirlenir.
        // Oyuncu son anda yön deðiþtirerek saldýrýdan kaçabilir.
        Vector2 dashDir =
            Vector2.right * GetFacingSign();

        if (player != null)
        {
            Vector2 toPlayer =
                (Vector2)player.position -
                (Vector2)transform.position;

            if (toPlayer.sqrMagnitude > 0.01f)
                dashDir = toPlayer.normalized;
        }

        FaceDirection(dashDir);

        if (dashDir.sqrMagnitude > 0.001f)
            dashDir.Normalize();

        float lockedFacing = GetFacingSign();

        // Dash öncesi okunabilir hazýrlýk.
        float windupDuration = Mathf.Max(0f, dashWindup);
        float windupTimer = 0f;

        while (
            windupTimer < windupDuration &&
            !isDead
        )
        {
            if (Time.timeScale > 0f)
            {
                windupTimer += Time.deltaTime;

                float progress = Mathf.Clamp01(
                    windupTimer /
                    Mathf.Max(0.001f, windupDuration)
                );

                UpdateDashWarning(progress);
            }

            yield return null;
        }

        ClearDashWarning();

        if (isDead)
        {
            KomboyuBitir();
            yield break;
        }

        float distToPlayer = player != null
            ? Vector2.Distance(
                transform.position,
                player.position
            )
            : 0f;

        float activeDuration =
            distToPlayer < minDashDistance
                ? dashDuration * 0.35f
                : dashDuration;

        float dashTimer = 0f;
        float izTimer = 0f;

        if (
            dashSpeed > 0f &&
            activeDuration > 0f
        )
        {
            // Dash baþladýðýnda ses.
            SesCal(
                "tank_ani_dash",
                dashSesSeviyesi
            );

            DashIziOlustur(dashIzRengi);
        }

        // Yön dash boyunca sabit kalýr.
        while (
            dashTimer < activeDuration &&
            !isDead
        )
        {
            if (
                player != null &&
                Vector2.Distance(
                    transform.position,
                    player.position
                ) <= slamStopDistance
            )
            {
                break;
            }

            if (Time.timeScale > 0f)
            {
                SetVelocity(dashDir * dashSpeed);

                dashTimer += Time.deltaTime;
                izTimer += Time.deltaTime;

                if (izTimer >= dashIzAraligi)
                {
                    izTimer = 0f;
                    DashIziOlustur(dashIzRengi);
                }
            }

            yield return null;
        }

        SetVelocity(Vector2.zero);

        if (isDead)
        {
            KomboyuBitir();
            yield break;
        }

        // Slam yönü, dash için kilitlenen yönle ayný kalýr.
        if (lockedFacing != 0f)
        {
            FaceDirection(
                new Vector2(lockedFacing, 0f)
            );
        }

        if (anim != null && hasSlam)
        {
            anim.SetTrigger("Slam");
            anim.Update(0f);
        }

        if (slamHitDelay > 0f)
        {
            yield return new WaitForSeconds(slamHitDelay);

            if (isDead)
            {
                KomboyuBitir();
                yield break;
            }
        }

        Vector3 hitCenter =
            GetSlamCenter(lockedFacing);

        // Tank yere vurduðu anda ses.
        SesCal(
            "tank_yere_vurus",
            yereVurusSesSeviyesi
        );

        if (showSlamImpactWave)
        {
            if (waveRoutine != null)
                StopCoroutine(waveRoutine);

            waveRoutine = StartCoroutine(
                PlayImpactWave(hitCenter, slamRadius)
            );
        }

        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                hitCenter,
                Quaternion.identity
            );
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.FerahlamaTepkisi(0.16f);

        if (
            slamScreenShake > 0f &&
            Camera.main != null
        )
        {
            if (shakeRoutine != null)
                StopCoroutine(shakeRoutine);

            shakeRoutine = StartCoroutine(
                ShakeCamera(slamScreenShake, 0.14f)
            );
        }

        if (player != null)
        {
            Vector2 toPlayer =
                (Vector2)player.position -
                (Vector2)transform.position;

            bool isInFront =
                lockedFacing > 0f
                    ? toPlayer.x >= -0.3f
                    : toPlayer.x <= 0.3f;

            float distToHitCenter =
                Vector2.Distance(
                    hitCenter,
                    player.position
                );

            if (
                isInFront &&
                distToHitCenter <= slamRadius
            )
            {
                Vector2 pushDir =
                    (Vector2)player.position -
                    (Vector2)hitCenter;

                if (pushDir.sqrMagnitude < 0.001f)
                {
                    pushDir = new Vector2(
                        lockedFacing,
                        0.25f
                    );
                }

                Vector2 knockVel =
                    pushDir.normalized * slamKnockback;

                IDamageable dmg =
                    player.GetComponentInParent<IDamageable>();

                if (dmg == null)
                    dmg = player.GetComponent<IDamageable>();

                if (dmg != null)
                {
                    dmg.TakeDamage(damage, knockVel);
                }
                else
                {
                    PlayerMovement pScript =
                        player.GetComponentInParent<PlayerMovement>();

                    if (pScript == null)
                    {
                        pScript =
                            player.GetComponent<PlayerMovement>();
                    }

                    if (pScript != null)
                        pScript.TakeDamage(damage);

                    Rigidbody2D pRb =
                        player.GetComponentInParent<Rigidbody2D>();

                    if (pRb == null)
                        pRb = player.GetComponent<Rigidbody2D>();

                    if (
                        pRb != null &&
                        slamKnockback > 0.01f
                    )
                    {
#if UNITY_6000_0_OR_NEWER
                        pRb.linearVelocity += knockVel;
#else
                        pRb.velocity += knockVel;
#endif
                    }
                }
            }
        }

        if (slamRecoveryDelay > 0f && !isDead)
            yield return new WaitForSeconds(slamRecoveryDelay);

        KomboyuBitir();
    }


    // =========================================================
    // DASH ÝZLERÝ
    // =========================================================

    private void DashIziOlustur(Color renk)
    {
        if (
            isDead ||
            sprite == null ||
            sprite.sprite == null
        )
        {
            return;
        }

        GameObject iz =
            new GameObject("Tank_DashIzi");

        iz.transform.position = transform.position;
        iz.transform.rotation = transform.rotation;
        iz.transform.localScale = transform.localScale;

        SpriteRenderer sr =
            iz.AddComponent<SpriteRenderer>();

        sr.sprite = sprite.sprite;
        sr.flipX = sprite.flipX;
        sr.sortingLayerID = sprite.sortingLayerID;

        sr.sortingOrder =
            Mathf.Max(0, sprite.sortingOrder - 1);

        sr.color = renk;

        StartCoroutine(
            IzSondur(sr, dashIzSuresi)
        );
    }


    private IEnumerator IzSondur(
        SpriteRenderer sr,
        float sure)
    {
        if (sr == null)
            yield break;

        float t = 0f;
        Color baslangic = sr.color;

        while (t < sure && sr != null)
        {
            if (Time.timeScale > 0f)
            {
                t += Time.deltaTime;

                float a = Mathf.Lerp(
                    baslangic.a,
                    0f,
                    t / Mathf.Max(0.001f, sure)
                );

                sr.color = new Color(
                    baslangic.r,
                    baslangic.g,
                    baslangic.b,
                    a
                );
            }

            yield return null;
        }

        if (sr != null)
            Destroy(sr.gameObject);
    }


    // =========================================================
    // KAMERA SARSINTISI
    // =========================================================

    private IEnumerator ShakeCamera(
        float magnitude,
        float duration)
    {
        Camera cam = Camera.main;

        if (cam == null)
        {
            shakeRoutine = null;
            yield break;
        }

        Transform camTrans = cam.transform;
        Vector3 startPos = camTrans.localPosition;

        float elapsed = 0f;

        while (
            elapsed < duration &&
            camTrans != null
        )
        {
            if (Time.timeScale > 0f)
            {
                float x =
                    Random.Range(-1f, 1f) * magnitude;

                float y =
                    Random.Range(-1f, 1f) * magnitude;

                camTrans.localPosition =
                    startPos + new Vector3(x, y, 0f);

                elapsed += Time.deltaTime;
            }

            yield return null;
        }

        if (camTrans != null)
            camTrans.localPosition = startPos;

        shakeRoutine = null;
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
        if (isDead || amount <= 0f)
            return;

        health -= amount;

        knockbackCount =
            Mathf.Max(0f, knockbackLength);

        Vector2 uygulananKuvvet =
            knockbackDir *
            5f *
            (1f - knockbackResistance);

        if (uygulananKuvvet.sqrMagnitude > 0.001f)
            SetVelocity(uygulananKuvvet);

        if (hasarYazisiPrefab != null)
        {
            Vector3 yaziPozisyonu =
                transform.position +
                new Vector3(0f, -1.5f, 0f);

            GameObject yaziObj = Instantiate(
                hasarYazisiPrefab,
                yaziPozisyonu,
                Quaternion.identity
            );

            FloatingText ft =
                yaziObj.GetComponent<FloatingText>();

            if (ft != null)
                ft.Kurulum(Mathf.RoundToInt(amount));
        }

        if (
            anim != null &&
            !isPerformingCombo &&
            hasHurt
        )
        {
            anim.SetTrigger("Hurt");
            anim.Update(0f);
        }

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(FlashWhite());

        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                transform.position,
                Quaternion.identity
            );
        }

        // Ölümcül darbede hasar sesi yerine ölüm sesi çalacak.
        if (health <= 0f)
        {
            Die();
            return;
        }

        // Ölümcül olmayan hasar sesi.
        SesCal(
            "tank_hasar",
            hasarSesSeviyesi
        );

        // Can ilk kez öfke eþiðinin altýna düþtüðünde kükreme.
        if (
            ofkeAktif &&
            !ofkeKukremesiCalindi &&
            health <= baslangicCani * ofkeCanOrani
        )
        {
            ofkeKukremesiCalindi = true;

            SesCal(
                "tank_kukreme",
                kukremeSesSeviyesi
            );
        }
    }


    private IEnumerator FlashWhite()
    {
        if (sprite == null)
        {
            flashRoutine = null;
            yield break;
        }

        hurtFlashActive = true;

        ApplySpriteFeedbackColor();

        yield return new WaitForSeconds(0.1f);

        hurtFlashActive = false;

        ApplySpriteFeedbackColor();

        flashRoutine = null;
    }


    // =========================================================
    // ÖLÜM
    // =========================================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        // Ölüm sesi sadece bir kez.
        SesCal(
            "tank_olum",
            olumSesSeviyesi
        );

        HareketSesleriniDurdur();

        gameObject.tag = "Untagged";

        isPerformingCombo = false;

        dashWarningActive = false;
        hurtFlashActive = false;

        if (comboRoutine != null)
        {
            StopCoroutine(comboRoutine);
            comboRoutine = null;
        }

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (waveRoutine != null)
        {
            StopCoroutine(waveRoutine);
            waveRoutine = null;
        }

        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
            shakeRoutine = null;
        }

        if (impactWave != null)
            impactWave.enabled = false;

        transform.localScale = temelOlcek;

        if (sprite != null)
        {
            sprite.color = orijinalRenk;

            sprite.sortingOrder =
                Mathf.Max(0, sprite.sortingOrder - 2);
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.FerahlamaTepkisi(0.22f);

        WaveManager waveManager =
            FindFirstObjectByType<WaveManager>();

        if (waveManager != null)
            waveManager.EnemyDied();

        if (GameManager.Instance != null)
            GameManager.Instance.AddKill();

        if (player == null)
            OyuncuyuBul();

        if (player != null)
        {
            PlayerMovement pScript =
                player.GetComponentInParent<PlayerMovement>();

            if (pScript == null)
                pScript = player.GetComponent<PlayerMovement>();

            if (pScript != null)
            {
                int verilecekAltin =
                    Random.Range(minGold, maxGold + 1);

                pScript.AddGold(verilecekAltin);
            }
        }

        SetVelocity(Vector2.zero);

        if (rb != null)
            rb.bodyType = RigidbodyType2D.Static;

        if (col != null)
            col.enabled = false;

        if (anim != null)
        {
            if (hasIsWalking)
                anim.SetBool("IsWalking", false);

            if (hasIsDead)
                anim.SetBool("isDead", true);

            anim.Update(0f);
        }

        if (
            kanBirikintisiPrefablari != null &&
            kanBirikintisiPrefablari.Length > 0
        )
        {
            int rastgeleIndex = Random.Range(
                0,
                kanBirikintisiPrefablari.Length
            );

            if (kanBirikintisiPrefablari[rastgeleIndex] != null)
            {
                Instantiate(
                    kanBirikintisiPrefablari[rastgeleIndex],
                    transform.position,
                    Quaternion.identity
                );
            }
        }

        if (xpKristaliPrefab != null)
        {
            Vector2 offset1 =
                Random.insideUnitCircle *
                xpDagilmaYaricapi;

            Instantiate(
                xpKristaliPrefab,
                transform.position +
                new Vector3(offset1.x, offset1.y, 0f),
                Quaternion.identity
            );

            Vector2 offset2 =
                Random.insideUnitCircle *
                xpDagilmaYaricapi;

            Instantiate(
                xpKristaliPrefab,
                transform.position +
                new Vector3(offset2.x, offset2.y, 0f),
                Quaternion.identity
            );

            if (Random.value < ekstraKristalSansi)
            {
                Vector2 extraOffset =
                    Random.insideUnitCircle *
                    xpDagilmaYaricapi;

                Instantiate(
                    xpKristaliPrefab,
                    transform.position +
                    new Vector3(
                        extraOffset.x,
                        extraOffset.y,
                        0f
                    ),
                    Quaternion.identity
                );
            }
        }

        float kalmaSuresi =
            Mathf.Max(0.2f, cesetKalmaSuresi);

        if (corpseRoutine != null)
            StopCoroutine(corpseRoutine);

        corpseRoutine =
            StartCoroutine(
                CesetBekleVeYokEt(kalmaSuresi)
            );
    }


    private IEnumerator CesetBekleVeYokEt(
        float toplamSure)
    {
        float sonikSn =
            Mathf.Min(2.0f, toplamSure * 0.25f);

        float beklemeSuresi =
            Mathf.Max(0f, toplamSure - sonikSn);

        if (beklemeSuresi > 0f)
            yield return new WaitForSeconds(beklemeSuresi);

        if (sprite != null && sonikSn > 0.01f)
        {
            float t = 0f;
            Color baslangic = sprite.color;

            Vector3 hedefOlcek =
                temelOlcek * olumKuculmeOrani;

            Color hedefRenk = kulEfektiIleSonme
                ? new Color(0.18f, 0.18f, 0.20f, 0f)
                : new Color(
                    baslangic.r,
                    baslangic.g,
                    baslangic.b,
                    0f
                );

            while (t < sonikSn && sprite != null)
            {
                if (Time.timeScale > 0f)
                {
                    t += Time.deltaTime;

                    float oran =
                        Mathf.Clamp01(t / sonikSn);

                    sprite.color = Color.Lerp(
                        baslangic,
                        hedefRenk,
                        oran
                    );

                    transform.localScale = Vector3.Lerp(
                        temelOlcek,
                        hedefOlcek,
                        oran
                    );
                }

                yield return null;
            }
        }

        corpseRoutine = null;

        if (gameObject != null)
            Destroy(gameObject);
    }


    // =========================================================
    // TEMÝZLÝK
    // =========================================================

    private void OnDestroy()
    {
        isDead = true;

        if (comboRoutine != null)
        {
            StopCoroutine(comboRoutine);
            comboRoutine = null;
        }

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (waveRoutine != null)
        {
            StopCoroutine(waveRoutine);
            waveRoutine = null;
        }

        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
            shakeRoutine = null;
        }

        if (corpseRoutine != null)
        {
            StopCoroutine(corpseRoutine);
            corpseRoutine = null;
        }

        if (impactWaveMat != null)
        {
            Destroy(impactWaveMat);
            impactWaveMat = null;
        }
    }


    // =========================================================
    // ÇARPIÞMA VE HASAR
    // =========================================================

    private bool IsPlayerObject(Transform target)
    {
        Transform current = target;

        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;

            current = current.parent;
        }

        return false;
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        if (
            isDead ||
            isPerformingCombo ||
            collision == null
        )
            return;

        if (!IsPlayerObject(collision.transform))
            return;

        if (Time.time <= lastAttackTime + attackCooldown)
            return;

        lastAttackTime = Time.time;

        IDamageable dmg =
            collision.gameObject.GetComponentInParent<IDamageable>();

        if (dmg == null)
        {
            dmg =
                collision.gameObject.GetComponent<IDamageable>();
        }

        if (dmg != null)
        {
            dmg.TakeDamage(damage);
        }
        else
        {
            PlayerMovement pScript =
                collision.gameObject.GetComponentInParent<PlayerMovement>();

            if (pScript == null)
            {
                pScript =
                    collision.gameObject.GetComponent<PlayerMovement>();
            }

            if (pScript != null)
                pScript.TakeDamage(damage);
        }
    }


    // =========================================================
    // HAREKET VE ANÝMASYON
    // =========================================================

    private void SetVelocity(Vector2 vel)
    {
        if (rb == null)
            return;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = vel;
#else
        rb.velocity = vel;
#endif
    }


    private void UpdateMoveAnim(float currentSpeed)
    {
        if (anim == null || !hasIsWalking)
            return;

        anim.SetBool(
            "IsWalking",
            currentSpeed > 0.05f
        );
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color =
            new Color(0.55f, 0.65f, 0.78f, 0.40f);

        Gizmos.DrawWireSphere(
            transform.position,
            dashTriggerRange
        );

        float sign = 1f;

        SpriteRenderer currentSprite = sprite;

        if (currentSprite == null)
            currentSprite =
                GetComponentInChildren<SpriteRenderer>();

        if (currentSprite != null)
        {
            bool solaBakiyor = varsayilanSagaBakiyor
                ? currentSprite.flipX
                : !currentSprite.flipX;

            sign = solaBakiyor ? -1f : 1f;
        }

        Vector3 hitCenter =
            transform.position +
            new Vector3(
                slamOffset.x * sign,
                slamOffset.y,
                0f
            );

        Gizmos.color =
            new Color(0.65f, 0.72f, 0.82f, 0.75f);

        Gizmos.DrawWireSphere(
            hitCenter,
            slamRadius
        );
    }
}
