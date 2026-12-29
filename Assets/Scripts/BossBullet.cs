using UnityEngine;

public enum BossBulletMovement
{
    Straight,
    Homing,
    Curved,
    SineWave,
    Accelerating,
    Mine,
    ZigZag,
    Drift,
    Orbit,
    Jitter,
    Boomerang,
    HomingWave,
    Wander,
    Ricochet,
    Grow,
    SlowHeavy
}

public enum BossBulletShape
{
    Orb,
    Needle,
    Shard,
    Heavy,
    Mine,
    Wisp,
    Crescent,
    Thorn,
    BloodDrop,
    Core,
    Barb,
    Comet,
    Diamond,
    Fang,
    Ring,
    Cross,
    Star,
    Capsule,
    SplitCrystal,
    Eye,
    Hook,
    Saw,
    Flame
}

public enum BossBulletPalette
{
    Blood,
    Obsidian,
    Wine,
    Soot,
    Vein
}

/// <summary>
/// Final boss projectile. Supports straight, limited homing and curved movement,
/// organic layered dark-red/black visuals, and delayed fragment bursts.
/// Keeps the old public damage field for prefab compatibility.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class BossBullet : MonoBehaviour
{
    [Header("Eski prefab uyumluluðu")]
    public float damage = 15f;

    [Header("Varsayýlan hareket")]
    public float speed = 6f;
    public float lifeTime = 7f;

    [Header("Mermi Sesleri")]
    public string impactSound = "finalboss_mermi_isabet";
    public string burstSound = "finalboss_mermi_patlama";
    public string fragmentationSound = "finalboss_mermi_parcalanma";
    public string ricochetSound = "finalboss_mermi_sekme";

    [Range(0f, 1f)] public float impactSoundVolume = 0.65f;
    [Range(0f, 1f)] public float burstSoundVolume = 0.9f;
    [Range(0f, 1f)] public float fragmentationSoundVolume = 0.7f;
    [Range(0f, 1f)] public float ricochetSoundVolume = 0.5f;

    [Tooltip("Ayný anda çarpan mermilerin çarpma seslerinin üst üste binmesini sýnýrlar.")]
    public float impactSoundInterval = 0.09f;

    [Tooltip("Patlama seslerinin tekrar aralýðý.")]
    public float burstSoundInterval = 0.12f;

    [Tooltip("Parçalanma seslerinin tekrar aralýðý.")]
    public float fragmentationSoundInterval = 0.12f;

    [Tooltip("Sekme seslerinin tekrar aralýðý.")]
    public float ricochetSoundInterval = 0.10f;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private SpriteRenderer bleedRenderer;
    private CircleCollider2D circleCollider;
    private TrailRenderer trail;
    private TrailRenderer innerTrail;

    private bool useRicochetBounds;
    private Vector2 ricochetArenaMin = new Vector2(-12.5f, -7.8f);
    private Vector2 ricochetArenaMax = new Vector2(12.5f, 7.8f);
    private float ricochetPadding = 0.42f;

    private Transform target;
    private GameObject sourcePrefab;
    private Vector2 direction = Vector2.right;
    private Vector2 launchDirection = Vector2.right;
    private Vector2 launchPerpendicular = Vector2.up;
    private Vector2 launchPosition;
    private Vector2 orbitCenter;
    private Vector2 wanderTarget;
    private Vector3 originalScale = Vector3.one;
    private Color baseSpriteColor = Color.white;
    private Color baseBleedColor = Color.white;

    private BossBulletMovement movement = BossBulletMovement.Straight;
    private BossBulletShape shape = BossBulletShape.Orb;
    private BossBulletPalette palette = BossBulletPalette.Blood;

    private float turnRate = 100f;
    private float trackingDuration = 1.1f;
    private float age;
    private float sizeMultiplier = 1f;
    private float curveSign = 1f;
    private float movementStrength = 0.36f;
    private float movementFrequency = 2.2f;
    private float orbitRadius;
    private float orbitAngle;
    private float orbitDuration = 2.0f;
    private float wanderRetargetAt;
    private float initialSizeMultiplier = 1f;
    private float maximumSizeMultiplier = 1.75f;
    private float mineFlashStart;
    private int wallBounceCount;
    private int maximumWallBounces = 3;
    private bool orbitReleased;
    private bool isBurstVisual;
    private float burstVisualAge;
    private float burstVisualDuration = 0.28f;
    private float burstVisualSizeStart;
    private bool burstOnEnd;
    private int burstCount = 8;
    private bool configured;
    private bool consumed;

    private static readonly Sprite[,,] SpriteCache = new Sprite[5, 6, 24];
    private static Material sharedTrailMaterial;
    private static float nextSecondaryVolleyTime = -1f;
    private static float nextOrbitVolleyTime = -1f;
    private static int secondaryVolleyIndex = -1;
    private static bool spawningSecondaryVolley;
    private static Transform cachedBossTransform;

    // Ayný frame içinde birden fazla merminin ses spamini engeller.
    private static float nextImpactSoundTime;
    private static float nextBurstSoundTime;
    private static float nextFragmentationSoundTime;
    private static float nextRicochetSoundTime;

    private void Awake()
    {
        CacheComponents();
        originalScale = transform.localScale;
    }

    private void Start()
    {
        if (!configured)
        {
            direction = body != null && body.linearVelocity.sqrMagnitude > 0.001f
                ? body.linearVelocity.normalized
                : (Vector2)transform.right;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.right;

            launchDirection = direction;
            launchPerpendicular = new Vector2(-direction.y, direction.x);
            ConfigureVisuals();
            if (body != null)
                body.linearVelocity = direction * Mathf.Max(0.1f, speed);
        }
    }

    // --------------------------------------------------
    // SES
    // --------------------------------------------------

    private void PlayLimitedSound(
        string soundName,
        float volume,
        ref float nextAllowedTime,
        float repeatInterval)
    {
        if (string.IsNullOrEmpty(soundName))
            return;

        if (AudioManager.Instance == null)
            return;

        if (Time.time < nextAllowedTime)
            return;

        AudioManager.Instance.PlaySFX(
            soundName,
            Mathf.Clamp01(volume)
        );

        nextAllowedTime = Time.time + Mathf.Max(0.02f, repeatInterval);
    }

    private void PlayImpactSound()
    {
        PlayLimitedSound(
            impactSound,
            impactSoundVolume,
            ref nextImpactSoundTime,
            impactSoundInterval
        );
    }

    private void PlayBurstSound()
    {
        PlayLimitedSound(
            burstSound,
            burstSoundVolume,
            ref nextBurstSoundTime,
            burstSoundInterval
        );
    }

    private void PlayFragmentationSound()
    {
        PlayLimitedSound(
            fragmentationSound,
            fragmentationSoundVolume,
            ref nextFragmentationSoundTime,
            fragmentationSoundInterval
        );
    }

    private void PlayRicochetSound()
    {
        PlayLimitedSound(
            ricochetSound,
            ricochetSoundVolume,
            ref nextRicochetSoundTime,
            ricochetSoundInterval
        );
    }

    private void CacheComponents()
    {
        if (body == null)
            body = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (circleCollider == null)
            circleCollider = GetComponent<CircleCollider2D>();

        if (body != null)
        {
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        if (circleCollider == null && GetComponent<Collider2D>() == null)
        {
            circleCollider = gameObject.AddComponent<CircleCollider2D>();
            circleCollider.isTrigger = true;
            circleCollider.radius = 0.42f;
        }
    }

    /// <summary>
    /// Called by FinalBossAI after the prefab is instantiated.
    /// </summary>
    public void Configure(
        Transform playerTarget,
        Vector2 launchDirection,
        float launchSpeed,
        float hitDamage,
        float visualScale,
        BossBulletMovement movementType,
        BossBulletPalette visualPalette,
        float steeringDegreesPerSecond,
        float steeringDuration,
        float maximumLifetime,
        bool splitWhenFinished,
        int fragmentCount,
        GameObject projectilePrefab,
        BossBulletShape visualShape = BossBulletShape.Orb,
        float movementStrengthValue = 0.36f,
        float movementFrequencyValue = 2.2f)
    {
        CacheComponents();

        target = playerTarget;
        direction = launchDirection.sqrMagnitude > 0.001f
            ? launchDirection.normalized
            : Vector2.right;
        this.launchDirection = direction;
        launchPerpendicular = new Vector2(-direction.y, direction.x);
        launchPosition = transform.position;
        orbitCenter = GetBossPositionOr(launchPosition);
        speed = Mathf.Max(0.1f, launchSpeed);
        damage = Mathf.Max(0f, hitDamage);

        // Mermiler uzak kamerada kaybolmasýn; minik parçalar bile okunabilir kalsýn.
        sizeMultiplier = Mathf.Clamp(visualScale, 0.46f, 3.15f);
        movement = movementType;
        shape = visualShape;
        palette = visualPalette;
        movementStrength = Mathf.Clamp(movementStrengthValue, 0.05f, 0.95f);
        movementFrequency = Mathf.Clamp(movementFrequencyValue, 0.25f, 8f);
        turnRate = Mathf.Clamp(steeringDegreesPerSecond, 0f, 260f);
        initialSizeMultiplier = sizeMultiplier;
        maximumSizeMultiplier = Mathf.Clamp(sizeMultiplier * Random.Range(1.65f, 2.10f), 0.82f, 3.95f);
        wallBounceCount = 0;
        maximumWallBounces = Random.Range(2, 4);
        orbitReleased = false;
        orbitRadius = Random.Range(1.35f, 2.15f);
        orbitAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        orbitDuration = Random.Range(1.75f, 2.35f);
        wanderRetargetAt = 0f;
        trackingDuration = Mathf.Clamp(steeringDuration, 0f, 3.5f);
        lifeTime = Mathf.Clamp(maximumLifetime, 0.5f, 12f);
        mineFlashStart = Mathf.Max(0f, lifeTime - 0.85f);
        burstOnEnd = splitWhenFinished;
        burstCount = Mathf.Clamp(fragmentCount, 0, 16);
        sourcePrefab = projectilePrefab;
        curveSign = Random.value < 0.5f ? -1f : 1f;
        age = 0f;
        consumed = false;
        configured = true;

        transform.localScale = originalScale * sizeMultiplier;
        transform.right = direction;

        if (body != null)
        {
            body.gravityScale = 0f;
            body.linearVelocity = direction * speed;
            body.angularVelocity = 0f;
        }

        ConfigureVisuals();

        // Ekstra mermi salvolarý FinalBossAI tarafýndan telegraph ile yönetilir.
        // Her merminin kendi kendine zamanlayýcý baþlatmasý, uzaktaki oyuncuya
        // habersiz destek atýþlarý üretip saldýrý okunabilirliðini bozuyordu.
    }

    private void ConfigureVisuals()
    {
        CacheComponents();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

        int paletteIndex = Mathf.Clamp((int)palette, 0, 4);
        int variant = Random.Range(0, 6);
        Sprite visualSprite = GetCachedSprite(paletteIndex, variant, shape);

        spriteRenderer.sprite = visualSprite;
        spriteRenderer.color = Color.white;

        if (bleedRenderer == null)
        {
            GameObject bleed = new GameObject("InkBleed_OuterLayer");
            bleed.transform.SetParent(transform, false);
            bleedRenderer = bleed.AddComponent<SpriteRenderer>();
        }

        bleedRenderer.sprite = visualSprite;

        // Merminin ana silueti zeminden ve boss efektlerinden ayrýþsýn.
        spriteRenderer.sortingOrder = Mathf.Max(spriteRenderer.sortingOrder, 4);
        bleedRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        bleedRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;

        Color bleedTint = GetPaletteBleedColor(palette);
        bleedRenderer.color = bleedTint;
        baseBleedColor = bleedTint;
        baseSpriteColor = Color.white;
        spriteRenderer.color = baseSpriteColor;
        bleedRenderer.transform.localPosition = Vector3.zero;
        bleedRenderer.transform.localRotation = Quaternion.identity;

        float bleedScale = shape == BossBulletShape.Heavy || shape == BossBulletShape.Mine ||
            shape == BossBulletShape.Core ? 1.34f :
            shape == BossBulletShape.Needle || shape == BossBulletShape.BloodDrop ||
            shape == BossBulletShape.Comet ? 1.16f : 1.25f;
        bleedRenderer.transform.localScale = Vector3.one * bleedScale;

        // Prefab içindeki eski trail'leri kapat; görünür izleri aþaðýda iki
        // kontrollü katman olarak yeniden kur. Dýþ katman siyah-bordo, iç katman koyu kýrmýzýdýr.
        TrailRenderer[] oldTrails = GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < oldTrails.Length; i++)
        {
            oldTrails[i].emitting = false;
            oldTrails[i].enabled = false;
            oldTrails[i].Clear();
        }

        EnsureTrailVisuals();
        ConfigureTrail();
        ConfigureInnerTrail();

        if (circleCollider != null)
        {
            circleCollider.radius = shape == BossBulletShape.Heavy || shape == BossBulletShape.Mine ||
                shape == BossBulletShape.Core || shape == BossBulletShape.Ring ? 0.55f :
                shape == BossBulletShape.Needle || shape == BossBulletShape.BloodDrop ||
                shape == BossBulletShape.Fang ? 0.30f :
                shape == BossBulletShape.Thorn || shape == BossBulletShape.Barb ||
                shape == BossBulletShape.Saw || shape == BossBulletShape.Star ? 0.46f : 0.40f;
        }
    }

    private void Update()
    {
        if (isBurstVisual)
        {
            UpdateBurstVisual();
            return;
        }

        if (consumed)
            return;

        age += Time.deltaTime;
        float currentSpeed = speed;
        Vector2 position = body != null ? body.position : (Vector2)transform.position;

        switch (movement)
        {
            case BossBulletMovement.Homing:
                SteerToTarget(position, true);
                break;

            case BossBulletMovement.HomingWave:
                SteerToTarget(position, true);
                break;

            case BossBulletMovement.Curved:
                direction = Rotate(direction, curveSign * turnRate * Time.deltaTime).normalized;
                break;

            case BossBulletMovement.SineWave:
                ApplyWaveMovement(age, 1f);
                break;

            case BossBulletMovement.ZigZag:
                ApplyWaveMovement(age, 1.65f);
                break;

            case BossBulletMovement.Drift:
                ApplyWaveMovement(age, 0.55f);
                break;

            case BossBulletMovement.Accelerating:
                float rampDuration = Mathf.Max(0.65f, lifeTime * 0.68f);
                float ramp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / rampDuration));
                currentSpeed = speed * Mathf.Lerp(0.42f, 1.78f, ramp);
                break;

            case BossBulletMovement.Mine:
                float distanceToTarget = target != null
                    ? Vector2.Distance(position, target.position)
                    : 0f;

                if (target != null && distanceToTarget > 2.25f)
                {
                    // Uzaktaki oyuncuya kadar ilerle; yalnýzca hedef alanýna
                    // yaklaþýnca yavaþlayýp mayýn gibi beklemeye baþla.
                    currentSpeed = speed;
                }
                else
                {
                    float brakingTime = Mathf.Max(0.45f, movementFrequency);
                    float brake = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / brakingTime));
                    currentSpeed = speed * Mathf.Lerp(1f, 0.025f, brake);
                }

                UpdateMineWarning();
                break;

            case BossBulletMovement.Orbit:
                UpdateOrbit(position, ref currentSpeed);
                break;

            case BossBulletMovement.Jitter:
                float jitterSide = Mathf.Sin(age * movementFrequency * 5.7f + curveSign) * 0.55f +
                                   Mathf.Sin(age * movementFrequency * 2.1f) * 0.45f;
                direction = (launchDirection + launchPerpendicular * jitterSide * movementStrength).normalized;
                break;

            case BossBulletMovement.Wander:
                UpdateWander(position);
                break;

            case BossBulletMovement.Boomerang:
                if (age > lifeTime * 0.48f)
                {
                    Vector2 toOrigin = launchPosition - position;
                    if (toOrigin.sqrMagnitude > 0.001f)
                        direction = TurnTowards(direction, toOrigin.normalized, turnRate * 1.65f * Time.deltaTime);
                }
                break;

            case BossBulletMovement.Ricochet:
                // Hem gerçek Wall collider'larýnda hem de tanýmlý arena sýnýrlarýnda seker.
                if (useRicochetBounds && UpdateRicochetBounds(position))
                    return;
                break;

            case BossBulletMovement.Grow:
                // Büyük çekirdek ilk bölümde hafifçe oyuncuya yönelir, sonra büyüyerek ilerler.
                if (target != null && age <= trackingDuration)
                    SteerToTarget(position, false);

                UpdateGrowingBullet(ref currentSpeed);
                break;

            case BossBulletMovement.SlowHeavy:
                currentSpeed = speed;
                if (target != null && turnRate > 0f && age <= trackingDuration)
                {
                    Vector2 toTarget = (Vector2)target.position - position;
                    if (toTarget.sqrMagnitude > 0.001f)
                        direction = TurnTowards(direction, toTarget.normalized, turnRate * Time.deltaTime);
                }
                break;
        }

        if (movement != BossBulletMovement.Orbit)
        {
            if (body != null)
                body.linearVelocity = direction * currentSpeed;
            else
                transform.position += (Vector3)(direction * currentSpeed * Time.deltaTime);
        }

        if (direction.sqrMagnitude > 0.001f)
            transform.right = direction;

        if (movement != BossBulletMovement.Grow && movement != BossBulletMovement.Mine)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 7.5f + GetInstanceID() * 0.013f) * 0.028f;
            ApplyVisualScale(sizeMultiplier * pulse);
        }

        if (age >= lifeTime)
        {
            if (burstOnEnd)
                Burst();
            else
                Destroy(gameObject);
        }
    }

    private void SteerToTarget(Vector2 position, bool addWave)
    {
        if (target == null || age > trackingDuration)
            return;

        Vector2 toTarget = (Vector2)target.position - position;
        if (toTarget.sqrMagnitude <= 0.001f)
            return;

        direction = TurnTowards(direction, toTarget.normalized, turnRate * Time.deltaTime);

        if (addWave)
        {
            float side = Mathf.Sin(age * movementFrequency * Mathf.PI * 2f + curveSign) * movementStrength;
            Vector2 perpendicular = new Vector2(-direction.y, direction.x);
            direction = (direction + perpendicular * side * 0.30f).normalized;
        }
    }

    private void ApplyWaveMovement(float elapsed, float strengthMultiplier)
    {
        float side = Mathf.Sin(elapsed * movementFrequency * Mathf.PI * 2f + curveSign * 0.35f);
        float secondary = Mathf.Sin(elapsed * movementFrequency * 0.47f + curveSign) * 0.22f;
        float offset = (side + secondary) * movementStrength * strengthMultiplier;
        direction = (launchDirection + launchPerpendicular * offset).normalized;
    }

    private void UpdateOrbit(Vector2 currentPosition, ref float currentSpeed)
    {
        if (orbitReleased)
        {
            currentSpeed = speed;
            return;
        }

        orbitAngle += (curveSign * Mathf.Max(90f, turnRate == 0f ? 175f : turnRate)) * Time.deltaTime;
        float radians = orbitAngle * Mathf.Deg2Rad;
        Vector2 radial = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        Vector2 orbitPosition = orbitCenter + radial * orbitRadius;
        Vector2 tangent = new Vector2(-radial.y, radial.x) * curveSign;
        direction = tangent.normalized;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.MovePosition(orbitPosition);
        }
        else
        {
            transform.position = new Vector3(orbitPosition.x, orbitPosition.y, transform.position.z);
        }

        currentSpeed = 0f;

        if (age >= orbitDuration)
        {
            orbitReleased = true;
            Vector2 toPlayer = target != null
                ? (Vector2)target.position - orbitPosition
                : tangent;

            direction = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : tangent.normalized;
            speed = Mathf.Max(speed, 2.8f);
            currentSpeed = speed;
            movement = BossBulletMovement.Straight;
        }
    }

    private void UpdateWander(Vector2 position)
    {
        if (Time.time >= wanderRetargetAt || (wanderTarget - position).sqrMagnitude < 0.55f)
        {
            wanderTarget = GetRandomVisiblePoint();
            wanderRetargetAt = Time.time + Random.Range(0.65f, 1.25f);
        }

        Vector2 toPoint = wanderTarget - position;
        if (toPoint.sqrMagnitude > 0.001f)
            direction = TurnTowards(direction, toPoint.normalized, Mathf.Max(85f, turnRate) * Time.deltaTime);
    }

    private Vector2 GetRandomVisiblePoint()
    {
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            Vector3 a = cam.ViewportToWorldPoint(new Vector3(0.12f, 0.12f, 0f));
            Vector3 b = cam.ViewportToWorldPoint(new Vector3(0.88f, 0.88f, 0f));
            return new Vector2(Random.Range(a.x, b.x), Random.Range(a.y, b.y));
        }

        Vector2 offset = Random.insideUnitCircle * 7.5f;
        return launchPosition + offset;
    }

    private void UpdateGrowingBullet(ref float currentSpeed)
    {
        float progress = Mathf.Clamp01(age / Mathf.Max(0.01f, lifeTime));
        float eased = Mathf.SmoothStep(0f, 1f, progress);
        sizeMultiplier = Mathf.Lerp(initialSizeMultiplier, maximumSizeMultiplier, eased);
        currentSpeed = speed * Mathf.Lerp(1f, 0.72f, eased);
        ApplyVisualScale(sizeMultiplier * (1f + Mathf.Sin(age * 5.5f) * 0.025f));
    }

    private void UpdateMineWarning()
    {
        if (age < mineFlashStart)
            return;

        float warningProgress = Mathf.InverseLerp(mineFlashStart, lifeTime, age);
        float flashFrequency = Mathf.Lerp(5f, 12f, warningProgress);
        float flash = 0.5f + 0.5f * Mathf.Sin(age * flashFrequency * Mathf.PI * 2f);
        float pulse = Mathf.Lerp(1f, 1.16f, flash * warningProgress);
        ApplyVisualScale(sizeMultiplier * pulse);

        // Parlama kýrmýzý/beyaz deðil; koyu bordo damarlar kýsa aralýklarla belirginleþir.
        if (spriteRenderer != null)
        {
            Color mutedPulse = new Color(1.12f, 0.88f, 0.92f, 1f);
            spriteRenderer.color = Color.Lerp(baseSpriteColor, mutedPulse, flash * warningProgress * 0.22f);
        }

        if (bleedRenderer != null)
        {
            Color pulseColor = baseBleedColor;
            pulseColor.a = Mathf.Lerp(baseBleedColor.a, 0.34f, flash * warningProgress);
            bleedRenderer.color = pulseColor;
        }
    }

    private void ApplyVisualScale(float multiplier)
    {
        float safeMultiplier = Mathf.Max(0.05f, multiplier);
        transform.localScale = originalScale * safeMultiplier;

        // Büyüyen/devasa mermilerin izleri de gövdeyle birlikte kalýnlaþýr.
        if (trail != null)
        {
            trail.startWidth = Mathf.Clamp(0.58f * safeMultiplier, 0.18f, 1.55f);
            trail.endWidth = Mathf.Max(0.025f, trail.startWidth * 0.045f);
        }

        if (innerTrail != null)
        {
            innerTrail.startWidth = Mathf.Clamp(0.24f * safeMultiplier, 0.075f, 0.64f);
            innerTrail.endWidth = Mathf.Max(0.012f, innerTrail.startWidth * 0.035f);
        }
    }

    private void EnsureTrailVisuals()
    {
        Transform outer = transform.Find("BossBullet_Trail_Outer");
        if (outer == null)
        {
            GameObject outerObject = new GameObject("BossBullet_Trail_Outer");
            outer = outerObject.transform;
            outer.SetParent(transform, false);
        }

        Transform inner = transform.Find("BossBullet_Trail_Inner");
        if (inner == null)
        {
            GameObject innerObject = new GameObject("BossBullet_Trail_Inner");
            inner = innerObject.transform;
            inner.SetParent(transform, false);
        }

        trail = outer.GetComponent<TrailRenderer>();
        if (trail == null) trail = outer.gameObject.AddComponent<TrailRenderer>();

        innerTrail = inner.GetComponent<TrailRenderer>();
        if (innerTrail == null) innerTrail = inner.gameObject.AddComponent<TrailRenderer>();

        outer.localPosition = Vector3.zero;
        outer.localRotation = Quaternion.identity;
        outer.localScale = Vector3.one;
        inner.localPosition = Vector3.zero;
        inner.localRotation = Quaternion.identity;
        inner.localScale = Vector3.one;
    }

    private void ConfigureTrail()
    {
        if (trail == null) return;

        EnsureTrailMaterial();
        if (sharedTrailMaterial != null) trail.sharedMaterial = sharedTrailMaterial;

        trail.enabled = true;
        trail.emitting = true;
        trail.Clear();
        trail.autodestruct = false;
        trail.time = movement == BossBulletMovement.SlowHeavy || sizeMultiplier >= 1.5f ? 0.72f :
            shape == BossBulletShape.Needle ? 0.34f : 0.52f;
        trail.startWidth = Mathf.Clamp(0.58f * sizeMultiplier, 0.18f, 1.35f);
        trail.endWidth = Mathf.Max(0.025f, trail.startWidth * 0.045f);
        trail.minVertexDistance = 0.025f;
        trail.numCornerVertices = 5;
        trail.numCapVertices = 5;
        trail.alignment = LineAlignment.View;
        trail.textureMode = LineTextureMode.Stretch;
        trail.sortingLayerID = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
        trail.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder - 3 : 1;

        Color dark = new Color(0.012f, 0.0015f, 0.004f, 1f);
        Color blood = new Color(0.34f, 0.006f, 0.035f, 1f);
        Color black = new Color(0.006f, 0.001f, 0.003f, 1f);

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(dark, 0f),
                new GradientColorKey(blood, 0.34f),
                new GradientColorKey(black, 0.78f),
                new GradientColorKey(dark, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.86f, 0f),
                new GradientAlphaKey(0.78f, 0.34f),
                new GradientAlphaKey(0.38f, 0.78f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        trail.colorGradient = gradient;
    }

    private void ConfigureInnerTrail()
    {
        if (innerTrail == null) return;

        EnsureTrailMaterial();
        if (sharedTrailMaterial != null) innerTrail.sharedMaterial = sharedTrailMaterial;

        innerTrail.enabled = true;
        innerTrail.emitting = true;
        innerTrail.Clear();
        innerTrail.autodestruct = false;
        innerTrail.time = movement == BossBulletMovement.SlowHeavy || sizeMultiplier >= 1.5f ? 0.46f : 0.30f;
        innerTrail.startWidth = Mathf.Clamp(0.24f * sizeMultiplier, 0.075f, 0.56f);
        innerTrail.endWidth = Mathf.Max(0.012f, innerTrail.startWidth * 0.035f);
        innerTrail.minVertexDistance = 0.025f;
        innerTrail.numCornerVertices = 4;
        innerTrail.numCapVertices = 4;
        innerTrail.alignment = LineAlignment.View;
        innerTrail.textureMode = LineTextureMode.Stretch;
        innerTrail.sortingLayerID = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
        innerTrail.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder - 2 : 2;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.42f, 0.008f, 0.045f, 1f), 0f),
                new GradientColorKey(new Color(0.22f, 0.003f, 0.024f, 1f), 0.52f),
                new GradientColorKey(new Color(0.012f, 0.001f, 0.004f, 1f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.82f, 0f),
                new GradientAlphaKey(0.52f, 0.48f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        innerTrail.colorGradient = gradient;
    }

    private static void EnsureTrailMaterial()
    {
        if (sharedTrailMaterial != null) return;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        if (shader != null)
            sharedTrailMaterial = new Material(shader);
    }

    /// <summary>
    /// Arena sýnýrlarýna göre sekme alaný. FinalBossAI her mermiye kendi arena ölçülerini verir.
    /// </summary>
    public void SetRicochetBounds(Vector2 min, Vector2 max, float padding = 0.42f)
    {
        ricochetArenaMin = min;
        ricochetArenaMax = max;
        ricochetPadding = Mathf.Max(0.05f, padding);
        useRicochetBounds = max.x > min.x && max.y > min.y;
    }

    private bool UpdateRicochetBounds(Vector2 position)
    {
        Vector2 min = ricochetArenaMin + Vector2.one * ricochetPadding;
        Vector2 max = ricochetArenaMax - Vector2.one * ricochetPadding;
        Vector2 next = position + direction * speed * Time.deltaTime;
        Vector2 normal = Vector2.zero;

        if (next.x < min.x) normal = Vector2.right;
        else if (next.x > max.x) normal = Vector2.left;
        else if (next.y < min.y) normal = Vector2.up;
        else if (next.y > max.y) normal = Vector2.down;

        if (normal == Vector2.zero) return false;

        if (wallBounceCount >= maximumWallBounces)
        {
            if (burstOnEnd) Burst();
            else Destroy(gameObject);

            return true;
        }

        direction = Vector2.Reflect(direction, normal).normalized;
        wallBounceCount++;
        sizeMultiplier = Mathf.Min(3.35f, sizeMultiplier * Random.Range(1.22f, 1.38f));
        speed *= 1.08f;
        damage *= 1.06f;

        Vector2 corrected = new Vector2(
            Mathf.Clamp(position.x, min.x, max.x),
            Mathf.Clamp(position.y, min.y, max.y)
        );

        transform.position = new Vector3(corrected.x, corrected.y, transform.position.z);

        if (body != null)
        {
            body.position = corrected;
            body.linearVelocity = direction * speed;
        }

        transform.right = direction;
        ApplyVisualScale(sizeMultiplier);

        if (trail != null) trail.Clear();
        if (innerTrail != null) innerTrail.Clear();

        PlayRicochetSound();

        return false;
    }

    private static Vector2 TurnTowards(Vector2 current, Vector2 desired, float maxDegrees)
    {
        float angle = Vector2.SignedAngle(current, desired);
        float step = Mathf.Clamp(angle, -maxDegrees, maxDegrees);
        return Rotate(current, step).normalized;
    }

    private static Vector2 Rotate(Vector2 vector, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(radians);
        float s = Mathf.Sin(radians);
        return new Vector2(vector.x * c - vector.y * s, vector.x * s + vector.y * c);
    }

    private Sprite GetCachedSprite(int paletteIndex, int variant, BossBulletShape visualShape)
    {
        paletteIndex = Mathf.Clamp(paletteIndex, 0, 4);
        variant = Mathf.Clamp(variant, 0, 5);
        int shapeIndex = Mathf.Clamp((int)visualShape, 0, 23);

        if (SpriteCache[paletteIndex, variant, shapeIndex] != null)
            return SpriteCache[paletteIndex, variant, shapeIndex];

        const int size = 96;
        float seed = 13.7f + variant * 17.31f + paletteIndex * 41.7f;

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "BossBullet_" + visualShape + "_Palette" + paletteIndex;
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color outer;
        Color mid;
        Color inner;
        Color core;

        GetPaletteSpriteColors(paletteIndex, out outer, out mid, out inner, out core);

        Color[] pixels = new Color[size * size];
        float variantRotation = (variant - 2.5f) * 0.025f;
        float cosR = Mathf.Cos(variantRotation);
        float sinR = Mathf.Sin(variantRotation);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f;
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                float px = nx * cosR - ny * sinR;
                float py = nx * sinR + ny * cosR;
                float angle = Mathf.Atan2(py, px);
                float baseRadius;
                float lobeStrength = 0.045f;
                float angularFrequency = 5f + (variant % 3);
                bool insideCutout = false;

                // Her mermi ailesi farklý, uzaktan okunabilen geometrik bir siluete sahip. Yerel X uçuþ yönüdür.
                switch (visualShape)
                {
                    case BossBulletShape.Needle:
                        baseRadius = Mathf.Max(Mathf.Abs(px) * 0.68f, Mathf.Abs(py) * 2.20f);
                        lobeStrength = 0.008f;
                        break;

                    case BossBulletShape.Shard:
                    case BossBulletShape.Diamond:
                    case BossBulletShape.SplitCrystal:
                        baseRadius = Mathf.Abs(px) * (visualShape == BossBulletShape.Diamond ? 1.0f : 0.76f) + Mathf.Abs(py) * 1.18f;
                        lobeStrength = visualShape == BossBulletShape.SplitCrystal ? 0.17f : 0.055f;
                        angularFrequency = 4f;
                        break;

                    case BossBulletShape.Heavy:
                    case BossBulletShape.Core:
                        baseRadius = Mathf.Sqrt(px * px * 0.82f + py * py * 0.82f);
                        lobeStrength = visualShape == BossBulletShape.Core ? 0.16f : 0.055f;
                        angularFrequency = visualShape == BossBulletShape.Core ? 10f : 5f;
                        break;

                    case BossBulletShape.Mine:
                    case BossBulletShape.Saw:
                        baseRadius = Mathf.Sqrt(px * px + py * py);
                        lobeStrength = visualShape == BossBulletShape.Saw ? 0.28f : 0.18f;
                        angularFrequency = visualShape == BossBulletShape.Saw ? 12f : 8f;
                        break;

                    case BossBulletShape.Wisp:
                    case BossBulletShape.Capsule:
                        baseRadius = Mathf.Sqrt(px * px * 0.78f + py * py * 1.42f);
                        lobeStrength = visualShape == BossBulletShape.Wisp ? 0.10f : 0.018f;
                        break;

                    case BossBulletShape.Crescent:
                        baseRadius = Mathf.Sqrt(px * px + py * py);
                        insideCutout = Mathf.Sqrt((px - 0.28f) * (px - 0.28f) + (py - 0.10f) * (py - 0.10f)) < 0.69f;
                        lobeStrength = 0.045f;
                        break;

                    case BossBulletShape.Thorn:
                    case BossBulletShape.Barb:
                    case BossBulletShape.Fang:
                        baseRadius = Mathf.Sqrt(px * px + py * py);
                        lobeStrength = visualShape == BossBulletShape.Fang ? 0.24f : 0.20f;
                        angularFrequency = visualShape == BossBulletShape.Fang ? 3f : 7f;
                        break;

                    case BossBulletShape.BloodDrop:
                    case BossBulletShape.Flame:
                        float taper = Mathf.Lerp(1.0f, visualShape == BossBulletShape.Flame ? 0.035f : 0.08f, Mathf.Clamp01((px + 1f) * 0.5f));
                        baseRadius = Mathf.Sqrt(px * px * 0.72f + (py / Mathf.Max(0.035f, taper)) * (py / Mathf.Max(0.035f, taper)) * 0.30f);
                        lobeStrength = visualShape == BossBulletShape.Flame ? 0.12f : 0.025f;
                        break;

                    case BossBulletShape.Comet:
                        baseRadius = Mathf.Sqrt(px * px * 0.58f + py * py * 1.12f) + Mathf.Max(0f, -px) * 0.30f;
                        lobeStrength = 0.055f;
                        break;

                    case BossBulletShape.Ring:
                        baseRadius = Mathf.Sqrt(px * px + py * py);
                        insideCutout = baseRadius < 0.52f;
                        lobeStrength = 0.035f;
                        break;

                    case BossBulletShape.Cross:
                        baseRadius = Mathf.Min(Mathf.Max(Mathf.Abs(px) * 0.78f, Mathf.Abs(py) * 2.7f), Mathf.Max(Mathf.Abs(px) * 2.7f, Mathf.Abs(py) * 0.78f));
                        lobeStrength = 0.025f;
                        break;

                    case BossBulletShape.Star:
                        baseRadius = Mathf.Sqrt(px * px + py * py);
                        lobeStrength = 0.27f;
                        angularFrequency = 5f;
                        break;

                    case BossBulletShape.Eye:
                        baseRadius = Mathf.Sqrt(px * px * 0.86f + py * py * 1.20f);
                        insideCutout = Mathf.Sqrt(px * px * 0.32f + py * py * 2.2f) < 0.20f;
                        lobeStrength = 0.035f;
                        break;

                    case BossBulletShape.Hook:
                        baseRadius = Mathf.Sqrt(px * px + py * py);
                        insideCutout = px < 0.30f && py < 0.15f && py > -0.62f;
                        lobeStrength = 0.10f;
                        angularFrequency = 4f;
                        break;

                    default:
                        baseRadius = Mathf.Sqrt(px * px + py * py);
                        lobeStrength = 0.055f;
                        break;
                }

                float wave = Mathf.Sin(angle * angularFrequency + seed) * lobeStrength;
                wave += Mathf.Sin(angle * (angularFrequency + 4f) - seed * 0.71f) * lobeStrength * 0.27f;

                if (visualShape == BossBulletShape.Mine || visualShape == BossBulletShape.Thorn ||
                    visualShape == BossBulletShape.Barb || visualShape == BossBulletShape.Saw ||
                    visualShape == BossBulletShape.Star || visualShape == BossBulletShape.Fang)
                {
                    wave += Mathf.Max(0f, Mathf.Cos(angle * angularFrequency + seed * 0.31f)) * lobeStrength * 0.62f;
                }

                float warpA = Mathf.PerlinNoise((px + seed) * 3.8f, (py - seed) * 3.8f);
                float warpB = Mathf.PerlinNoise((px - seed * 0.37f) * 8.2f, (py + seed * 0.21f) * 8.2f);
                float warped = baseRadius + (warpA - 0.5f) * 0.15f + (warpB - 0.5f) * 0.06f + wave;

                if (insideCutout)
                    warped = 2f;

                Color color = outer;
                float alpha = 0f;

                if (warped < 1.02f)
                {
                    float outerFade = 1f - Mathf.SmoothStep(0.80f, 1.02f, warped);
                    float innerBlend = Mathf.SmoothStep(0.54f, 0.88f, warped);

                    color = Color.Lerp(inner, mid, innerBlend);
                    color = Color.Lerp(color, outer, Mathf.SmoothStep(0.84f, 1.01f, warped));

                    float coreMask = 1f - Mathf.SmoothStep(0.12f, 0.46f, warped);
                    color = Color.Lerp(color, core, coreMask * 0.92f);

                    float bandOne = 1f - Mathf.SmoothStep(0.018f, 0.055f, Mathf.Abs(warped - 0.56f));
                    float bandTwo = 1f - Mathf.SmoothStep(0.012f, 0.042f, Mathf.Abs(warped - 0.82f));

                    color = Color.Lerp(color, inner, bandOne * 0.22f);
                    color = Color.Lerp(color, outer, bandTwo * 0.30f);

                    // Ana sprite tam opak degil: merkezde okunur, kenarlarda yumusak ve saydam.
                    alpha = Mathf.Clamp01(outerFade * 0.97f);

                    // Büyük çekirdekli mermilerde merkezde ikinci, daha koyu bir et katmaný.
                    if (visualShape == BossBulletShape.Core || visualShape == BossBulletShape.Heavy)
                    {
                        float coreBand = 1f - Mathf.SmoothStep(0.06f, 0.22f, Mathf.Abs(warped - 0.25f));
                        color = Color.Lerp(color, core, coreBand * 0.52f);
                    }
                }

                // Dýþ siluete yapýþýk küçük mürekkep parçalarý: temiz daire görünümünü kýrar.
                float fleckNoise = Mathf.PerlinNoise((px + seed * 0.11f) * 13f, (py - seed * 0.07f) * 13f);

                if (baseRadius > 0.82f && baseRadius < 1.13f && fleckNoise > 0.69f && warped < 1.16f)
                {
                    float fleckAlpha = Mathf.InverseLerp(0.69f, 0.94f, fleckNoise) * 0.25f;
                    color = Color.Lerp(color, outer, fleckAlpha);
                    alpha = Mathf.Max(alpha, fleckAlpha * (1f - Mathf.SmoothStep(1.02f, 1.13f, baseRadius)));
                }

                // Keskin mermi tiplerinde farklý iç damar/çekirdek ayrýntýlarý.
                if (alpha > 0f && (visualShape == BossBulletShape.Eye || visualShape == BossBulletShape.Core ||
                    visualShape == BossBulletShape.SplitCrystal || visualShape == BossBulletShape.Fang))
                {
                    float vein = Mathf.Abs(py - Mathf.Sin(px * 8f + seed) * 0.055f);
                    float veinMask = 1f - Mathf.SmoothStep(0.018f, 0.055f, vein);

                    if (visualShape == BossBulletShape.Eye)
                        veinMask = Mathf.Max(veinMask, 1f - Mathf.SmoothStep(0.025f, 0.07f, Mathf.Abs(px)));

                    color = Color.Lerp(color, core, veinMask * 0.48f);
                }

                // Gövde içinde kýsa, koyu bordo bir parlak damar; mermiyi görünür kýlar ama parlamaz.
                if (alpha > 0f)
                {
                    float glintPath = Mathf.Abs(py - Mathf.Sin(px * 7.5f + seed * 0.6f) * 0.065f);
                    float glint = 1f - Mathf.SmoothStep(0.014f, 0.052f, glintPath);
                    glint *= 1f - Mathf.SmoothStep(0.38f, 0.92f, Mathf.Abs(px));

                    Color mutedGlint = new Color(
                        Mathf.Min(0.98f, inner.r * 1.18f + 0.055f),
                        Mathf.Min(0.13f, inner.g * 1.25f + 0.008f),
                        Mathf.Min(0.25f, inner.b * 1.22f + 0.012f),
                        1f
                    );

                    color = Color.Lerp(color, mutedGlint, glint * 0.48f);
                }

                pixels[y * size + x] = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);

        SpriteCache[paletteIndex, variant, shapeIndex] = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            48f
        );

        return SpriteCache[paletteIndex, variant, shapeIndex];
    }

    private static void GetPaletteSpriteColors(int index, out Color outer, out Color mid, out Color inner, out Color core)
    {
        // Bütün paletler koyu kýrmýzý ailesinde kalýr; iç katmanlar siyah zeminden
        // ayrýþacak kadar doygun, kenarlar ise isli siyah-bordodur.
        switch (index)
        {
            case 1: // Obsidian
                outer = new Color(0.012f, 0.001f, 0.004f, 1f);
                mid = new Color(0.38f, 0.006f, 0.035f, 1f);
                inner = new Color(0.82f, 0.025f, 0.105f, 1f);
                core = new Color(0.035f, 0.001f, 0.008f, 1f);
                break;

            case 2: // Wine
                outer = new Color(0.025f, 0.002f, 0.008f, 1f);
                mid = new Color(0.46f, 0.008f, 0.050f, 1f);
                inner = new Color(0.92f, 0.035f, 0.135f, 1f);
                core = new Color(0.055f, 0.002f, 0.012f, 1f);
                break;

            case 3: // Soot
                outer = new Color(0.008f, 0.001f, 0.003f, 1f);
                mid = new Color(0.40f, 0.007f, 0.042f, 1f);
                inner = new Color(0.86f, 0.028f, 0.112f, 1f);
                core = new Color(0.022f, 0.001f, 0.006f, 1f);
                break;

            case 4: // Vein
                outer = new Color(0.032f, 0.002f, 0.009f, 1f);
                mid = new Color(0.54f, 0.010f, 0.060f, 1f);
                inner = new Color(0.98f, 0.045f, 0.155f, 1f);
                core = new Color(0.075f, 0.003f, 0.016f, 1f);
                break;

            default: // Blood
                outer = new Color(0.018f, 0.001f, 0.006f, 1f);
                mid = new Color(0.50f, 0.007f, 0.050f, 1f);
                inner = new Color(0.94f, 0.032f, 0.132f, 1f);
                core = new Color(0.050f, 0.001f, 0.010f, 1f);
                break;
        }
    }

    private static Color GetPaletteBleedColor(BossBulletPalette palette)
    {
        switch (palette)
        {
            case BossBulletPalette.Obsidian: return new Color(0.13f, 0.002f, 0.018f, 0.86f);
            case BossBulletPalette.Wine: return new Color(0.26f, 0.004f, 0.035f, 0.88f);
            case BossBulletPalette.Soot: return new Color(0.10f, 0.001f, 0.012f, 0.84f);
            case BossBulletPalette.Vein: return new Color(0.32f, 0.006f, 0.045f, 0.90f);
            default: return new Color(0.23f, 0.003f, 0.030f, 0.88f);
        }
    }

    private static Color GetPaletteTrailDark(BossBulletPalette palette)
    {
        return new Color(0.008f, 0.001f, 0.003f, 0.92f);
    }

    private static Color GetPaletteTrailMid(BossBulletPalette palette)
    {
        return new Color(0.34f, 0.006f, 0.035f, 0.86f);
    }

    private void UpdateBurstVisual()
    {
        burstVisualAge += Time.deltaTime;
        float progress = Mathf.Clamp01(burstVisualAge / Mathf.Max(0.05f, burstVisualDuration));
        float eased = Mathf.SmoothStep(0f, 1f, progress);
        float scale = Mathf.Lerp(0.48f, 2.05f, eased);

        ApplyVisualScale(Mathf.Min(4.2f, burstVisualSizeStart * scale));

        if (spriteRenderer != null)
        {
            Color tint = spriteRenderer.color;
            tint.a = Mathf.Lerp(0.92f, 0f, eased);
            spriteRenderer.color = tint;
        }

        if (bleedRenderer != null)
        {
            Color tint = bleedRenderer.color;
            tint.a = Mathf.Lerp(0.82f, 0f, eased);
            bleedRenderer.color = tint;
        }

        if (progress >= 1f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != null && IsWall(other.gameObject) && movement == BossBulletMovement.Ricochet)
        {
            if (TryBounceFromWall(other, GetApproximateWallNormal(other)))
                return;
        }

        HandleContact(other != null ? other.gameObject : null);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null && collision.collider != null &&
            IsWall(collision.gameObject) && movement == BossBulletMovement.Ricochet)
        {
            Vector2 normal = collision.contactCount > 0
                ? collision.GetContact(0).normal
                : GetApproximateWallNormal(collision.collider);

            if (TryBounceFromWall(collision.collider, normal))
                return;
        }

        HandleContact(collision != null ? collision.gameObject : null);
    }

    private bool TryBounceFromWall(Collider2D wall, Vector2 normal)
    {
        if (wallBounceCount >= maximumWallBounces)
        {
            if (burstOnEnd)
                Burst();
            else
                Destroy(gameObject);

            return true;
        }

        if (normal.sqrMagnitude < 0.001f)
            normal = -direction;

        normal.Normalize();
        direction = Vector2.Reflect(direction, normal).normalized;

        if (direction.sqrMagnitude < 0.001f)
            direction = -launchDirection;

        wallBounceCount++;
        sizeMultiplier = Mathf.Min(2.65f, sizeMultiplier * Random.Range(1.48f, 1.72f));
        speed *= 1.06f;
        damage *= 1.08f;

        transform.position += (Vector3)(normal * 0.075f);
        transform.right = direction;
        ApplyVisualScale(sizeMultiplier);

        if (body != null)
        {
            body.position = transform.position;
            body.linearVelocity = direction * speed;
        }

        if (trail != null) trail.Clear();
        if (innerTrail != null) innerTrail.Clear();

        PlayRicochetSound();

        return true;
    }

    private Vector2 GetApproximateWallNormal(Collider2D wall)
    {
        Vector2 closest = wall.ClosestPoint(transform.position);
        Vector2 normal = (Vector2)transform.position - closest;

        if (normal.sqrMagnitude > 0.001f)
            return normal.normalized;

        Bounds b = wall.bounds;
        Vector2 p = transform.position;

        float left = Mathf.Abs(p.x - b.min.x);
        float right = Mathf.Abs(b.max.x - p.x);
        float bottom = Mathf.Abs(p.y - b.min.y);
        float top = Mathf.Abs(b.max.y - p.y);

        float min = Mathf.Min(left, right, bottom, top);

        if (min == left) return Vector2.left;
        if (min == right) return Vector2.right;
        if (min == bottom) return Vector2.down;

        return Vector2.up;
    }

    private static bool IsWall(GameObject obj)
    {
        if (obj == null) return false;
        if (obj.tag == "Wall") return true;
        return obj.transform.parent != null && obj.transform.root.tag == "Wall";
    }

    private static Vector2 GetBossPositionOr(Vector2 fallback)
    {
        if (cachedBossTransform == null)
        {
            FinalBossAI boss = UnityEngine.Object.FindObjectOfType<FinalBossAI>();
            if (boss != null)
                cachedBossTransform = boss.transform;
        }

        return cachedBossTransform != null ? (Vector2)cachedBossTransform.position : fallback;
    }

    private void TrySpawnIndependentSecondaryVolley()
    {
        if (spawningSecondaryVolley || sourcePrefab == null || consumed)
            return;

        if (nextOrbitVolleyTime < 0f)
            nextOrbitVolleyTime = Time.time + Random.Range(5.5f, 6.8f);

        if (nextSecondaryVolleyTime < 0f)
        {
            nextSecondaryVolleyTime = Time.time + Random.Range(7.5f, 8.8f);
            secondaryVolleyIndex = Random.Range(0, 4);
            return;
        }

        bool orbitDue = Time.time >= nextOrbitVolleyTime;
        bool supportDue = Time.time >= nextSecondaryVolleyTime;

        if (!orbitDue && !supportDue)
            return;

        spawningSecondaryVolley = true;

        try
        {
            Vector2 origin = GetBossPositionOr(launchPosition);
            Vector2 toPlayer = target != null ? (Vector2)target.position - origin : direction;

            if (toPlayer.sqrMagnitude < 0.001f)
                toPlayer = Vector2.right;

            float center = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

            // Yörünge saldýrýsý diðer saldýrýlardan baðýmsýz olarak yaklaþýk 9-11 saniyede bir gelir.
            if (orbitDue)
            {
                nextOrbitVolleyTime = Time.time + Random.Range(9.0f, 11.0f);

                if (supportDue)
                    nextSecondaryVolleyTime = Time.time + Random.Range(7.8f, 9.3f);

                SpawnSecondaryRing(origin);
            }
            else if (supportDue)
            {
                nextSecondaryVolleyTime = Time.time + Random.Range(7.8f, 9.3f);
                secondaryVolleyIndex = (secondaryVolleyIndex + 1) % 4;

                switch (secondaryVolleyIndex)
                {
                    case 0: // Duvarlardan 2-3 kez seken ve her sekmede büyüyen mermiler.
                        SpawnSecondaryFan(origin, center, BossBulletMovement.Ricochet, 3,
                            4.0f, 0.58f, 0.78f, 6.5f,
                            BossBulletShape.Shard, BossBulletShape.Fang, BossBulletShape.Diamond);
                        break;

                    case 1: // Harita içinde rastgele rota deðiþtiren gezgin mermiler.
                        SpawnSecondaryFan(origin, center, BossBulletMovement.Wander, 4,
                            2.65f, 0.55f, 0.68f, 6.2f,
                            BossBulletShape.Wisp, BossBulletShape.Hook, BossBulletShape.Flame);
                        break;

                    case 2: // Oyuncuya ilerlerken giderek hacim kazanan iki mermi.
                        SpawnSecondaryFan(origin, center, BossBulletMovement.Grow, 2,
                            2.55f, 0.68f, 0.92f, 5.8f,
                            BossBulletShape.Core, BossBulletShape.BloodDrop, BossBulletShape.Eye);
                        break;

                    default: // Az sayýda, çok yavaþ ama yüksek hasarlý aðýr çekirdek.
                        SpawnSecondaryFan(origin, center, BossBulletMovement.SlowHeavy, 1,
                            1.65f, 1.48f, 1.42f, 7.2f,
                            BossBulletShape.Heavy, BossBulletShape.Core, BossBulletShape.Mine);
                        break;
                }
            }
        }
        finally
        {
            spawningSecondaryVolley = false;
        }
    }

    private void SpawnSecondaryRing(Vector2 origin)
    {
        const int count = 6;
        float offset = Random.Range(0f, 360f);

        for (int i = 0; i < count; i++)
        {
            float angle = offset + i * (360f / count);
            Vector2 radial = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            SpawnSecondaryBullet(origin, radial, 2.55f, damage * 0.62f,
                Random.Range(0.43f, 0.56f), BossBulletMovement.Orbit,
                (BossBulletPalette)((i + (int)palette + 1) % 5), 185f, 2.2f, 3.7f,
                i % 2 == 0 ? BossBulletShape.Ring : BossBulletShape.Crescent, 0.2f, 1.4f);
        }
    }

    private void SpawnSecondaryFan(Vector2 origin, float centerAngle, BossBulletMovement type,
        int count, float shotSpeed, float shotScale, float damageScale, float duration,
        BossBulletShape shapeA, BossBulletShape shapeB, BossBulletShape shapeC)
    {
        for (int i = 0; i < count; i++)
        {
            float t = count > 1 ? (float)i / (count - 1) : 0.5f;
            float offset = Mathf.Lerp(-13f, 13f, t) + Random.Range(-2.8f, 2.8f);
            float angle = centerAngle + offset;

            Vector2 shotDirection = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            BossBulletShape shotShape = i % 3 == 0 ? shapeA : i % 3 == 1 ? shapeB : shapeC;
            BossBulletPalette shotPalette = (BossBulletPalette)((i + (int)palette + 1) % 5);
            float finalSpeed = shotSpeed * Random.Range(0.92f, 1.08f);
            float finalScale = shotScale * Random.Range(0.92f, 1.10f);
            float finalDamage = damage * damageScale;

            float turn = type == BossBulletMovement.SlowHeavy ? 8f :
                type == BossBulletMovement.Wander ? 110f : 0f;

            SpawnSecondaryBullet(origin, shotDirection, finalSpeed, finalDamage, finalScale,
                type, shotPalette, turn, type == BossBulletMovement.SlowHeavy ? 2.4f : duration,
                duration, shotShape, type == BossBulletMovement.Wander ? 0.75f : 0.42f,
                type == BossBulletMovement.Wander ? 1.1f : 1.8f);
        }
    }

    private void SpawnSecondaryBullet(Vector2 origin, Vector2 shotDirection, float shotSpeed,
        float shotDamage, float shotScale, BossBulletMovement shotMovement,
        BossBulletPalette shotPalette, float shotTurnRate, float shotTracking,
        float shotLife, BossBulletShape shotShape, float strength, float frequency)
    {
        GameObject obj = Instantiate(sourcePrefab,
            new Vector3(origin.x, origin.y, transform.position.z), Quaternion.identity);

        BossBullet projectile = obj.GetComponent<BossBullet>();

        if (projectile == null)
            projectile = obj.AddComponent<BossBullet>();

        projectile.Configure(target, shotDirection, shotSpeed, shotDamage, shotScale,
            shotMovement, shotPalette, shotTurnRate, shotTracking, shotLife,
            false, 0, sourcePrefab, shotShape, strength, frequency);

        if (shotMovement == BossBulletMovement.Ricochet)
            projectile.SetRicochetBounds(ricochetArenaMin, ricochetArenaMax, ricochetPadding);
    }

    private void HandleContact(GameObject other)
    {
        if (consumed || other == null)
            return;

        // Bossun ana collider'ý veya child collider'ý mermiyi tetiklemesin.
        if (other.GetComponentInParent<FinalBossAI>() != null ||
            other.GetComponentInParent<BossBullet>() != null)
            return;

        PlayerMovement playerScript = other.GetComponent<PlayerMovement>();

        if (playerScript == null)
            playerScript = other.GetComponentInParent<PlayerMovement>();

        if (playerScript != null)
        {
            playerScript.TakeDamage(Mathf.RoundToInt(damage));

            if (burstOnEnd)
            {
                Burst();
            }
            else
            {
                PlayImpactSound();
                Destroy(gameObject);
            }

            return;
        }

        bool isWall = IsWall(other);

        if (isWall)
        {
            if (burstOnEnd)
            {
                Burst();
            }
            else
            {
                PlayImpactSound();
                Destroy(gameObject);
            }
        }
    }

    private void Burst()
    {
        if (consumed)
            return;

        consumed = true;

        // Patlama ve parçalanma sesleri yalnýzca bu mermi bir kez patladýðýnda çalar.
        PlayBurstSound();

        if (sourcePrefab != null && burstCount > 0)
            PlayFragmentationSound();

        if (body != null)
            body.linearVelocity = Vector2.zero;

        if (sourcePrefab != null && burstCount > 0)
        {
            bool previousSpawnState = spawningSecondaryVolley;
            spawningSecondaryVolley = true;

            float offset = Random.Range(0f, 360f);
            float angleStep = 360f / burstCount;

            BossBulletMovement[] fragmentMotions =
            {
                BossBulletMovement.Straight,
                BossBulletMovement.SineWave,
                BossBulletMovement.ZigZag,
                BossBulletMovement.Curved,
                BossBulletMovement.Accelerating
            };

            BossBulletShape[] fragmentShapes =
            {
                BossBulletShape.Barb, BossBulletShape.Shard, BossBulletShape.BloodDrop,
                BossBulletShape.Fang, BossBulletShape.Diamond, BossBulletShape.Comet
            };

            for (int i = 0; i < burstCount; i++)
            {
                float angle = offset + angleStep * i + Random.Range(-angleStep * 0.32f, angleStep * 0.32f);

                Vector2 fragmentDirection = new Vector2(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    Mathf.Sin(angle * Mathf.Deg2Rad)
                );

                GameObject fragment = Instantiate(sourcePrefab, transform.position, Quaternion.identity);
                BossBullet fragmentScript = fragment.GetComponent<BossBullet>();

                if (fragmentScript == null)
                    fragmentScript = fragment.AddComponent<BossBullet>();

                BossBulletMovement fragmentMovement = fragmentMotions[Random.Range(0, fragmentMotions.Length)];
                BossBulletShape fragmentShape = fragmentShapes[Random.Range(0, fragmentShapes.Length)];
                BossBulletPalette fragmentPalette = (BossBulletPalette)Random.Range(0, 5);

                float fragmentSpeed = speed * Random.Range(0.82f, 1.34f);
                float fragmentScale = Random.Range(0.31f, 0.54f);

                float fragmentTurn = fragmentMovement == BossBulletMovement.Curved
                    ? Random.Range(28f, 58f)
                    : 0f;

                fragmentScript.Configure(
                    target,
                    fragmentDirection,
                    fragmentSpeed,
                    damage * Random.Range(0.48f, 0.66f),
                    fragmentScale,
                    fragmentMovement,
                    fragmentPalette,
                    fragmentTurn,
                    0.8f,
                    Random.Range(2.5f, 3.6f),
                    false,
                    0,
                    sourcePrefab,
                    fragmentShape,
                    Random.Range(0.28f, 0.62f),
                    Random.Range(1.3f, 3.4f)
                );
            }

            spawningSecondaryVolley = previousSpawnState;
        }

        // Patlama yalnýzca küçük mermi saçmaz; kýsa süre büyüyüp sönen organik
        // bir kan halkasý da býrakýr. Collider kapatýldýðý için ikinci kez vurmaz.
        if (body != null)
            body.simulated = false;

        Collider2D[] colliders = GetComponents<Collider2D>();

        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        if (trail != null)
        {
            trail.emitting = false;
            trail.enabled = false;
            trail.Clear();
        }

        if (innerTrail != null)
        {
            innerTrail.emitting = false;
            innerTrail.enabled = false;
            innerTrail.Clear();
        }

        if (spriteRenderer != null)
        {
            int paletteIndex = Mathf.Clamp((int)palette, 0, 4);

            spriteRenderer.sprite = GetCachedSprite(
                paletteIndex,
                Random.Range(0, 6),
                BossBulletShape.Ring
            );

            spriteRenderer.color = new Color(0.95f, 0.075f, 0.16f, 0.92f);

            if (bleedRenderer != null)
            {
                bleedRenderer.sprite = spriteRenderer.sprite;
                bleedRenderer.color = GetPaletteBleedColor(palette);
            }

            burstVisualSizeStart = sizeMultiplier;
            burstVisualAge = 0f;
            isBurstVisual = true;

            return;
        }

        Destroy(gameObject);
    }
}