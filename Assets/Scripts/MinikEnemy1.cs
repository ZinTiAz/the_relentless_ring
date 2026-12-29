
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MinikEnemy1 : MonoBehaviour, IDamageable
{
    [Header("Temel Nitelikler")]
    public float health = 25f;
    public float moveSpeed = 3.6f;
    public int damage = 8;
    public float attackCooldown = 0.85f;
    public float knockbackLength = 0.14f;

    [Range(0f, 1f)]
    public float knockbackResistance = 0.25f;


    [Header("Kalabalýk Ayrýþmasý ve Dönerek Hareket")]
    public float ayrismaMesafesi = 0.85f;
    public float ayrismaGucu = 1.6f;

    [Range(0f, 1.5f)]
    public float donusKatkisi = 0.72f;

    public float donusDegisimSuresi = 1.6f;
    public LayerMask dusmanKatmani;


    [Header("Slime / Brotato Tarzý Hareket")]
    public bool yurumeAnimasyonuAktif = true;
    public float adimHizi = 10.5f;

    [Range(0f, 0.45f)]
    public float basikGenisleme = 0.26f;

    [Range(0f, 0.45f)]
    public float yuksekUzama = 0.16f;

    public float sarkaçAcisi = 4.5f;
    public float sekmeYuksekligi = 0.10f;


    [Header("Uzaktan Atýþ")]
    public bool atisYapabilsin = true;
    public GameObject mermiPrefab;
    public Transform atisNoktasi;
    public int mermiHasari = 7;
    public float mermiHizi = 6.5f;
    public float atisMenzili = 8.5f;
    public float atisAraligi = 2.4f;
    public float atisHazirlikSuresi = 0.26f;

    public Color atisTelgrafRengi =
        new Color(0.78f, 0.68f, 0.84f, 1f);


    [Header("Sesler")]

    [Range(0f, 1f)]
    public float hareketSesSeviyesi = 0.35f;

    [Range(0f, 1f)]
    public float beklemeSesSeviyesi = 0.30f;

    [Range(0f, 1f)]
    public float tukurmeSesSeviyesi = 0.75f;

    [Range(0f, 1f)]
    public float hasarSesSeviyesi = 0.75f;

    [Range(0f, 1f)]
    public float olumSesSeviyesi = 0.85f;

    [Tooltip("Hareket sesleri arasýndaki yaklaþýk süre.")]
    public float hareketSesAraligi = 0.62f;

    [Tooltip("Bekleme sesleri arasýndaki minimum süre.")]
    public float beklemeSesMinAraligi = 4.5f;

    [Tooltip("Bekleme sesleri arasýndaki maksimum süre.")]
    public float beklemeSesMaxAraligi = 7f;


    [Header("Görsel Tepki ve Ölüm Cesedi")]
    public bool varsayilanSagaBakiyor = true;
    public Sprite olumSprite;
    public GameObject olumCesetPrefab;
    public float cesetOlcekCarpani = 1f;
    public float cesetKalmaSuresi = 30f;

    public Color cesetRengi =
        new Color(0.26f, 0.23f, 0.28f, 1f);

    [Range(0.5f, 1.8f)]
    public float cesetYayilmaOrani = 1.28f;

    [Range(0.2f, 1f)]
    public float cesetYukseklikOrani = 0.42f;

    public GameObject[] gozObjeleri;
    public bool kulEfektiIleSonme = true;
    public float olumSavrulmaGucu = 1.4f;
    public bool kanIzindeRastgeleDondur = true;

    public Color hasarParlamaRengi =
        new Color(0.92f, 0.96f, 1f, 1f);


    [Header("Ekonomi ve Ganimet")]
    public int minGold = 1;
    public int maxGold = 2;
    public float xpDagilmaYaricapi = 0.35f;

    [Range(0f, 1f)]
    public float ekstraKristalSansi = 0.15f;

    public GameObject canKirintisiPrefab;

    [Range(0f, 1f)]
    public float canKirintisiSansi = 0.05f;


    [Header("Efektler")]
    public GameObject vurusEfektiPrefab;
    public GameObject xpKristaliPrefab;
    public GameObject hasarYazisiPrefab;
    public GameObject[] kanBirikintisiPrefablari;


    private static readonly List<MinikEnemy1> aktifMinikler =
        new List<MinikEnemy1>();

    private static Transform player;


    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sprite;
    private Transform gorselTransform;

    private WaveManager waveManager;

    private readonly List<GameObject> bulunanGozler =
        new List<GameObject>();


    private Sprite orijinalSprite;
    private Color orijinalRenk = Color.white;

    private Vector3 gorselBaslangicPos;
    private Vector3 gorselTemelOlcek = Vector3.one;


    private float baslangicCani = 25f;

    private float knockbackCount;

    private float geriTepmeSayaci;
    private Vector2 geriTepmeYonu;

    private float lastAttackTime;
    private float sonrakiAtisZamani;

    private float sonrakiTemasHasarZamani;

    private float yurumeFaz;

    private float yorungeYonCarpani = 1f;
    private float sonrakiYorungeDegisimi;

    private Vector2 sonDarbeYonu;
    private Vector2 kilitliAtisYonu;


    private bool isDead;
    private bool atisHazirlaniyor;

    // Ses zamanlayýcýlarý.
    private float sonrakiHareketSesiZamani;
    private float sonrakiBeklemeSesiZamani;
    private bool hareketSesiAktif;


    private Coroutine flashRoutine;
    private Coroutine atisRoutine;
    private Coroutine deathRoutine;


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


    private void HareketSesleriniGuncelle(
        float mevcutHiz,
        bool beklemeSesineIzinVer = true)
    {
        if (isDead)
            return;

        bool hareketEdiyor =
            mevcutHiz > 0.3f &&
            !atisHazirlaniyor &&
            knockbackCount <= 0f &&
            geriTepmeSayaci <= 0f;


        if (hareketEdiyor)
        {
            if (!hareketSesiAktif)
            {
                hareketSesiAktif = true;

                sonrakiHareketSesiZamani =
                    Time.time + Random.Range(0.08f, 0.20f);
            }


            if (Time.time >= sonrakiHareketSesiZamani)
            {
                SesCal(
                    "balcik_hareket",
                    hareketSesSeviyesi
                );

                sonrakiHareketSesiZamani =
                    Time.time +
                    Mathf.Max(0.25f, hareketSesAraligi) *
                    Random.Range(0.85f, 1.15f);
            }


            // Hareket sona erdiðinde bekleme sesi hemen çalmasýn.
            sonrakiBeklemeSesiZamani =
                Time.time +
                Random.Range(
                    Mathf.Max(1f, beklemeSesMinAraligi),
                    Mathf.Max(
                        Mathf.Max(1f, beklemeSesMinAraligi),
                        beklemeSesMaxAraligi
                    )
                );

            return;
        }


        hareketSesiAktif = false;


        if (!beklemeSesineIzinVer)
            return;


        if (Time.time >= sonrakiBeklemeSesiZamani)
        {
            SesCal(
                "balcik_bekleme",
                beklemeSesSeviyesi
            );

            float minSure =
                Mathf.Max(1f, beklemeSesMinAraligi);

            float maxSure =
                Mathf.Max(minSure, beklemeSesMaxAraligi);

            sonrakiBeklemeSesiZamani =
                Time.time + Random.Range(minSure, maxSure);
        }
    }


    // =========================================================
    // BAÞLANGIÇ VE REFERANSLAR
    // =========================================================

    private void Awake()
    {
        baslangicCani = Mathf.Max(1f, health);

        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        sprite = GetComponentInChildren<SpriteRenderer>();


        // Görselin hareket animasyonlarýný Collider'dan ayýr.
        if (sprite != null && sprite.transform == transform)
        {
            SpriteRenderer eskiSprite = sprite;

            GameObject visualChild =
                new GameObject("VisualSprite");

            visualChild.transform.SetParent(transform, false);

            visualChild.transform.localPosition = Vector3.zero;
            visualChild.transform.localRotation = Quaternion.identity;
            visualChild.transform.localScale = Vector3.one;

            SpriteRenderer childSr =
                visualChild.AddComponent<SpriteRenderer>();

            childSr.sprite = eskiSprite.sprite;
            childSr.color = eskiSprite.color;

            childSr.flipX = eskiSprite.flipX;
            childSr.flipY = eskiSprite.flipY;

            childSr.enabled = eskiSprite.enabled;

            childSr.sharedMaterial = eskiSprite.sharedMaterial;

            childSr.sortingLayerID = eskiSprite.sortingLayerID;
            childSr.sortingOrder = eskiSprite.sortingOrder;

            childSr.drawMode = eskiSprite.drawMode;
            childSr.maskInteraction = eskiSprite.maskInteraction;

            Destroy(eskiSprite);

            sprite = childSr;
        }


        gorselTransform =
            sprite != null ? sprite.transform : null;


        if (gorselTransform != null)
        {
            gorselBaslangicPos =
                gorselTransform.localPosition;

            gorselTemelOlcek =
                gorselTransform.localScale;

            if (gorselTemelOlcek.sqrMagnitude < 0.0001f)
                gorselTemelOlcek = Vector3.one;
        }


        if (sprite != null)
        {
            orijinalSprite = sprite.sprite;
            orijinalRenk = sprite.color;
        }


        GozObjeleriniHazirla();


        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            rb.interpolation =
                RigidbodyInterpolation2D.Interpolate;
        }


        waveManager =
            FindFirstObjectByType<WaveManager>();
    }


    private void Start()
    {
        OyuncuBul(false);
    }


    private void OnEnable()
    {
        isDead = false;
        atisHazirlaniyor = false;

        baslangicCani = Mathf.Max(1f, health);

        knockbackCount = 0f;
        geriTepmeSayaci = 0f;

        lastAttackTime = -999f;
        sonrakiTemasHasarZamani = 0f;

        kilitliAtisYonu = Vector2.right;


        sonrakiAtisZamani =
            Time.time +
            Random.Range(
                0.6f,
                Mathf.Max(0.9f, atisAraligi)
            );


        yurumeFaz =
            Random.Range(0f, Mathf.PI * 2f);

        yorungeYonCarpani =
            Random.value < 0.5f ? -1f : 1f;


        sonrakiYorungeDegisimi =
            Time.time +
            Random.Range(
                0.9f,
                Mathf.Max(1.1f, donusDegisimSuresi)
            );


        // Her slime'ýn ses zamanlamasýný birbirinden ayýr.
        hareketSesiAktif = false;

        sonrakiHareketSesiZamani =
            Time.time + Random.Range(0.1f, 0.4f);

        sonrakiBeklemeSesiZamani =
            Time.time + Random.Range(2.5f, 4.5f);


        if (
            rb != null &&
            rb.bodyType == RigidbodyType2D.Static
        )
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
        }


        GozleriAyarla(true);
        GorselFormuSifirla();


        if (sprite != null)
        {
            sprite.enabled = true;

            if (orijinalSprite != null)
                sprite.sprite = orijinalSprite;

            sprite.color = orijinalRenk;
        }


        if (!aktifMinikler.Contains(this))
            aktifMinikler.Add(this);


        OyuncuBul(false);
    }


    private void OnDisable()
    {
        aktifMinikler.Remove(this);

        HareketSesleriniDurdur();

        CoroutineleriDurdur();
    }


    private void OnDestroy()
    {
        isDead = true;

        aktifMinikler.Remove(this);

        CoroutineleriDurdur();
    }


    private void CoroutineleriDurdur()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (atisRoutine != null)
        {
            StopCoroutine(atisRoutine);
            atisRoutine = null;
        }

        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }

        atisHazirlaniyor = false;
    }


    private void HareketSesleriniDurdur()
    {
        hareketSesiAktif = false;
    }


    private static void OyuncuBul(bool force)
    {
        if (!force && player != null)
            return;


        if (
            GameManager.Instance != null &&
            GameManager.Instance.player != null
        )
        {
            player = GameManager.Instance.player.transform;
            return;
        }


        GameObject p =
            GameObject.FindGameObjectWithTag("Player");

        player = p != null ? p.transform : null;
    }


    // =========================================================
    // GÖZLER VE GÖRSEL
    // =========================================================

    private void GozObjeleriniHazirla()
    {
        bulunanGozler.Clear();


        if (gozObjeleri != null)
        {
            for (int i = 0; i < gozObjeleri.Length; i++)
            {
                GameObject goz = gozObjeleri[i];

                if (
                    goz != null &&
                    !bulunanGozler.Contains(goz)
                )
                {
                    bulunanGozler.Add(goz);
                }
            }
        }


        Transform[] cocuklar =
            GetComponentsInChildren<Transform>(true);


        for (int i = 0; i < cocuklar.Length; i++)
        {
            Transform t = cocuklar[i];

            if (
                t == null ||
                t == transform ||
                t == gorselTransform
            )
                continue;


            string ad = t.name.ToLowerInvariant();

            if (
                (ad.Contains("eye") || ad.Contains("goz")) &&
                !bulunanGozler.Contains(t.gameObject)
            )
            {
                bulunanGozler.Add(t.gameObject);
            }
        }
    }


    private void GozleriAyarla(bool aktif)
    {
        for (int i = 0; i < bulunanGozler.Count; i++)
        {
            if (bulunanGozler[i] != null)
                bulunanGozler[i].SetActive(aktif);
        }
    }


    private void GorselFormuSifirla()
    {
        if (gorselTransform == null)
            return;

        gorselTransform.localPosition =
            gorselBaslangicPos;

        gorselTransform.localRotation =
            Quaternion.identity;

        gorselTransform.localScale =
            gorselTemelOlcek;
    }


    private void HareketGorseliGuncelle()
    {
        if (
            !yurumeAnimasyonuAktif ||
            atisHazirlaniyor ||
            isDead ||
            gorselTransform == null
        )
            return;


        float hiz = GetCurrentSpeed();


        if (hiz > 0.1f)
        {
            yurumeFaz += Time.deltaTime * adimHizi;

            float dalga = Mathf.Sin(yurumeFaz);

            float sekme = Mathf.Abs(dalga);
            float yayilma = 1f - sekme;


            float scaleX =
                gorselTemelOlcek.x *
                (
                    1f +
                    yayilma * basikGenisleme -
                    sekme * yuksekUzama * 0.35f
                );


            float scaleY =
                gorselTemelOlcek.y *
                (
                    1f -
                    yayilma * basikGenisleme * 0.7f +
                    sekme * yuksekUzama
                );


            float yOffset =
                sekme * sekmeYuksekligi;

            float aci =
                dalga * sarkaçAcisi;


            gorselTransform.localScale =
                new Vector3(
                    scaleX,
                    scaleY,
                    gorselTemelOlcek.z
                );


            gorselTransform.localPosition =
                gorselBaslangicPos +
                new Vector3(0f, yOffset, 0f);


            gorselTransform.localRotation =
                Quaternion.Euler(0f, 0f, aci);
        }
        else
        {
            // Dururken hafif nefes alma hareketi.
            float nefes =
                Mathf.Sin(Time.time * 4.5f) * 0.035f;


            Vector3 beklemeOlcek =
                new Vector3(
                    gorselTemelOlcek.x * (1f + nefes),
                    gorselTemelOlcek.y * (1f - nefes * 0.75f),
                    gorselTemelOlcek.z
                );


            gorselTransform.localScale =
                Vector3.Lerp(
                    gorselTransform.localScale,
                    beklemeOlcek,
                    12f * Time.deltaTime
                );


            gorselTransform.localPosition =
                Vector3.Lerp(
                    gorselTransform.localPosition,
                    gorselBaslangicPos,
                    12f * Time.deltaTime
                );


            gorselTransform.localRotation =
                Quaternion.Lerp(
                    gorselTransform.localRotation,
                    Quaternion.identity,
                    12f * Time.deltaTime
                );
        }
    }


    private void FaceDirection(float dx)
    {
        if (sprite == null)
            return;

        if (dx > 0.05f)
            sprite.flipX = !varsayilanSagaBakiyor;

        else if (dx < -0.05f)
            sprite.flipX = varsayilanSagaBakiyor;
    }


    // =========================================================
    // ANA HAREKET
    // =========================================================

    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
            return;


        if (player == null)
            OyuncuBul(true);


        HareketGorseliGuncelle();


        if (knockbackCount > 0f)
        {
            knockbackCount -= Time.deltaTime;

            HareketSesleriniGuncelle(0f, false);

            if (knockbackCount <= 0f)
                SetVelocity(Vector2.zero);

            return;
        }


        if (geriTepmeSayaci > 0f)
        {
            geriTepmeSayaci -= Time.deltaTime;

            SetVelocity(geriTepmeYonu * 1.8f);

            HareketSesleriniGuncelle(0f, false);

            if (geriTepmeSayaci <= 0f)
                SetVelocity(Vector2.zero);

            return;
        }


        if (atisHazirlaniyor)
        {
            SetVelocity(Vector2.zero);

            HareketSesleriniGuncelle(0f, false);

            return;
        }


        if (
            atisYapabilsin &&
            player != null &&
            Time.time >= sonrakiAtisZamani
        )
        {
            float mesafe = Vector2.Distance(
                transform.position,
                player.position
            );


            if (
                mesafe <= atisMenzili &&
                mermiPrefab != null
            )
            {
                if (atisRoutine != null)
                    StopCoroutine(atisRoutine);

                atisRoutine =
                    StartCoroutine(AtisRoutini());

                HareketSesleriniGuncelle(0f, false);

                return;
            }


            // Menzil dýþýndaysa kýsa süre sonra tekrar kontrol et.
            sonrakiAtisZamani = Time.time + 0.3f;
        }


        if (player == null)
        {
            SetVelocity(Vector2.zero);

            HareketSesleriniGuncelle(0f);

            return;
        }


        if (Time.time >= sonrakiYorungeDegisimi)
        {
            if (Random.value < 0.65f)
                yorungeYonCarpani *= -1f;

            sonrakiYorungeDegisimi =
                Time.time +
                Random.Range(
                    0.85f,
                    Mathf.Max(1.05f, donusDegisimSuresi)
                );
        }


        Vector2 fark =
            (Vector2)(player.position - transform.position);

        float mesafeOyuncuya = fark.magnitude;


        Vector2 hedefYon =
            mesafeOyuncuya > 0.001f
            ? fark / mesafeOyuncuya
            : Vector2.right;


        Vector2 tegetYon =
            new Vector2(
                -hedefYon.y,
                hedefYon.x
            ) *
            yorungeYonCarpani;


        float mesafeEgimi = Mathf.Clamp(
            (mesafeOyuncuya - 2.4f) / 3.2f,
            -0.35f,
            1f
        );


        Vector2 yorungeHedef =
            hedefYon * mesafeEgimi +
            tegetYon * donusKatkisi;


        if (yorungeHedef.sqrMagnitude < 0.01f)
            yorungeHedef = hedefYon;


        yorungeHedef.Normalize();


        Vector2 finalYon =
            yorungeHedef + HesaplaAyrisma();


        if (finalYon.sqrMagnitude < 0.001f)
            finalYon = hedefYon;


        finalYon.Normalize();


        float hizCarpani =
            Time.time < lastAttackTime + 0.35f
            ? 0.65f
            : 1f;


        SetVelocity(
            finalYon * (moveSpeed * hizCarpani)
        );


        FaceDirection(hedefYon.x);


        // Hareket sesleri.
        HareketSesleriniGuncelle(GetCurrentSpeed());
    }


    // =========================================================
    // UZAKTAN ATIÞ
    // =========================================================

    private IEnumerator AtisRoutini()
    {
        atisHazirlaniyor = true;

        sonrakiAtisZamani =
            Time.time + Mathf.Max(0.1f, atisAraligi);


        if (player == null)
            OyuncuBul(true);


        if (player == null || mermiPrefab == null)
        {
            atisHazirlaniyor = false;
            atisRoutine = null;
            yield break;
        }


        SetVelocity(Vector2.zero);

        HareketSesleriniGuncelle(0f, false);


        // Atýþ yönü hazýrlýðýn baþýnda belirlenir.
        // Oyuncu hareket etse bile bu saldýrýnýn yönü deðiþmez.
        Vector2 yon =
            (Vector2)(player.position - transform.position);


        kilitliAtisYonu =
            yon.sqrMagnitude > 0.0001f
            ? yon.normalized
            : Vector2.right;


        FaceDirection(kilitliAtisYonu.x);


        if (sprite != null && flashRoutine == null)
            sprite.color = atisTelgrafRengi;


        // Hazýrlýk sýrasýnda hafifçe sýkýþ.
        float sure = Mathf.Max(0.05f, atisHazirlikSuresi);

        float sayac = 0f;


        while (sayac < sure && !isDead)
        {
            if (Time.timeScale > 0f)
            {
                sayac += Time.deltaTime;

                float t = Mathf.Clamp01(sayac / sure);

                float yumusakT = Mathf.SmoothStep(0f, 1f, t);


                if (gorselTransform != null)
                {
                    gorselTransform.localScale =
                        new Vector3(
                            gorselTemelOlcek.x *
                            (1f + 0.20f * yumusakT),

                            gorselTemelOlcek.y *
                            (1f - 0.12f * yumusakT),

                            gorselTemelOlcek.z
                        );
                }
            }

            yield return null;
        }


        if (isDead)
        {
            atisHazirlaniyor = false;
            atisRoutine = null;
            yield break;
        }


        // Balçýk tükürme sesi yalnýzca mermi fýrlatýlýrken.
        SesCal(
            "balcik_tukurme",
            tukurmeSesSeviyesi
        );


        // Mermi artýk kilitlenen yöne gönderilir.
        MermiAt(kilitliAtisYonu);


        lastAttackTime = Time.time;

        geriTepmeYonu = -kilitliAtisYonu;
        geriTepmeSayaci = 0.14f;


        if (gorselTransform != null)
        {
            gorselTransform.localScale =
                new Vector3(
                    gorselTemelOlcek.x * 0.82f,
                    gorselTemelOlcek.y * 1.18f,
                    gorselTemelOlcek.z
                );
        }


        // Atýþ sonrasý kýsa geri tepme.
        yield return new WaitForSeconds(0.12f);


        if (!isDead)
        {
            if (sprite != null && flashRoutine == null)
                sprite.color = orijinalRenk;

            GorselFormuSifirla();
        }


        atisHazirlaniyor = false;
        atisRoutine = null;
    }


    private void MermiAt(Vector2 yon)
    {
        if (
            mermiPrefab == null ||
            yon.sqrMagnitude < 0.0001f
        )
            return;


        yon.Normalize();


        Vector3 pos = atisNoktasi != null
            ? atisNoktasi.position
            : (Vector3)(
                (Vector2)transform.position +
                yon * 0.35f
            );


        float aci =
            Mathf.Atan2(yon.y, yon.x) *
            Mathf.Rad2Deg;


        GameObject mermi = Instantiate(
            mermiPrefab,
            pos,
            Quaternion.Euler(0f, 0f, aci)
        );


        MinikEnemy1_Projectile proj =
            mermi.GetComponent<MinikEnemy1_Projectile>();


        if (proj != null)
        {
            proj.hasar = Mathf.Max(1, mermiHasari);

            proj.varsayilanHiz =
                Mathf.Max(0.1f, mermiHizi);

            proj.YonAyarla(yon);

            return;
        }


        // Özel projectile scripti yoksa Rigidbody2D kullan.
        Rigidbody2D mermiRb =
            mermi.GetComponent<Rigidbody2D>();


        if (mermiRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            mermiRb.linearVelocity = yon * mermiHizi;
#else
            mermiRb.velocity = yon * mermiHizi;
#endif
        }


        mermi.SendMessage(
            "HasarAyarla",
            Mathf.Max(1, mermiHasari),
            SendMessageOptions.DontRequireReceiver
        );


        mermi.SendMessage(
            "YonAyarla",
            yon,
            SendMessageOptions.DontRequireReceiver
        );
    }


    // =========================================================
    // AYRIÞMA
    // =========================================================

    private Vector2 HesaplaAyrisma()
    {
        if (
            ayrismaMesafesi <= 0.01f ||
            ayrismaGucu <= 0.01f
        )
            return Vector2.zero;


        Vector2 itme = Vector2.zero;
        int komsuSayisi = 0;


        for (
            int i = aktifMinikler.Count - 1;
            i >= 0;
            i--
        )
        {
            MinikEnemy1 diger = aktifMinikler[i];


            if (diger == null)
            {
                aktifMinikler.RemoveAt(i);
                continue;
            }


            if (diger == this || diger.isDead)
                continue;


            Vector2 fark =
                (Vector2)(
                    transform.position -
                    diger.transform.position
                );


            float mesafe = fark.magnitude;


            if (
                mesafe > 0.001f &&
                mesafe < ayrismaMesafesi
            )
            {
                float oran =
                    1f - mesafe / ayrismaMesafesi;

                itme +=
                    fark / mesafe *
                    (oran * oran);

                komsuSayisi++;
            }
        }


        if (komsuSayisi == 0)
            return Vector2.zero;


        return (itme / komsuSayisi) * ayrismaGucu;
    }


    // =========================================================
    // FÝZÝK
    // =========================================================

    private float GetCurrentSpeed()
    {
        if (rb == null)
            return 0f;

#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity.magnitude;
#else
        return rb.velocity.magnitude;
#endif
    }


    private void SetVelocity(Vector2 vel)
    {
        if (
            rb == null ||
            !rb.simulated ||
            rb.bodyType == RigidbodyType2D.Static
        )
            return;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = vel;
#else
        rb.velocity = vel;
#endif
    }


    // =========================================================
    // DALGA ÖLÇEKLEME
    // =========================================================

    public void DalgaOlcekle(
        float canCarpani,
        float hasarCarpani,
        float hizCarpani,
        float mermiHasarCarpani = 1f
    )
    {
        health *= Mathf.Max(0.05f, canCarpani);

        baslangicCani = Mathf.Max(1f, health);


        damage = Mathf.Max(
            1,
            Mathf.RoundToInt(
                damage * Mathf.Max(0.05f, hasarCarpani)
            )
        );


        mermiHasari = Mathf.Max(
            1,
            Mathf.RoundToInt(
                mermiHasari *
                Mathf.Max(0.05f, mermiHasarCarpani)
            )
        );


        moveSpeed *= Mathf.Max(0.05f, hizCarpani);
    }


    public void SetStats(float newH, float newS)
    {
        health = Mathf.Max(1f, newH);

        baslangicCani = health;

        moveSpeed = Mathf.Max(0f, newS);
    }


    public void SetStats(
        float newH,
        float newS,
        int newDamage,
        float newCooldown = -1f
    )
    {
        health = Mathf.Max(1f, newH);

        baslangicCani = health;

        moveSpeed = Mathf.Max(0f, newS);

        damage = Mathf.Max(1, newDamage);


        if (newCooldown > 0.1f)
            attackCooldown = newCooldown;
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
        Vector2 knockbackDir
    )
    {
        if (isDead || amount <= 0f)
            return;


        health -= amount;


        // Hasar alýnýrken devam eden atýþý iptal et.
        if (atisRoutine != null)
        {
            StopCoroutine(atisRoutine);
            atisRoutine = null;
        }


        atisHazirlaniyor = false;

        geriTepmeSayaci = 0f;

        GorselFormuSifirla();


        if (knockbackDir.sqrMagnitude > 0.0001f)
        {
            sonDarbeYonu = knockbackDir.normalized;
        }
        else if (player != null)
        {
            Vector2 yon =
                (Vector2)(transform.position - player.position);

            if (yon.sqrMagnitude > 0.0001f)
                sonDarbeYonu = yon.normalized;
        }


        float direnc =
            Mathf.Clamp01(knockbackResistance);

        float itmeCarpani =
            4.5f * (1f - direnc);


        knockbackCount =
            Mathf.Max(
                0f,
                knockbackLength * (1f - direnc)
            );


        if (
            sonDarbeYonu.sqrMagnitude > 0.0001f &&
            itmeCarpani > 0.01f
        )
        {
            SetVelocity(
                sonDarbeYonu * itmeCarpani
            );
        }
        else
        {
            knockbackCount = 0f;

            SetVelocity(Vector2.zero);
        }


        if (hasarYazisiPrefab != null)
        {
            Vector3 yaziPozisyonu =
                transform.position +
                new Vector3(0f, -1.2f, 0f);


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


        if (health <= 0f)
        {
            Die();
            return;
        }


        // Ölümcül olmayan darbede hasar sesi.
        SesCal(
            "balcik_hasar",
            hasarSesSeviyesi
        );
    }


    private IEnumerator FlashWhite()
    {
        if (sprite == null || isDead)
        {
            flashRoutine = null;
            yield break;
        }


        sprite.color = hasarParlamaRengi;

        yield return new WaitForSeconds(0.1f);


        if (sprite != null && !isDead)
            sprite.color = orijinalRenk;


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

        // Ölüm sesi yalnýzca bir kez çalar.
        SesCal(
            "balcik_olum",
            olumSesSeviyesi
        );

        HareketSesleriniDurdur();

        gameObject.tag = "Untagged";

        atisHazirlaniyor = false;

        aktifMinikler.Remove(this);


        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }


        if (atisRoutine != null)
        {
            StopCoroutine(atisRoutine);
            atisRoutine = null;
        }


        GozleriAyarla(false);


        // Öncelik özel ceset prefab'ýnda.
        if (olumCesetPrefab != null)
        {
            if (sprite != null)
                sprite.enabled = false;


            GameObject cesetObj = Instantiate(
                olumCesetPrefab,
                transform.position,
                Quaternion.identity
            );


            // Prefab'ýn kendi ölçeðini koru.
            cesetObj.transform.localScale *=
                Mathf.Max(0.05f, cesetOlcekCarpani);


            if (sprite != null && cesetObj != null)
            {
                SpriteRenderer[] cesetSpriteListesi =
                    cesetObj.GetComponentsInChildren<SpriteRenderer>(true);

                foreach (SpriteRenderer cesetSprite in cesetSpriteListesi)
                {
                    cesetSprite.sortingLayerID = sprite.sortingLayerID;
                    cesetSprite.sortingOrder = sprite.sortingOrder - 1;
                }
            }


            Destroy(
                cesetObj,
                Mathf.Max(0.15f, cesetKalmaSuresi)
            );
        }
        else if (olumSprite != null && sprite != null)
        {
            sprite.sprite = olumSprite;

            sprite.color = Color.white;

            sprite.sortingOrder =
                Mathf.Max(0, sprite.sortingOrder - 1);


            if (gorselTransform != null)
            {
                gorselTransform.localPosition =
                    gorselBaslangicPos;

                gorselTransform.localRotation =
                    Quaternion.identity;

                gorselTransform.localScale =
                    gorselTemelOlcek *
                    Mathf.Max(0.05f, cesetOlcekCarpani);
            }
        }
        else
        {
            if (gorselTransform != null)
            {
                float yatayEgim =
                    sonDarbeYonu.x >= 0f ? -14f : 14f;


                gorselTransform.localPosition =
                    gorselBaslangicPos +
                    new Vector3(0f, -0.06f, 0f);


                gorselTransform.localRotation =
                    Quaternion.Euler(0f, 0f, yatayEgim);


                gorselTransform.localScale =
                    new Vector3(
                        gorselTemelOlcek.x *
                        cesetYayilmaOrani *
                        Mathf.Max(0.05f, cesetOlcekCarpani),

                        gorselTemelOlcek.y *
                        cesetYukseklikOrani *
                        Mathf.Max(0.05f, cesetOlcekCarpani),

                        gorselTemelOlcek.z
                    );
            }


            if (sprite != null)
            {
                sprite.color = cesetRengi;

                sprite.sortingOrder =
                    Mathf.Max(0, sprite.sortingOrder - 1);
            }
        }


        if (KameraTakip.Instance != null)
            KameraTakip.Instance.FerahlamaTepkisi(0.14f);


        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        if (waveManager != null)
            waveManager.EnemyDied();


        if (GameManager.Instance != null)
            GameManager.Instance.AddKill();


        if (player == null)
            OyuncuBul(true);


        if (player != null)
        {
            PlayerMovement pScript =
                player.GetComponentInParent<PlayerMovement>() ??
                player.GetComponent<PlayerMovement>();

            if (pScript != null)
            {
                int altSinir = Mathf.Min(minGold, maxGold);
                int ustSinir = Mathf.Max(minGold, maxGold);

                int verilecekAltin =
                    Random.Range(altSinir, ustSinir + 1);

                if (verilecekAltin > 0)
                    pScript.AddGold(verilecekAltin);
            }
        }


        if (col != null)
            col.enabled = false;


        if (rb != null)
        {
            if (
                olumSavrulmaGucu > 0.01f &&
                sonDarbeYonu.sqrMagnitude > 0.001f
            )
            {
                SetVelocity(
                    sonDarbeYonu * olumSavrulmaGucu
                );
            }
            else
            {
                SetVelocity(Vector2.zero);
            }
        }


        KanBiriktisiOlustur();

        XPOlustur();

        CanKirintisiOlustur();


        deathRoutine = StartCoroutine(
            OlumVeSonmeRoutini(
                Mathf.Max(0.15f, cesetKalmaSuresi)
            )
        );
    }


    private IEnumerator OlumVeSonmeRoutini(
        float toplamSure
    )
    {
        yield return new WaitForSeconds(0.16f);


        if (rb != null)
        {
            SetVelocity(Vector2.zero);

            rb.bodyType = RigidbodyType2D.Static;
        }


        float sonmeSuresi =
            Mathf.Min(1.2f, toplamSure * 0.12f);

        float beklemeSuresi =
            Mathf.Max(
                0f,
                toplamSure - sonmeSuresi - 0.16f
            );


        if (beklemeSuresi > 0f)
            yield return new WaitForSeconds(beklemeSuresi);


        if (
            sprite != null &&
            sprite.enabled &&
            sonmeSuresi > 0.01f
        )
        {
            float t = 0f;

            Color baslangic = sprite.color;


            Color hedefRenk = kulEfektiIleSonme
                ? new Color(0.12f, 0.12f, 0.14f, 0f)
                : new Color(
                    baslangic.r,
                    baslangic.g,
                    baslangic.b,
                    0f
                );


            while (t < sonmeSuresi && sprite != null)
            {
                if (Time.timeScale > 0f)
                {
                    t += Time.deltaTime;

                    float oran =
                        Mathf.Clamp01(t / sonmeSuresi);

                    sprite.color =
                        Color.Lerp(
                            baslangic,
                            hedefRenk,
                            oran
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
    // GANÝMET
    // =========================================================

    private void KanBiriktisiOlustur()
    {
        if (
            kanBirikintisiPrefablari == null ||
            kanBirikintisiPrefablari.Length == 0
        )
            return;


        int rastgeleIndex = Random.Range(
            0,
            kanBirikintisiPrefablari.Length
        );


        GameObject prefab =
            kanBirikintisiPrefablari[rastgeleIndex];

        if (prefab == null)
            return;


        Quaternion rot = kanIzindeRastgeleDondur
            ? Quaternion.Euler(
                0f,
                0f,
                Random.Range(0f, 360f)
            )
            : Quaternion.identity;


        Instantiate(
            prefab,
            transform.position,
            rot
        );
    }


    private void XPOlustur()
    {
        if (xpKristaliPrefab == null)
            return;


        Vector2 offset =
            Random.insideUnitCircle *
            xpDagilmaYaricapi;


        Instantiate(
            xpKristaliPrefab,
            transform.position +
            new Vector3(offset.x, offset.y, 0f),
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
                new Vector3(offset.x, offset.y, 0f) +
                new Vector3(extraOffset.x, extraOffset.y, 0f),
                Quaternion.identity
            );
        }
    }


    private void CanKirintisiOlustur()
    {
        if (
            canKirintisiPrefab == null ||
            Random.value >= canKirintisiSansi
        )
            return;


        Vector2 offset =
            Random.insideUnitCircle *
            xpDagilmaYaricapi;


        Instantiate(
            canKirintisiPrefab,
            transform.position +
            new Vector3(offset.x, offset.y, 0f),
            Quaternion.identity
        );
    }


    // =========================================================
    // OYUNCUYA TEMAS HASARI
    // =========================================================

    private bool OyuncuColliderMi(Collider2D other)
    {
        if (other == null)
            return false;


        if (
            other.GetComponentInParent<PlayerMovement>() != null
        )
            return true;


        if (other.CompareTag("Player"))
            return true;


        Rigidbody2D digerRb = other.attachedRigidbody;

        if (
            digerRb != null &&
            digerRb.CompareTag("Player")
        )
            return true;


        if (player != null)
        {
            Transform digerTransform = other.transform;

            if (
                digerTransform == player ||
                digerTransform.IsChildOf(player)
            )
                return true;
        }


        return false;
    }


    private void TemasHasariUygula(Collider2D other)
    {
        if (
            isDead ||
            other == null ||
            !OyuncuColliderMi(other)
        )
            return;


        // Birden fazla Collider olsa bile ayný temas tek hasar üretir.
        if (Time.time < sonrakiTemasHasarZamani)
            return;


        IDamageable dmg =
            other.GetComponentInParent<IDamageable>() ??
            other.GetComponent<IDamageable>();


        if (dmg != null)
        {
            dmg.TakeDamage(damage);
        }
        else
        {
            PlayerMovement pScript =
                other.GetComponentInParent<PlayerMovement>() ??
                other.GetComponent<PlayerMovement>();

            if (pScript != null)
                pScript.TakeDamage(damage);
            else
                return;
        }


        sonrakiTemasHasarZamani =
            Time.time +
            Mathf.Max(0.05f, attackCooldown);
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision == null)
            return;

        TemasHasariUygula(collision.collider);
    }


    private void OnTriggerStay2D(Collider2D other)
    {
        TemasHasariUygula(other);
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        if (ayrismaMesafesi > 0f)
        {
            Gizmos.color =
                new Color(0.3f, 0.8f, 1f, 0.35f);

            Gizmos.DrawWireSphere(
                transform.position,
                ayrismaMesafesi
            );
        }


        if (atisYapabilsin && atisMenzili > 0f)
        {
            Gizmos.color =
                new Color(0.72f, 0.55f, 0.82f, 0.35f);

            Gizmos.DrawWireSphere(
                transform.position,
                atisMenzili
            );
        }
    }
}
