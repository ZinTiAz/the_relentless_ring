using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BalikEnemy : MonoBehaviour, IDamageable
{
    // =========================================================
    // TEMEL NITELIKLER
    // =========================================================

    [Header("Temel Nitelikler")]
    public float health = 22f;
    public float moveSpeed = 2.7f;
    public int damage = 12;
    public float attackCooldown = 0.8f;
    public float knockbackLength = 0.16f;

    [Range(0f, 1f)]
    public float knockbackResistance = 0.25f;


    // =========================================================
    // DASH SALDIRISI
    // =========================================================

    [Header("Düz Hat Dash Saldýrýsý")]
    public float dashTriggerRange = 5.5f;
    public float dashPreparationTime = 0.32f;
    public float dashSpeed = 10.5f;
    public float dashDuration = 0.34f;
    public float dashCooldown = 1.6f;
    public float predictionTime = 0.18f;
    public float recoveryDuration = 0.48f;


    // =========================================================
    // YUZME / BROTATO TARZI HAREKET
    // =========================================================

    [Header("Yüzme / Brotato Tarzý Hareket")]
    public bool yurumeAnimasyonuAktif = true;
    public float adimHizi = 9.5f;

    [Range(0f, 0.45f)]
    public float basikGenisleme = 0.18f;

    [Range(0f, 0.45f)]
    public float yuksekUzama = 0.16f;

    public float sarkaçAcisi = 3.5f;
    public float sekmeYuksekligi = 0.025f;

    [Header("Dash Görsel Hareketi")]
    public float dashUzama = 1.3f;
    public float dashBasikligi = 0.78f;
    public float hazirlikBasikligi = 0.88f;
    public float dashEgimCarpani = 0.15f;


    // =========================================================
    // GORSEL TEPKI VE OLUM CESEDI
    // =========================================================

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


    // =========================================================
    // EKONOMI VE GANIMET
    // =========================================================

    [Header("Ekonomi ve Ganimet")]
    public int minGold = 1;
    public int maxGold = 3;

    public float xpDagilmaYaricapi = 0.35f;

    [Range(0f, 1f)]
    public float ekstraKristalSansi = 0.15f;

    public GameObject canKirintisiPrefab;

    [Range(0f, 1f)]
    public float canKirintisiSansi = 0.05f;


    // =========================================================
    // EFEKTLER
    // =========================================================

    [Header("Efektler")]
    public GameObject vurusEfektiPrefab;
    public GameObject xpKristaliPrefab;
    public GameObject hasarYazisiPrefab;
    public GameObject[] kanBirikintisiPrefablari;


    // =========================================================
    // DASH IZ EFEKTI
    // =========================================================

    [Header("Dash Ýz Efekti")]
    public TrailRenderer dashTrail;


    // =========================================================
    // SESLER
    // =========================================================

    [Header("Ses Dosyalarý")]
    public string yuzmeSesAdi = "balik_yuzme";
    public string beklemeSesAdi = "balik_bekleme";
    public string dashHazirlikSesAdi = "balik_dash_hazirlik";
    public string dashSesAdi = "balik_dash";
    public string isirikSesAdi = "balik_isirik";
    public string hasarSesAdi = "balik_hasar";
    public string olumSesAdi = "balik_olum";
    public string kanSicramaSesAdi = "kan_sicrama";


    [Header("Ses Seviyeleri")]

    [Range(0f, 1f)]
    public float yuzmeSesSeviyesi = 0.35f;

    [Range(0f, 1f)]
    public float beklemeSesSeviyesi = 0.25f;

    [Range(0f, 1f)]
    public float dashHazirlikSesSeviyesi = 0.65f;

    [Range(0f, 1f)]
    public float dashSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float isirikSesSeviyesi = 0.8f;

    [Range(0f, 1f)]
    public float hasarSesSeviyesi = 0.7f;

    [Range(0f, 1f)]
    public float olumSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float kanSicramaSesSeviyesi = 0.45f;


    [Header("Ses Zamanlamasý")]
    [Min(0.05f)]
    public float yuzmeSesiMinAraligi = 0.55f;

    [Min(0.05f)]
    public float yuzmeSesiMaxAraligi = 0.85f;

    [Min(0.1f)]
    public float beklemeSesiMinAraligi = 3f;

    [Min(0.1f)]
    public float beklemeSesiMaxAraligi = 5f;

    [Min(0.05f)]
    public float hasarSesiTekrarAraligi = 0.14f;


    // =========================================================
    // DAHILI VERILER
    // =========================================================

    private enum HareketDurumu
    {
        Takip,
        Hazirlik,
        Dash,
        Toparlanma
    }

    private static readonly List<BalikEnemy> aktifBaliklar =
        new List<BalikEnemy>();

    private Rigidbody2D rb;
    private Collider2D col;

    private SpriteRenderer sprite;
    private Transform gorselTransform;

    private WaveManager waveManager;
    private Transform player;
    private Rigidbody2D playerRb;

    private readonly List<GameObject> bulunanGozler =
        new List<GameObject>();

    private Sprite orijinalSprite;
    private Color orijinalRenk = Color.white;

    private Vector3 gorselBaslangicPos;
    private Vector3 gorselTemelOlcek = Vector3.one;
    private Quaternion gorselBaslangicRotasyonu =
        Quaternion.identity;

    private string orijinalTag;

    private float baslangicCani;
    private int baslangicHasari;
    private float baslangicHizi;

    private float knockbackCount;
    private float sonrakiTemasHasarZamani;

    private float sonrakiYuzmeSesiZamani;
    private float sonrakiBeklemeSesiZamani;
    private float sonrakiHasarSesiZamani;

    private float yurumeFaz;

    private float dashSayaci;
    private float dashCooldownSayaci;

    private float recoverySayaci;

    private Vector2 kilitliDashYonu;
    private Vector2 desiredVelocity;
    private Vector2 sonDarbeYonu;

    private HareketDurumu state = HareketDurumu.Takip;

    private bool isDead;

    private Coroutine flashRoutine;
    private Coroutine deathRoutine;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        baslangicCani = Mathf.Max(1f, health);
        baslangicHasari = Mathf.Max(1, damage);
        baslangicHizi = Mathf.Max(0f, moveSpeed);

        orijinalTag = gameObject.tag;

        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        sprite = GetComponentInChildren<SpriteRenderer>(true);

        // Görsel animasyonlarýný Collider'dan ayýr.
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

            gorselBaslangicRotasyonu =
                gorselTransform.localRotation;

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

        waveManager = FindFirstObjectByType<WaveManager>();
    }


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        OyuncuBul(false);
    }


    // =========================================================
    // ENABLE
    // =========================================================

    private void OnEnable()
    {
        isDead = false;

        if (!string.IsNullOrEmpty(orijinalTag))
            gameObject.tag = orijinalTag;

        knockbackCount = 0f;
        sonrakiTemasHasarZamani = 0f;
        sonrakiHasarSesiZamani = 0f;

        sonrakiYuzmeSesiZamani = 0f;
        sonrakiBeklemeSesiZamani = 0f;

        desiredVelocity = Vector2.zero;
        sonDarbeYonu = Vector2.zero;

        state = HareketDurumu.Takip;

        dashSayaci = 0f;
        recoverySayaci = 0f;

        dashCooldownSayaci =
            Random.Range(0.35f, 0.9f);

        kilitliDashYonu = Vector2.right;

        yurumeFaz =
            Random.Range(0f, Mathf.PI * 2f);

        if (rb != null)
        {
            if (rb.bodyType == RigidbodyType2D.Static)
                rb.bodyType = RigidbodyType2D.Dynamic;

            SetVelocity(Vector2.zero);
        }

        if (col != null)
            col.enabled = true;

        GozleriAyarla(true);
        GorselFormuSifirla();

        if (sprite != null)
        {
            sprite.enabled = true;

            if (orijinalSprite != null)
                sprite.sprite = orijinalSprite;

            sprite.color = orijinalRenk;
        }

        if (dashTrail != null)
        {
            dashTrail.enabled = false;
            dashTrail.emitting = false;
            dashTrail.Clear();
        }

        if (!aktifBaliklar.Contains(this))
            aktifBaliklar.Add(this);

        OyuncuBul(false);
    }


    // =========================================================
    // DISABLE / DESTROY
    // =========================================================

    private void OnDisable()
    {
        aktifBaliklar.Remove(this);

        CoroutineleriDurdur();

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
            dashTrail.enabled = false;
        }
    }


    private void OnDestroy()
    {
        aktifBaliklar.Remove(this);
        CoroutineleriDurdur();
    }


    private void CoroutineleriDurdur()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }
    }


    // =========================================================
    // SES SISTEMI
    // =========================================================

    private void SesCal(string sesAdi, float seviye)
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


    private float RastgeleSesAraligi(float min, float max)
    {
        float alt = Mathf.Max(0.05f, Mathf.Min(min, max));
        float ust = Mathf.Max(alt, Mathf.Max(min, max));

        return Random.Range(alt, ust);
    }


    private void SesleriGuncelle()
    {
        if (
            AudioManager.Instance == null ||
            isDead
        )
            return;

        // Dash ve hazýrlýk sýrasýnda yüzme sesi çalma.
        if (state != HareketDurumu.Takip)
        {
            sonrakiYuzmeSesiZamani = 0f;
            sonrakiBeklemeSesiZamani = 0f;
            return;
        }

        bool hareketEdiyor =
            desiredVelocity.sqrMagnitude > 0.25f;

        if (hareketEdiyor)
        {
            sonrakiBeklemeSesiZamani = 0f;

            if (sonrakiYuzmeSesiZamani <= 0f)
            {
                sonrakiYuzmeSesiZamani =
                    Time.time + Random.Range(0.1f, 0.2f);
            }

            if (Time.time >= sonrakiYuzmeSesiZamani)
            {
                SesCal(
                    yuzmeSesAdi,
                    yuzmeSesSeviyesi
                );

                sonrakiYuzmeSesiZamani =
                    Time.time + RastgeleSesAraligi(
                        yuzmeSesiMinAraligi,
                        yuzmeSesiMaxAraligi
                    );
            }
        }
        else
        {
            sonrakiYuzmeSesiZamani = 0f;

            if (sonrakiBeklemeSesiZamani <= 0f)
            {
                sonrakiBeklemeSesiZamani =
                    Time.time + RastgeleSesAraligi(
                        beklemeSesiMinAraligi,
                        beklemeSesiMaxAraligi
                    );
            }

            if (Time.time >= sonrakiBeklemeSesiZamani)
            {
                SesCal(
                    beklemeSesAdi,
                    beklemeSesSeviyesi
                );

                sonrakiBeklemeSesiZamani =
                    Time.time + RastgeleSesAraligi(
                        beklemeSesiMinAraligi,
                        beklemeSesiMaxAraligi
                    );
            }
        }
    }


    // =========================================================
    // OYUNCUYU BUL
    // =========================================================

    private void OyuncuBul(bool force)
    {
        if (!force && player != null)
            return;

        player = null;
        playerRb = null;

        if (
            GameManager.Instance != null &&
            GameManager.Instance.player != null
        )
        {
            player = GameManager.Instance.player.transform;
        }
        else
        {
            GameObject p =
                GameObject.FindGameObjectWithTag("Player");

            if (p != null)
                player = p.transform;
        }

        if (player != null)
        {
            playerRb = player.GetComponent<Rigidbody2D>();

            if (playerRb == null)
                playerRb = player.GetComponentInParent<Rigidbody2D>();

            if (playerRb == null)
                playerRb = player.GetComponentInChildren<Rigidbody2D>();
        }
    }


    // =========================================================
    // GOZLER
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


    // =========================================================
    // GORSEL SIFIRLAMA
    // =========================================================

    private void GorselFormuSifirla()
    {
        if (gorselTransform == null)
            return;

        gorselTransform.localPosition =
            gorselBaslangicPos;

        gorselTransform.localRotation =
            gorselBaslangicRotasyonu;

        gorselTransform.localScale =
            gorselTemelOlcek;
    }


    // =========================================================
    // ANA UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
            return;

        if (player == null)
            OyuncuBul(true);

        dashCooldownSayaci -= Time.deltaTime;

        if (knockbackCount > 0f)
        {
            knockbackCount -= Time.deltaTime;

            if (knockbackCount <= 0f)
                SetVelocity(Vector2.zero);

            desiredVelocity = Vector2.zero;

            HareketGorseliGuncelle();

            return;
        }

        if (player == null)
        {
            desiredVelocity = Vector2.zero;

            HareketGorseliGuncelle();
            SesleriGuncelle();

            return;
        }

        switch (state)
        {
            case HareketDurumu.Takip:
                TakipHareketi();
                break;

            case HareketDurumu.Hazirlik:
                HazirlikHareketi();
                break;

            case HareketDurumu.Dash:
                DashHareketi();
                break;

            case HareketDurumu.Toparlanma:
                ToparlanmaHareketi();
                break;
        }

        HareketGorseliGuncelle();
        SesleriGuncelle();
    }


    private void FixedUpdate()
    {
        if (isDead || rb == null)
            return;

        if (knockbackCount > 0f)
            return;

        SetVelocity(desiredVelocity);
    }


    // =========================================================
    // TAKIP HAREKETI
    // =========================================================

    private void TakipHareketi()
    {
        Vector2 fark =
            (Vector2)(player.position - transform.position);

        float mesafe = fark.magnitude;

        Vector2 hedefYon =
            mesafe > 0.001f
            ? fark / mesafe
            : Vector2.right;

        Vector2 ayrisma = HesaplaAyrisma();

        Vector2 finalYon = hedefYon * moveSpeed + ayrisma;

        // Ayrýþma düþmanýn hareketini aþýrý hýzlandýrmasýn.
        float hizSiniri = Mathf.Max(0f, moveSpeed * 1.25f);

        desiredVelocity =
            hizSiniri > 0f
            ? Vector2.ClampMagnitude(finalYon, hizSiniri)
            : Vector2.zero;

        FaceDirection(hedefYon.x);

        if (
            dashCooldownSayaci <= 0f &&
            mesafe <= dashTriggerRange &&
            mesafe > 0.1f
        )
        {
            DashHazirliginiBaslat();
        }
    }


    // =========================================================
    // DASH HAZIRLIGI
    // =========================================================

    private void DashHazirliginiBaslat()
    {
        Vector2 tahminiOyuncuPozisyonu = player.position;

        if (playerRb != null)
        {
            tahminiOyuncuPozisyonu +=
                GetPlayerVelocity() *
                Mathf.Clamp(predictionTime, 0f, 0.4f);
        }

        kilitliDashYonu =
            (tahminiOyuncuPozisyonu -
            (Vector2)transform.position).normalized;

        if (kilitliDashYonu.sqrMagnitude < 0.001f)
            kilitliDashYonu = Vector2.right;

        state = HareketDurumu.Hazirlik;

        dashSayaci = Mathf.Max(0.05f, dashPreparationTime);

        desiredVelocity = Vector2.zero;

        FaceDirection(kilitliDashYonu.x);

        // Dash hazýrlýk sesi.
        SesCal(
            dashHazirlikSesAdi,
            dashHazirlikSesSeviyesi
        );
    }


    // =========================================================
    // DASH HAZIRLIK SURESI
    // =========================================================

    private void HazirlikHareketi()
    {
        dashSayaci -= Time.deltaTime;

        desiredVelocity = Vector2.zero;

        if (dashSayaci <= 0f)
        {
            state = HareketDurumu.Dash;

            dashSayaci = Mathf.Max(0.05f, dashDuration);

            dashCooldownSayaci =
                Mathf.Max(0.1f, dashCooldown);

            if (dashTrail != null)
            {
                dashTrail.Clear();
                dashTrail.enabled = true;
                dashTrail.emitting = true;
            }

            // Gerçek dash baþlangýç sesi.
            SesCal(
                dashSesAdi,
                dashSesSeviyesi
            );
        }
    }


    // =========================================================
    // DASH
    // =========================================================

    private void DashHareketi()
    {
        dashSayaci -= Time.deltaTime;

        desiredVelocity =
            kilitliDashYonu * Mathf.Max(0f, dashSpeed);

        if (dashSayaci <= 0f)
        {
            state = HareketDurumu.Toparlanma;

            recoverySayaci =
                Mathf.Max(0.05f, recoveryDuration);

            if (dashTrail != null)
                dashTrail.emitting = false;
        }
    }


    // =========================================================
    // DASH SONRASI TOPARLANMA
    // =========================================================

    private void ToparlanmaHareketi()
    {
        recoverySayaci -= Time.deltaTime;

        desiredVelocity = Vector2.Lerp(
            desiredVelocity,
            Vector2.zero,
            Time.deltaTime * 9f
        );

        if (recoverySayaci <= 0f)
        {
            state = HareketDurumu.Takip;
            desiredVelocity = Vector2.zero;

            if (dashTrail != null)
            {
                dashTrail.emitting = false;
                dashTrail.enabled = false;
            }
        }
    }


    // =========================================================
    // DUSMANLAR ARASI AYRISMA
    // =========================================================

    private Vector2 HesaplaAyrisma()
    {
        const float ayrismaMesafesi = 0.9f;
        const float ayrismaGucu = 1.5f;

        Vector2 itme = Vector2.zero;
        int komsuSayisi = 0;

        for (
            int i = aktifBaliklar.Count - 1;
            i >= 0;
            i--
        )
        {
            BalikEnemy diger = aktifBaliklar[i];

            if (diger == null)
            {
                aktifBaliklar.RemoveAt(i);
                continue;
            }

            if (
                diger == this ||
                diger.isDead
            )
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
                    fark.normalized *
                    oran;

                komsuSayisi++;
            }
        }

        if (komsuSayisi == 0)
            return Vector2.zero;

        return
            (itme / komsuSayisi) * ayrismaGucu;
    }


    // =========================================================
    // GORSEL ANIMASYON
    // =========================================================

    private void HareketGorseliGuncelle()
    {
        if (
            !yurumeAnimasyonuAktif ||
            isDead ||
            gorselTransform == null
        )
            return;

        Vector3 scale = gorselTemelOlcek;
        Vector3 position = gorselBaslangicPos;

        Vector2 hareketYon = desiredVelocity;

        if (
            state == HareketDurumu.Hazirlik ||
            state == HareketDurumu.Dash
        )
        {
            hareketYon = kilitliDashYonu;
        }

        if (hareketYon.sqrMagnitude > 0.01f)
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

            scale.x = scaleX;
            scale.y = scaleY;

            position.y += yOffset;

            gorselTransform.localRotation =
                Quaternion.Euler(0f, 0f, aci);
        }
        else
        {
            float nefes =
                Mathf.Sin(Time.time * 4f) * 0.025f;

            scale.x *= 1f + nefes;
            scale.y *= 1f - nefes * 0.75f;

            gorselTransform.localRotation =
                Quaternion.Lerp(
                    gorselTransform.localRotation,
                    gorselBaslangicRotasyonu,
                    10f * Time.deltaTime
                );
        }

        if (state == HareketDurumu.Hazirlik)
        {
            scale.x *= hazirlikBasikligi;
            scale.y *= 1.08f;
        }
        else if (state == HareketDurumu.Dash)
        {
            scale.x *= dashUzama;
            scale.y *= dashBasikligi;
        }

        gorselTransform.localScale = scale;
        gorselTransform.localPosition = position;

        FaceDirection(hareketYon.x);

        if (hareketYon.sqrMagnitude > 0.01f)
        {
            float aci =
                Mathf.Atan2(
                    hareketYon.y,
                    Mathf.Abs(hareketYon.x)
                ) * Mathf.Rad2Deg * dashEgimCarpani;

            if (hareketYon.x < 0f)
                aci *= -1f;

            if (state == HareketDurumu.Dash)
                aci *= 1.3f;

            gorselTransform.localRotation =
                gorselBaslangicRotasyonu *
                Quaternion.Euler(0f, 0f, aci);
        }
    }


    // =========================================================
    // SPRITE YONU
    // =========================================================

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
    // OYUNCU HIZI
    // =========================================================

    private Vector2 GetPlayerVelocity()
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
    // FIZIK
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


    private void SetVelocity(Vector2 velocity)
    {
        if (
            rb == null ||
            !rb.simulated ||
            rb.bodyType == RigidbodyType2D.Static
        )
            return;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }


    // =========================================================
    // DALGA OLCEKLEME
    // =========================================================

    public void DalgaOlcekle(
        float canCarpani,
        float hasarCarpani,
        float hizCarpani
    )
    {
        health =
            baslangicCani *
            Mathf.Max(0.05f, canCarpani);

        damage = Mathf.Max(
            1,
            Mathf.RoundToInt(
                baslangicHasari *
                Mathf.Max(0.05f, hasarCarpani)
            )
        );

        moveSpeed =
            baslangicHizi *
            Mathf.Max(0.05f, hizCarpani);
    }


    public void SetStats(float newH, float newS)
    {
        health = Mathf.Max(1f, newH);
        baslangicCani = health;

        moveSpeed = Mathf.Max(0f, newS);
        baslangicHizi = moveSpeed;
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
        baslangicHizi = moveSpeed;

        damage = Mathf.Max(1, newDamage);
        baslangicHasari = damage;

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

        if (knockbackDir.sqrMagnitude > 0.0001f)
        {
            sonDarbeYonu = knockbackDir.normalized;
        }
        else if (player != null)
        {
            Vector2 yon =
                (Vector2)(
                    transform.position -
                    player.position
                );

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

        // Hasar alýrken dash kesilir ve geri savrulur.
        if (state == HareketDurumu.Dash)
        {
            state = HareketDurumu.Toparlanma;
            recoverySayaci = 0.2f;

            dashCooldownSayaci =
                Mathf.Max(
                    dashCooldownSayaci,
                    Mathf.Max(0.25f, dashCooldown * 0.35f)
                );

            if (dashTrail != null)
            {
                dashTrail.emitting = false;
                dashTrail.enabled = false;
            }
        }
        else if (state == HareketDurumu.Hazirlik)
        {
            state = HareketDurumu.Takip;

            dashCooldownSayaci =
                Mathf.Max(
                    dashCooldownSayaci,
                    Mathf.Max(0.25f, dashCooldown * 0.5f)
                );
        }

        desiredVelocity = Vector2.zero;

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

        // Hasar yazisi.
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

        // Vuruþ parlamasý.
        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(FlashWhite());

        // Vurus efekti.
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
        }
        else
        {
            if (Time.time >= sonrakiHasarSesiZamani)
            {
                SesCal(
                    hasarSesAdi,
                    hasarSesSeviyesi
                );

                sonrakiHasarSesiZamani =
                    Time.time +
                    Mathf.Max(0.05f, hasarSesiTekrarAraligi);
            }
        }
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


    private IDamageable HasarAlabilenBul(Collider2D other)
    {
        MonoBehaviour[] components =
            other.GetComponentsInParent<MonoBehaviour>();

        foreach (MonoBehaviour component in components)
        {
            if (component is IDamageable damageable)
                return damageable;
        }

        return null;
    }


    private void TemasHasariUygula(Collider2D other)
    {
        if (
            isDead ||
            other == null ||
            !OyuncuColliderMi(other)
        )
            return;

        if (Time.time < sonrakiTemasHasarZamani)
            return;

        IDamageable dmg = HasarAlabilenBul(other);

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

        // Temas gerçekten hasar verdiyse ýsýrýk sesi.
        SesCal(
            isirikSesAdi,
            isirikSesSeviyesi
        );

        sonrakiTemasHasarZamani =
            Time.time +
            Mathf.Max(0.05f, attackCooldown);
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null)
            TemasHasariUygula(collision.collider);
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision != null)
            TemasHasariUygula(collision.collider);
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        TemasHasariUygula(other);
    }


    private void OnTriggerStay2D(Collider2D other)
    {
        TemasHasariUygula(other);
    }


    // =========================================================
    // OLUM
    // =========================================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        gameObject.tag = "Untagged";

        aktifBaliklar.Remove(this);

        // Ölüm sesleri.
        SesCal(
            olumSesAdi,
            olumSesSeviyesi
        );

        SesCal(
            kanSicramaSesAdi,
            kanSicramaSesSeviyesi
        );

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (dashTrail != null)
        {
            dashTrail.emitting = false;
            dashTrail.enabled = false;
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

            cesetObj.transform.localScale *=
                Mathf.Max(0.05f, cesetOlcekCarpani);

            if (sprite != null && cesetObj != null)
            {
                SpriteRenderer[] cesetSpriteListesi =
                    cesetObj.GetComponentsInChildren<SpriteRenderer>(true);

                foreach (
                    SpriteRenderer cesetSprite in cesetSpriteListesi
                )
                {
                    cesetSprite.sortingLayerID =
                        sprite.sortingLayerID;

                    cesetSprite.sortingOrder =
                        sprite.sortingOrder - 1;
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
                    gorselBaslangicRotasyonu;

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
                    gorselBaslangicRotasyonu *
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

        // Kan ödülünü oyuncuya ver.
        if (player != null)
        {
            PlayerMovement pScript =
                player.GetComponentInParent<PlayerMovement>() ??
                player.GetComponent<PlayerMovement>();

            if (pScript != null)
            {
                int altSinir = Mathf.Min(minGold, maxGold);
                int ustSinir = Mathf.Max(minGold, maxGold);

                int verilecekKan =
                    Random.Range(altSinir, ustSinir + 1);

                if (verilecekKan > 0)
                    pScript.AddGold(verilecekKan);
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

        // Ganimet ve efektler.
        KanBiriktisiOlustur();
        XPOlustur();
        CanKirintisiOlustur();

        deathRoutine = StartCoroutine(
            OlumVeSonmeRoutini(
                Mathf.Max(0.15f, cesetKalmaSuresi)
            )
        );
    }


    // =========================================================
    // OLUM VE SONME ANIMASYONU
    // =========================================================

    private IEnumerator OlumVeSonmeRoutini(float toplamSure)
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
    // KAN BIRIKINTISI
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


    // =========================================================
    // XP KRISTALI
    // =========================================================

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
                new Vector3(
                    extraOffset.x,
                    extraOffset.y,
                    0f
                ),
                Quaternion.identity
            );
        }
    }


    // =========================================================
    // CAN KIRINTISI
    // =========================================================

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
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color =
            new Color(0.2f, 0.85f, 1f, 0.35f);

        Gizmos.DrawWireSphere(
            transform.position,
            dashTriggerRange
        );

        Gizmos.color =
            new Color(1f, 0.3f, 0.25f, 0.3f);

        Gizmos.DrawWireSphere(
            transform.position,
            0.9f
        );
    }
}