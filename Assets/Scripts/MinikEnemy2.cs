using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MinikEnemy2 : MonoBehaviour, IDamageable
{
    // =========================================================
    // TEMEL NITELIKLER
    // =========================================================

    [Header("Temel Nitelikler")]
    public float health = 18f;
    public float moveSpeed = 3.0f;
    public int damage = 7;
    public float attackCooldown = 0.9f;
    public float knockbackLength = 0.12f;

    [Range(0f, 1f)]
    public float knockbackResistance = 0.3f;


    // =========================================================
    // KALABALIK VE AYRISMA
    // =========================================================

    [Header("Kalabalýk Ayrýþmasý")]
    public float ayrismaMesafesi = 0.65f;
    public float ayrismaGucu = 0.75f;


    // =========================================================
    // SLIME / BROTATO TARZI HAREKET
    // =========================================================

    [Header("Slime / Brotato Tarzý Hareket")]
    public bool yurumeAnimasyonuAktif = true;
    public float adimHizi = 11f;

    [Range(0f, 0.45f)]
    public float basikGenisleme = 0.22f;

    [Range(0f, 0.45f)]
    public float yuksekUzama = 0.14f;

    public float sarkacAcisi = 3.5f;
    public float sekmeYuksekligi = 0.08f;

    [Header("Titreme ve Nefes")]
    public float titremeMiktari = 0.018f;
    public float titremeHizi = 25f;
    public float nefesMiktari = 0.025f;
    public float nefesHizi = 4.5f;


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
        new Color(0.22f, 0.12f, 0.17f, 1f);

    [Range(0.5f, 1.8f)]
    public float cesetYayilmaOrani = 1.28f;

    [Range(0.2f, 1f)]
    public float cesetYukseklikOrani = 0.42f;

    public GameObject[] gozObjeleri;

    public bool kulEfektiIleSonme = true;
    public float olumSavrulmaGucu = 1.2f;
    public bool kanIzindeRastgeleDondur = true;

    public Color hasarParlamaRengi =
        new Color(1f, 0.82f, 0.88f, 1f);


    // =========================================================
    // EKONOMI VE GANIMET
    // =========================================================

    [Header("Ekonomi ve Ganimet")]
    public int minGold = 1;
    public int maxGold = 2;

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

    [Header("Ses Seviyeleri")]

    [Range(0f, 1f)]
    public float dogusSesSeviyesi = 0.25f;

    [Range(0f, 1f)]
    public float hareketSesSeviyesi = 0.35f;

    [Range(0f, 1f)]
    public float beklemeSesSeviyesi = 0.25f;

    [Range(0f, 1f)]
    public float hasarSesSeviyesi = 0.65f;

    [Range(0f, 1f)]
    public float olumSesSeviyesi = 0.8f;

    [Range(0f, 1f)]
    public float kanSicramaSesSeviyesi = 0.45f;


    [Header("Ses Zamanlamasý")]

    [Min(0.05f)]
    public float hareketSesiMinAraligi = 0.28f;

    [Min(0.05f)]
    public float hareketSesiMaxAraligi = 0.42f;

    [Min(0.1f)]
    public float beklemeSesiMinAraligi = 3.5f;

    [Min(0.1f)]
    public float beklemeSesiMaxAraligi = 5.5f;

    [Min(0.05f)]
    public float hasarSesiTekrarAraligi = 0.14f;


    // =========================================================
    // DAHILI VERILER
    // =========================================================

    private static readonly List<MinikEnemy2> aktifMinikler =
        new List<MinikEnemy2>();

    private Rigidbody2D rb;
    private Collider2D col;

    private SpriteRenderer sprite;
    private Transform gorselTransform;

    private WaveManager waveManager;
    private Transform player;

    private readonly List<GameObject> bulunanGozler =
        new List<GameObject>();

    private Sprite orijinalSprite;
    private Color orijinalRenk = Color.white;
    private bool orijinalFlipX;

    private string orijinalTag;

    private Vector3 gorselBaslangicPos;
    private Vector3 gorselTemelOlcek = Vector3.one;

    private float baslangicCani;
    private int baslangicHasari;
    private float baslangicHizi;

    private float knockbackCount;
    private float sonrakiTemasHasarZamani;

    private float sonrakiHareketSesiZamani;
    private float sonrakiBeklemeSesiZamani;
    private float sonrakiHasarSesiZamani;

    private float yurumeFaz;
    private float rastgeleFaz;

    private Vector2 desiredVelocity;
    private Vector2 sonDarbeYonu;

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

            if (gorselTemelOlcek.sqrMagnitude < 0.0001f)
                gorselTemelOlcek = Vector3.one;
        }

        if (sprite != null)
        {
            orijinalSprite = sprite.sprite;
            orijinalRenk = sprite.color;
            orijinalFlipX = sprite.flipX;
        }

        rastgeleFaz = Random.Range(0f, 100f);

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

        sonDarbeYonu = Vector2.zero;

        desiredVelocity = Vector2.zero;

        yurumeFaz = Random.Range(0f, Mathf.PI * 2f);
        rastgeleFaz = Random.Range(0f, 100f);

        sonrakiHareketSesiZamani = 0f;

        sonrakiBeklemeSesiZamani =
            Time.time + RastgeleAralik(
                beklemeSesiMinAraligi,
                beklemeSesiMaxAraligi
            );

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
            sprite.flipX = orijinalFlipX;
        }

        if (!aktifMinikler.Contains(this))
            aktifMinikler.Add(this);

        OyuncuBul(false);

        SesCal("dogus_halkasi", dogusSesSeviyesi);
    }


    // =========================================================
    // DISABLE / DESTROY
    // =========================================================

    private void OnDisable()
    {
        aktifMinikler.Remove(this);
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

        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }
    }


    // =========================================================
    // SES YARDIMCILARI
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


    private float RastgeleAralik(float min, float max)
    {
        float alt = Mathf.Max(0.05f, Mathf.Min(min, max));
        float ust = Mathf.Max(alt, Mathf.Max(min, max));

        return Random.Range(alt, ust);
    }


    private void SesleriGuncelle()
    {
        if (
            AudioManager.Instance == null ||
            isDead ||
            knockbackCount > 0f
        )
            return;

        float gercekHiz = GetCurrentSpeed();

        bool hareketEdiyor =
            desiredVelocity.sqrMagnitude > 0.04f ||
            gercekHiz > 0.25f;

        if (hareketEdiyor)
        {
            sonrakiBeklemeSesiZamani = 0f;

            if (sonrakiHareketSesiZamani <= 0f)
            {
                sonrakiHareketSesiZamani =
                    Time.time + Random.Range(0.08f, 0.16f);
            }

            if (Time.time >= sonrakiHareketSesiZamani)
            {
                SesCal(
                    "balcik_hareket",
                    hareketSesSeviyesi
                );

                sonrakiHareketSesiZamani =
                    Time.time + RastgeleAralik(
                        hareketSesiMinAraligi,
                        hareketSesiMaxAraligi
                    );
            }
        }
        else
        {
            sonrakiHareketSesiZamani = 0f;

            if (sonrakiBeklemeSesiZamani <= 0f)
            {
                sonrakiBeklemeSesiZamani =
                    Time.time + RastgeleAralik(
                        beklemeSesiMinAraligi,
                        beklemeSesiMaxAraligi
                    );
            }

            if (Time.time >= sonrakiBeklemeSesiZamani)
            {
                SesCal(
                    "balcik_bekleme",
                    beklemeSesSeviyesi
                );

                sonrakiBeklemeSesiZamani =
                    Time.time + RastgeleAralik(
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
            Quaternion.identity;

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

        HareketGorseliGuncelle();
        SesleriGuncelle();

        if (knockbackCount > 0f)
        {
            knockbackCount -= Time.deltaTime;

            if (knockbackCount <= 0f)
                SetVelocity(Vector2.zero);

            return;
        }

        if (player == null)
        {
            desiredVelocity = Vector2.zero;
            return;
        }

        TakipHareketi();
    }


    private void FixedUpdate()
    {
        if (
            isDead ||
            rb == null ||
            knockbackCount > 0f
        )
            return;

        SetVelocity(desiredVelocity);
    }


    // =========================================================
    // OYUNCUYU TAKIP ET
    // =========================================================

    private void TakipHareketi()
    {
        Vector2 fark =
            (Vector2)(player.position - transform.position);

        float mesafe = fark.magnitude;

        if (mesafe <= 0.001f)
        {
            desiredVelocity = Vector2.zero;
            return;
        }

        Vector2 hedefYon = fark / mesafe;

        Vector2 ayrisma = HesaplaAyrisma();

        Vector2 hareketYon =
            hedefYon * Mathf.Max(0f, moveSpeed) + ayrisma;

        // Ayrýþma kuvveti düþmanýn normal hýzýný aþmasýn.
        desiredVelocity = Vector2.ClampMagnitude(
            hareketYon,
            Mathf.Max(0f, moveSpeed)
        );

        FaceDirection(hedefYon.x);
    }


    // =========================================================
    // KALABALIK AYRISMASI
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
            MinikEnemy2 diger = aktifMinikler[i];

            if (diger == null)
            {
                aktifMinikler.RemoveAt(i);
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
                    fark.normalized * oran;

                komsuSayisi++;
            }
        }

        if (komsuSayisi == 0)
            return Vector2.zero;

        return
            (itme / komsuSayisi) * ayrismaGucu;
    }


    // =========================================================
    // SLIME / ZIPLAMA ANIMASYONU
    // =========================================================

    private void HareketGorseliGuncelle()
    {
        if (
            !yurumeAnimasyonuAktif ||
            isDead ||
            gorselTransform == null
        )
            return;

        float hiz = GetCurrentSpeed();

        Vector3 scale = gorselTemelOlcek;
        Vector3 position = gorselBaslangicPos;

        if (hiz > 0.1f)
        {
            yurumeFaz += Time.deltaTime * adimHizi;

            float dalga = Mathf.Sin(yurumeFaz);

            float sekme = Mathf.Abs(dalga);

            float yayilma = 1f - sekme;

            float scaleX =
                1f +
                yayilma * basikGenisleme -
                sekme * yuksekUzama * 0.35f;

            float scaleY =
                1f -
                yayilma * basikGenisleme * 0.7f +
                sekme * yuksekUzama;

            scale.x *= scaleX;
            scale.y *= scaleY;

            position.y +=
                sekme * sekmeYuksekligi;

            float titreme =
                Mathf.Sin(
                    Time.time * titremeHizi + rastgeleFaz
                ) * titremeMiktari;

            position.x += titreme;

            float aci =
                dalga * sarkacAcisi;

            gorselTransform.localRotation =
                Quaternion.Euler(0f, 0f, aci);
        }
        else
        {
            float nefes =
                Mathf.Sin(
                    Time.time * nefesHizi + rastgeleFaz
                ) * nefesMiktari;

            scale.x *= 1f + nefes;
            scale.y *= 1f - nefes * 0.75f;

            float titremeX =
                Mathf.Sin(
                    Time.time * titremeHizi + rastgeleFaz
                ) * titremeMiktari * 0.35f;

            position.x += titremeX;

            gorselTransform.localRotation =
                Quaternion.Lerp(
                    gorselTransform.localRotation,
                    Quaternion.identity,
                    12f * Time.deltaTime
                );
        }

        gorselTransform.localScale = scale;

        gorselTransform.localPosition = position;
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
    // FIZIK HIZI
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
        float hizCarpani,
        float kullanilmayanMermiCarpani = 1f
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

        baslangicHasari = damage;

        moveSpeed *= Mathf.Max(0.05f, hizCarpani);

        baslangicHizi = moveSpeed;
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

        // Vurus efekti.
        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                transform.position,
                Quaternion.identity
            );
        }

        // Hasar parlama efekti.
        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(FlashWhite());

        if (health <= 0f)
        {
            Die();
        }
        else
        {
            // Hasar sesi çok sýk tekrarlanmasýn.
            if (Time.time >= sonrakiHasarSesiZamani)
            {
                SesCal(
                    "balcik_hasar",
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

        sonrakiTemasHasarZamani =
            Time.time +
            Mathf.Max(0.05f, attackCooldown);
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision != null)
            TemasHasariUygula(collision.collider);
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

        aktifMinikler.Remove(this);

        // Ölüm sesleri.
        SesCal(
            "balcik_olum",
            olumSesSeviyesi
        );

        SesCal(
            "kan_sicrama",
            kanSicramaSesSeviyesi
        );

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        GozleriAyarla(false);

        // Özel ceset prefab'i varsa onu kullan.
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
        if (ayrismaMesafesi > 0f)
        {
            Gizmos.color =
                new Color(0.9f, 0.3f, 0.5f, 0.35f);

            Gizmos.DrawWireSphere(
                transform.position,
                ayrismaMesafesi
            );
        }
    }
}