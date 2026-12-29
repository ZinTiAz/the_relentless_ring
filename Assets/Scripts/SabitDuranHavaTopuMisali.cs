using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class SabitDuranHavaTopuMisali : MonoBehaviour, IDamageable
{
    // =========================================================
    // TEMEL NITELIKLER
    // =========================================================

    [Header("Temel Nitelikler")]
    public float health = 32f;
    public int damage = 8;
    public int temasHasari = 5;
    public float attackCooldown = 1f;


    // =========================================================
    // UZAKTAN ATIS
    // =========================================================

    [Header("Uzaktan Atýþ")]
    public GameObject mermiPrefab;
    public Transform atisNoktasi;

    public float atisHasari = 10f;
    public float mermiHizi = 6.5f;
    public float atisMenzili = 8.5f;
    public float atisAraligi = 2.6f;
    public float atisHazirlikSuresi = 0.45f;

    [Range(0f, 0.5f)]
    public float hedefTahminSuresi = 0.15f;

    public Color atisTelgrafRengi =
        new Color(0.82f, 0.72f, 0.92f, 1f);


    // =========================================================
    // ATIS ANIMASYONU
    // =========================================================

    [Header("Atýþ Animasyonu")]
    public bool atisAnimasyonuAktif = true;

    public float hazirlikUzamasi = 1.12f;
    public float hazirlikBasikligi = 0.9f;

    public float namluYukselmeMiktari = 0.08f;
    public float geriTepmeMiktari = 0.12f;

    public float geriTepmeSuresi = 0.16f;

    [Tooltip("Namlu ayrý bir child ise buraya sürükle.")]
    public Transform namluTransform;


    // =========================================================
    // IDLE ANIMASYONU
    // =========================================================

    [Header("Organik Bekleme Animasyonu")]
    public bool beklemeAnimasyonuAktif = true;

    public float nefesMiktari = 0.025f;
    public float nefesHizi = 3.5f;

    public float hafifSalinimAcisi = 1.5f;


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
        new Color(0.22f, 0.2f, 0.25f, 1f);

    [Range(0.5f, 1.8f)]
    public float cesetYayilmaOrani = 1.28f;

    [Range(0.2f, 1f)]
    public float cesetYukseklikOrani = 0.42f;

    public GameObject[] gozObjeleri;

    public bool kulEfektiIleSonme = true;
    public float olumSavrulmaGucu = 0f;
    public bool kanIzindeRastgeleDondur = true;

    public Color hasarParlamaRengi =
        new Color(0.92f, 0.96f, 1f, 1f);


    // =========================================================
    // TEMAS AYARLARI
    // =========================================================

    [Header("Temas Ayarlarý")]
    public bool temasHasariAktif = true;
    public float temasHasarAraligi = 1f;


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
    // SESLER
    // =========================================================

    [Header("Ses Dosyalarý")]

    public string dogusSesAdi = "dogus_halkasi";

    public string beklemeSesAdi =
        "havan_bitkisi_bekleme";

    public string hazirlikSesAdi =
        "havan_bitkisi_hazirlik";

    public string atisSesAdi =
        "havan_bitkisi_ates";

    public string temasSesAdi =
        "havan_bitkisi_temas";

    public string hasarSesAdi =
        "havan_bitkisi_hasar";

    public string olumSesAdi =
        "havan_bitkisi_olum";

    public string kanSicramaSesAdi =
        "kan_sicrama";


    [Header("Ses Seviyeleri")]

    [Range(0f, 1f)]
    public float dogusSesSeviyesi = 0.25f;

    [Range(0f, 1f)]
    public float beklemeSesSeviyesi = 0.3f;

    [Range(0f, 1f)]
    public float hazirlikSesSeviyesi = 0.65f;

    [Range(0f, 1f)]
    public float atisSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float temasSesSeviyesi = 0.65f;

    [Range(0f, 1f)]
    public float hasarSesSeviyesi = 0.7f;

    [Range(0f, 1f)]
    public float olumSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float kanSicramaSesSeviyesi = 0.45f;


    [Header("Ses Zamanlamasý")]

    [Min(0.1f)]
    public float beklemeSesiMinAraligi = 3.5f;

    [Min(0.1f)]
    public float beklemeSesiMaxAraligi = 5.5f;

    [Min(0.05f)]
    public float hasarSesiTekrarAraligi = 0.15f;


    // =========================================================
    // DAHILI BILESENLER
    // =========================================================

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

    private Vector3 namluBaslangicPos;

    private Quaternion namluBaslangicRotasyonu =
        Quaternion.identity;

    private string orijinalTag;


    // =========================================================
    // TEMEL DEGERLER
    // =========================================================

    private float baslangicCani;
    private float baslangicAtisHasari;
    private int baslangicTemasHasari;

    private float sonrakiAtisZamani;
    private float sonrakiTemasHasarZamani;

    private float sonrakiBeklemeSesiZamani;
    private float sonrakiHasarSesiZamani;

    private float nefesFazi;
    private float rastgeleFaz;

    private Vector2 kilitliAtisYonu;
    private Vector2 sonDarbeYonu;

    private float currentHealth;


    // =========================================================
    // DURUM
    // =========================================================

    private bool isDead;
    private bool atisHazirlaniyor;

    private Coroutine atisRoutine;
    private Coroutine flashRoutine;
    private Coroutine deathRoutine;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        baslangicCani = Mathf.Max(1f, health);
        baslangicAtisHasari = Mathf.Max(0f, atisHasari);
        baslangicTemasHasari = Mathf.Max(0, temasHasari);

        currentHealth = health;

        orijinalTag = gameObject.tag;

        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        sprite = GetComponentInChildren<SpriteRenderer>(true);

        // Görseli fizik nesnesinden ayýr.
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

        if (namluTransform != null)
        {
            namluBaslangicPos =
                namluTransform.localPosition;

            namluBaslangicRotasyonu =
                namluTransform.localRotation;
        }

        GozObjeleriniHazirla();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            rb.bodyType = RigidbodyType2D.Kinematic;

            rb.interpolation =
                RigidbodyInterpolation2D.Interpolate;
        }

        // Sabit düþman oyuncuyla tetik temasý kurabilir.
        if (col != null)
            col.isTrigger = true;

        waveManager =
            FindFirstObjectByType<WaveManager>();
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
        atisHazirlaniyor = false;

        currentHealth = health;

        sonDarbeYonu = Vector2.zero;

        sonrakiTemasHasarZamani = 0f;
        sonrakiHasarSesiZamani = 0f;

        sonrakiAtisZamani =
            Time.time +
            Random.Range(
                0.6f,
                Mathf.Max(0.9f, atisAraligi)
            );

        sonrakiBeklemeSesiZamani =
            Time.time + Random.Range(1f, 2f);

        nefesFazi = Random.Range(0f, Mathf.PI * 2f);
        rastgeleFaz = Random.Range(0f, 100f);

        kilitliAtisYonu = Vector2.right;

        if (!string.IsNullOrEmpty(orijinalTag))
            gameObject.tag = orijinalTag;

        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = true;
        }

        if (rb != null)
        {
            rb.simulated = true;
            rb.bodyType = RigidbodyType2D.Kinematic;

            SetVelocity(Vector2.zero);
        }

        if (sprite != null)
        {
            sprite.enabled = true;

            if (orijinalSprite != null)
                sprite.sprite = orijinalSprite;

            sprite.color = orijinalRenk;
        }

        GozleriAyarla(true);
        GorselFormuSifirla();

        OyuncuBul(false);

        // Düþman doðuþ sesi.
        SesCal(
            dogusSesAdi,
            dogusSesSeviyesi
        );
    }


    // =========================================================
    // DISABLE / DESTROY
    // =========================================================

    private void OnDisable()
    {
        CoroutineleriDurdur();
    }


    private void OnDestroy()
    {
        isDead = true;
        CoroutineleriDurdur();
    }


    private void CoroutineleriDurdur()
    {
        if (atisRoutine != null)
        {
            StopCoroutine(atisRoutine);
            atisRoutine = null;
        }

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

        atisHazirlaniyor = false;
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
        float alt = Mathf.Max(0.1f, Mathf.Min(min, max));
        float ust = Mathf.Max(alt, Mathf.Max(min, max));

        return Random.Range(alt, ust);
    }


    private void BeklemeSesiniGuncelle()
    {
        if (
            isDead ||
            atisHazirlaniyor ||
            Time.time < sonrakiBeklemeSesiZamani
        )
            return;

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
            playerRb =
                player.GetComponent<Rigidbody2D>();

            if (playerRb == null)
                playerRb =
                    player.GetComponentInParent<Rigidbody2D>();

            if (playerRb == null)
                playerRb =
                    player.GetComponentInChildren<Rigidbody2D>();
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
        if (gorselTransform != null)
        {
            gorselTransform.localPosition =
                gorselBaslangicPos;

            gorselTransform.localRotation =
                gorselBaslangicRotasyonu;

            gorselTransform.localScale =
                gorselTemelOlcek;
        }

        if (namluTransform != null)
        {
            namluTransform.localPosition =
                namluBaslangicPos;

            namluTransform.localRotation =
                namluBaslangicRotasyonu;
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
            OyuncuBul(true);

        BeklemeSesiniGuncelle();

        if (atisHazirlaniyor)
            return;

        BeklemeAnimasyonunuGuncelle();

        OyuncuMesafesiniKontrolEt();
    }


    // =========================================================
    // BEKLEME ANIMASYONU
    // =========================================================

    private void BeklemeAnimasyonunuGuncelle()
    {
        if (
            !beklemeAnimasyonuAktif ||
            gorselTransform == null
        )
            return;

        float time = Time.time + rastgeleFaz;

        float nefes =
            Mathf.Sin(time * nefesHizi + nefesFazi) *
            nefesMiktari;

        Vector3 scale = gorselTemelOlcek;

        scale.x *= 1f + nefes;
        scale.y *= 1f - nefes * 0.7f;

        float aci =
            Mathf.Sin(time * 1.6f) *
            hafifSalinimAcisi;

        gorselTransform.localScale = scale;

        gorselTransform.localPosition =
            gorselBaslangicPos;

        gorselTransform.localRotation =
            gorselBaslangicRotasyonu *
            Quaternion.Euler(0f, 0f, aci);
    }


    // =========================================================
    // OYUNCU MESAFE KONTROLU
    // =========================================================

    private void OyuncuMesafesiniKontrolEt()
    {
        if (player == null || mermiPrefab == null)
            return;

        float mesafe = Vector2.Distance(
            transform.position,
            player.position
        );

        if (
            mesafe <= atisMenzili &&
            Time.time >= sonrakiAtisZamani
        )
        {
            if (atisRoutine != null)
                StopCoroutine(atisRoutine);

            atisRoutine =
                StartCoroutine(AtisRoutini());
        }
    }


    // =========================================================
    // ATIS RUTINI
    // =========================================================

    private IEnumerator AtisRoutini()
    {
        atisHazirlaniyor = true;

        sonrakiAtisZamani =
            Time.time + Mathf.Max(0.1f, atisAraligi);

        // Bekleme sesinin atýþ hazýrlýðý sýrasýnda çalmasýný engelle.
        sonrakiBeklemeSesiZamani =
            Time.time + RastgeleSesAraligi(
                beklemeSesiMinAraligi,
                beklemeSesiMaxAraligi
            );

        if (player == null)
            OyuncuBul(true);

        if (player == null || mermiPrefab == null)
        {
            atisHazirlaniyor = false;
            atisRoutine = null;
            yield break;
        }

        // Hedefin kýsa süre sonraki konumu hesaplanýr.
        Vector2 tahminiKonum = player.position;

        if (playerRb != null)
        {
            tahminiKonum +=
                GetPlayerVelocity() *
                Mathf.Clamp(hedefTahminSuresi, 0f, 0.5f);
        }

        Vector2 atisBaslangic = atisNoktasi != null
            ? atisNoktasi.position
            : transform.position;

        kilitliAtisYonu =
            (tahminiKonum - atisBaslangic).normalized;

        if (kilitliAtisYonu.sqrMagnitude < 0.001f)
            kilitliAtisYonu = Vector2.up;

        FaceDirection(kilitliAtisYonu.x);

        // Atýþ hazýrlýk sesi.
        SesCal(
            hazirlikSesAdi,
            hazirlikSesSeviyesi
        );

        float sure =
            Mathf.Max(0.05f, atisHazirlikSuresi);

        float gecenSure = 0f;

        Color baslangicRenk = orijinalRenk;

        while (gecenSure < sure && !isDead)
        {
            if (Time.timeScale > 0f)
            {
                gecenSure += Time.deltaTime;

                float oran =
                    Mathf.Clamp01(gecenSure / sure);

                float nabiz =
                    0.5f +
                    0.5f * Mathf.Sin(gecenSure * 17f);

                // Atýþ öncesi üst gövdeyi kaldýrýp sýkýþtýr.
                if (
                    atisAnimasyonuAktif &&
                    gorselTransform != null
                )
                {
                    float scaleX =
                        Mathf.Lerp(
                            1f,
                            hazirlikUzamasi,
                            oran
                        );

                    float scaleY =
                        Mathf.Lerp(
                            1f,
                            hazirlikBasikligi,
                            oran
                        );

                    scaleX += nabiz * 0.025f;

                    gorselTransform.localScale =
                        new Vector3(
                            gorselTemelOlcek.x * scaleX,
                            gorselTemelOlcek.y * scaleY,
                            gorselTemelOlcek.z
                        );

                    gorselTransform.localPosition =
                        gorselBaslangicPos +
                        Vector3.up *
                        (namluYukselmeMiktari * oran);
                }

                // Ayrý namlu varsa onu da yükselt.
                if (namluTransform != null)
                {
                    namluTransform.localPosition =
                        namluBaslangicPos +
                        Vector3.up *
                        (namluYukselmeMiktari * oran);
                }

                if (sprite != null)
                {
                    sprite.color =
                        Color.Lerp(
                            baslangicRenk,
                            atisTelgrafRengi,
                            nabiz * oran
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

        // Ateþ et.
        MermiAt(kilitliAtisYonu);

        // Geri tepme.
        if (atisAnimasyonuAktif)
        {
            if (gorselTransform != null)
            {
                gorselTransform.localScale =
                    new Vector3(
                        gorselTemelOlcek.x * 0.9f,
                        gorselTemelOlcek.y * 0.84f,
                        gorselTemelOlcek.z
                    );

                gorselTransform.localPosition =
                    gorselBaslangicPos -
                    Vector3.up * geriTepmeMiktari;
            }

            if (namluTransform != null)
            {
                namluTransform.localPosition =
                    namluBaslangicPos -
                    Vector3.up * geriTepmeMiktari;
            }
        }

        yield return new WaitForSeconds(
            Mathf.Max(0.01f, geriTepmeSuresi)
        );

        if (!isDead)
        {
            if (sprite != null)
                sprite.color = orijinalRenk;

            GorselFormuSifirla();
        }

        atisHazirlaniyor = false;
        atisRoutine = null;
    }


    // =========================================================
    // MERMI AT
    // =========================================================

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
            : transform.position +
              (Vector3)(yon * 0.35f);

        float aci =
            Mathf.Atan2(yon.y, yon.x) *
            Mathf.Rad2Deg;

        GameObject mermi = Instantiate(
            mermiPrefab,
            pos,
            Quaternion.Euler(0f, 0f, aci)
        );

        if (mermi == null)
            return;

        // Mermi gerçekten oluþturulduðunda atýþ sesi.
        SesCal(
            atisSesAdi,
            atisSesSeviyesi
        );

        // Mevcut MinikEnemy1 projectile sistemini kullan.
        MinikEnemy1_Projectile proj =
            mermi.GetComponent<MinikEnemy1_Projectile>();

        if (proj != null)
        {
            proj.hasar = Mathf.Max(
                1,
                Mathf.RoundToInt(atisHasari)
            );

            proj.varsayilanHiz =
                Mathf.Max(0.1f, mermiHizi);

            proj.YonAyarla(yon);

            return;
        }

        // Baþka bir projectile prefabý kullanýlýyorsa
        // Rigidbody2D üzerinden hýz ver.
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
            Mathf.Max(1, Mathf.RoundToInt(atisHasari)),
            SendMessageOptions.DontRequireReceiver
        );

        mermi.SendMessage(
            "YonAyarla",
            yon,
            SendMessageOptions.DontRequireReceiver
        );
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
    // YON
    // =========================================================

    private void FaceDirection(float dx)
    {
        if (sprite == null)
            return;

        if (Mathf.Abs(dx) < 0.05f)
            return;

        if (dx > 0f)
            sprite.flipX = !varsayilanSagaBakiyor;
        else
            sprite.flipX = varsayilanSagaBakiyor;
    }


    // =========================================================
    // FIZIK
    // =========================================================

    private void SetVelocity(Vector2 velocity)
    {
        if (rb == null || !rb.simulated)
            return;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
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
        Vector2 knockbackDirection
    )
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth -= amount;

        if (knockbackDirection.sqrMagnitude > 0.0001f)
            sonDarbeYonu = knockbackDirection.normalized;

        // Hasar yazýsý.
        if (hasarYazisiPrefab != null)
        {
            GameObject yaziObj = Instantiate(
                hasarYazisiPrefab,
                transform.position + Vector3.down * 1.2f,
                Quaternion.identity
            );

            FloatingText ft =
                yaziObj.GetComponent<FloatingText>();

            if (ft != null)
                ft.Kurulum(Mathf.RoundToInt(amount));
        }

        // Vuruþ efekti.
        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                transform.position,
                Quaternion.identity
            );
        }

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(FlashWhite());

        if (currentHealth <= 0f)
        {
            Die();
        }
        else if (Time.time >= sonrakiHasarSesiZamani)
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


    // =========================================================
    // HASAR PARLAMASI
    // =========================================================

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
        {
            sprite.color =
                atisHazirlaniyor
                ? atisTelgrafRengi
                : orijinalRenk;
        }

        flashRoutine = null;
    }


    // =========================================================
    // TEMAS HASARI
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
            Transform t = other.transform;

            if (t == player || t.IsChildOf(player))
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
            !temasHasariAktif ||
            temasHasari <= 0 ||
            other == null ||
            !OyuncuColliderMi(other)
        )
            return;

        if (Time.time < sonrakiTemasHasarZamani)
            return;

        IDamageable dmg = HasarAlabilenBul(other);

        if (dmg != null)
        {
            dmg.TakeDamage(temasHasari);
        }
        else
        {
            PlayerMovement pScript =
                other.GetComponentInParent<PlayerMovement>() ??
                other.GetComponent<PlayerMovement>();

            if (pScript != null)
                pScript.TakeDamage(temasHasari);
            else
                return;
        }

        // Temas hasarý baþarýyla uygulandýysa ses çal.
        SesCal(
            temasSesAdi,
            temasSesSeviyesi
        );

        sonrakiTemasHasarZamani =
            Time.time +
            Mathf.Max(0.05f, temasHasarAraligi);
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
    // DALGA OLCEKLEME
    // =========================================================

    public void DalgaOlcekle(
        float canCarpani,
        float hasarCarpani,
        float hizCarpani,
        float mermiHasarCarpani = 1f
    )
    {
        health =
            baslangicCani *
            Mathf.Max(0.05f, canCarpani);

        currentHealth = health;

        atisHasari =
            baslangicAtisHasari *
            Mathf.Max(0.05f, hasarCarpani) *
            Mathf.Max(0.05f, mermiHasarCarpani);

        temasHasari = Mathf.Max(
            1,
            Mathf.RoundToInt(
                baslangicTemasHasari *
                Mathf.Max(0.05f, hasarCarpani)
            )
        );
    }


    public void SetStats(float newHealth, float unusedSpeed)
    {
        health = Mathf.Max(1f, newHealth);
        currentHealth = health;
        baslangicCani = health;
    }


    public void SetStats(
        float newHealth,
        float unusedSpeed,
        int newDamage,
        float newCooldown = -1f
    )
    {
        health = Mathf.Max(1f, newHealth);
        currentHealth = health;
        baslangicCani = health;

        atisHasari = Mathf.Max(0f, newDamage);
        baslangicAtisHasari = atisHasari;

        if (newCooldown > 0.1f)
            attackCooldown = newCooldown;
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

        atisHazirlaniyor = false;

        // Ölüm sesleri.
        SesCal(
            olumSesAdi,
            olumSesSeviyesi
        );

        SesCal(
            kanSicramaSesAdi,
            kanSicramaSesSeviyesi
        );

        if (atisRoutine != null)
        {
            StopCoroutine(atisRoutine);
            atisRoutine = null;
        }

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        GozleriAyarla(false);

        // Özel ceset prefabý.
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

            if (sprite != null)
            {
                SpriteRenderer[] liste =
                    cesetObj.GetComponentsInChildren<SpriteRenderer>(true);

                foreach (SpriteRenderer sr in liste)
                {
                    sr.sortingLayerID = sprite.sortingLayerID;
                    sr.sortingOrder = sprite.sortingOrder - 1;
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
        }
        else
        {
            if (gorselTransform != null)
            {
                gorselTransform.localPosition =
                    gorselBaslangicPos;

                gorselTransform.localRotation =
                    gorselBaslangicRotasyonu;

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

        if (col != null)
            col.enabled = false;

        if (rb != null)
        {
            SetVelocity(Vector2.zero);
            rb.simulated = false;
        }

        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        if (waveManager != null)
            waveManager.EnemyDied();

        if (GameManager.Instance != null)
            GameManager.Instance.AddKill();

        if (player == null)
            OyuncuBul(true);

        // Kan ödülü.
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

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.FerahlamaTepkisi(0.14f);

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
    // OLUM VE SONME
    // =========================================================

    private IEnumerator OlumVeSonmeRoutini(float toplamSure)
    {
        float sonmeSuresi =
            Mathf.Min(1.2f, toplamSure * 0.12f);

        float beklemeSuresi =
            Mathf.Max(0f, toplamSure - sonmeSuresi);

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
    // XP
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
            new Color(0.7f, 0.6f, 1f, 0.4f);

        Gizmos.DrawWireSphere(
            transform.position,
            atisMenzili
        );
    }
}