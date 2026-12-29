using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class DibineGirincePatlayanBitki : MonoBehaviour, IDamageable
{
    // =========================================================
    // TEMEL NITELIKLER
    // =========================================================

    [Header("Temel Nitelikler")]
    public float health = 20f;

    [Tooltip("Patlama sýrasýnda verilecek hasar.")]
    public int damage = 15;


    // =========================================================
    // TETIKLENME VE PATLAMA
    // =========================================================

    [Header("Tetiklenme ve Patlama")]
    public float tetiklenmeMesafesi = 2.5f;
    public float patlamaYaricapi = 2.2f;
    public float patlamaHazirlikSuresi = 0.85f;

    [Tooltip("Patlamadan önce bitkinin ne kadar büyüyeceði.")]
    public float patlamaSismeCarpani = 1.28f;

    [Tooltip("Hazýrlýk sýrasýndaki titreme miktarý.")]
    public float titremeMiktari = 0.045f;

    public float titremeHizi = 28f;

    [Tooltip("Hazýrlýk sýrasýnda kullanýlacak renk.")]
    public Color patlamaTelgrafRengi =
        new Color(1f, 0.32f, 0.38f, 1f);


    // =========================================================
    // IDLE / ORGANIK HAREKET
    // =========================================================

    [Header("Organik Bekleme Animasyonu")]
    public bool beklemeAnimasyonuAktif = true;

    public float nefesMiktari = 0.025f;
    public float nefesHizi = 3.5f;

    public float beklemeEgimi = 2f;

    [Header("Yaprak ve Gövde Hareketi")]
    public float organikTitremeMiktari = 0.008f;
    public float organikTitremeHizi = 3f;


    // =========================================================
    // PATLAMA EFEKTLERI
    // =========================================================

    [Header("Patlama Efektleri")]
    public GameObject patlamaEfektiPrefab;

    public GameObject patlamaHalkaPrefab;

    [Tooltip("Halka prefabýnýn ölçeðine uygulanacak çarpan.")]
    public float halkaOlcekCarpani = 1f;

    [Tooltip("Patlama sýrasýnda kamera tepkisi.")]
    public float kameraTepkisi = 0.22f;

    [Tooltip("Patlamanýn hasar uygulayabileceði katmanlar.")]
    public LayerMask hasarKatmani = ~0;


    // =========================================================
    // GORSEL TEPKI VE OLUM CESEDI
    // =========================================================

    [Header("Görsel Tepki ve Ölüm Cesedi")]
    public Sprite olumSprite;

    public GameObject olumCesetPrefab;

    public float cesetOlcekCarpani = 1f;
    public float cesetKalmaSuresi = 3f;

    public Color cesetRengi =
        new Color(0.22f, 0.19f, 0.23f, 1f);

    [Range(0.5f, 1.8f)]
    public float cesetYayilmaOrani = 1.28f;

    [Range(0.2f, 1f)]
    public float cesetYukseklikOrani = 0.42f;

    public GameObject[] gozObjeleri;

    public bool kulEfektiIleSonme = true;

    public float olumSavrulmaGucu = 0f;

    public bool kanIzindeRastgeleDondur = true;

    public Color hasarParlamaRengi =
        new Color(1f, 0.8f, 0.85f, 1f);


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
    // DIGER EFEKTLER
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

    [Tooltip("Patlama hazýrlýðý baþladýðýnda çalýnýr.")]
    public string hazirlikSesAdi = "patlayan_bitki_hazirlik";

    [Tooltip("Gerçek patlama gerçekleþtiðinde çalýnýr.")]
    public string patlamaSesAdi = "patlayan_bitki_patlama";

    [Tooltip("Bitki hasar aldýðýnda çalýnýr.")]
    public string hasarSesAdi = "patlayan_bitki_hasar";

    [Tooltip("Bitki patlamadan öldürülürse çalýnýr.")]
    public string olumSesAdi = "patlayan_bitki_olum";


    [Header("Ses Seviyeleri")]

    [Range(0f, 1f)]
    public float hazirlikSesSeviyesi = 0.65f;

    [Range(0f, 1f)]
    public float patlamaSesSeviyesi = 0.95f;

    [Range(0f, 1f)]
    public float hasarSesSeviyesi = 0.65f;

    [Range(0f, 1f)]
    public float olumSesSeviyesi = 0.8f;


    [Header("Ses Zamanlamasý")]

    [Min(0.05f)]
    public float hasarSesiTekrarAraligi = 0.15f;


    // =========================================================
    // DAHILI BILESENLER
    // =========================================================

    private Rigidbody2D rb;

    private CircleCollider2D col;

    private SpriteRenderer sprite;

    private Transform gorselTransform;

    private WaveManager waveManager;

    private Transform player;

    private readonly List<GameObject> bulunanGozler =
        new List<GameObject>();

    private readonly HashSet<Transform> hasarAlanOyuncular =
        new HashSet<Transform>();


    // =========================================================
    // GORSEL DEGERLER
    // =========================================================

    private Sprite orijinalSprite;

    private Color orijinalRenk = Color.white;

    private Vector3 gorselBaslangicPos;

    private Vector3 gorselTemelOlcek = Vector3.one;

    private Quaternion gorselBaslangicRotasyonu =
        Quaternion.identity;

    private string orijinalTag;


    // =========================================================
    // TEMEL DEGERLER
    // =========================================================

    private float baslangicCani;

    private int baslangicHasari;

    private float nefesFazi;

    private float rastgeleFaz;

    private float sonrakiHasarSesiZamani;

    private Vector2 sonDarbeYonu;


    // =========================================================
    // DURUM
    // =========================================================

    private bool isDead;

    private bool patlamaHazirlaniyor;

    private bool patlamaGerceklesti;

    private Coroutine patlamaRoutine;

    private Coroutine flashRoutine;

    private Coroutine deathRoutine;


    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        baslangicCani = Mathf.Max(1f, health);

        baslangicHasari = Mathf.Max(1, damage);

        orijinalTag = gameObject.tag;

        rb = GetComponent<Rigidbody2D>();

        col = GetComponent<CircleCollider2D>();

        sprite = GetComponentInChildren<SpriteRenderer>(true);


        // Görseli fizik nesnesinden ayýr.
        if (sprite != null && sprite.transform == transform)
        {
            SpriteRenderer eskiSprite = sprite;

            GameObject visualChild =
                new GameObject("VisualSprite");

            visualChild.transform.SetParent(transform, false);

            visualChild.transform.localPosition = Vector3.zero;

            visualChild.transform.localRotation =
                Quaternion.identity;

            visualChild.transform.localScale = Vector3.one;

            SpriteRenderer childSr =
                visualChild.AddComponent<SpriteRenderer>();

            childSr.sprite = eskiSprite.sprite;

            childSr.color = eskiSprite.color;

            childSr.flipX = eskiSprite.flipX;

            childSr.flipY = eskiSprite.flipY;

            childSr.enabled = eskiSprite.enabled;

            childSr.sharedMaterial =
                eskiSprite.sharedMaterial;

            childSr.sortingLayerID =
                eskiSprite.sortingLayerID;

            childSr.sortingOrder =
                eskiSprite.sortingOrder;

            childSr.drawMode =
                eskiSprite.drawMode;

            childSr.maskInteraction =
                eskiSprite.maskInteraction;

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


        // Bitki yerinden hareket etmeyecek.
        if (rb != null)
        {
            rb.gravityScale = 0f;

            rb.freezeRotation = true;

            rb.bodyType = RigidbodyType2D.Kinematic;

            rb.interpolation =
                RigidbodyInterpolation2D.Interpolate;
        }


        // Oyuncu bitkinin içinden geçebilir.
        if (col != null)
        {
            col.isTrigger = true;
        }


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

        patlamaHazirlaniyor = false;

        patlamaGerceklesti = false;

        sonrakiHasarSesiZamani = 0f;

        sonDarbeYonu = Vector2.zero;

        nefesFazi = Random.Range(0f, Mathf.PI * 2f);

        rastgeleFaz = Random.Range(0f, 100f);

        hasarAlanOyuncular.Clear();


        if (!string.IsNullOrEmpty(orijinalTag))
            gameObject.tag = orijinalTag;


        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;

            rb.gravityScale = 0f;

            rb.freezeRotation = true;

            SetVelocity(Vector2.zero);
        }


        if (col != null)
        {
            col.enabled = true;

            col.isTrigger = true;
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
        if (patlamaRoutine != null)
        {
            StopCoroutine(patlamaRoutine);

            patlamaRoutine = null;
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

            return;
        }


        GameObject p =
            GameObject.FindGameObjectWithTag("Player");

        if (p != null)
            player = p.transform;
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
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
            return;


        if (player == null)
            OyuncuBul(true);


        // Patlama hazýrlýðýndayken normal animasyon çalýþmasýn.
        if (patlamaHazirlaniyor)
            return;


        if (!patlamaGerceklesti)
        {
            BeklemeAnimasyonunuGuncelle();

            OyuncuMesafesiniKontrolEt();
        }
    }


    // =========================================================
    // OYUNCU MESAFESI
    // =========================================================

    private void OyuncuMesafesiniKontrolEt()
    {
        if (player == null)
            return;


        float mesafe = Vector2.Distance(
            transform.position,
            player.position
        );


        if (mesafe <= Mathf.Max(0f, tetiklenmeMesafesi))
        {
            PatlamaHazirliginiBaslat();
        }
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
            Mathf.Sin(
                time * nefesHizi + nefesFazi
            ) * nefesMiktari;


        Vector3 scale = gorselTemelOlcek;

        scale.x *= 1f + nefes;

        scale.y *= 1f - nefes * 0.7f;


        float titremeX =
            Mathf.Sin(
                time * organikTitremeHizi
            ) * organikTitremeMiktari;


        float hafifEgim =
            Mathf.Sin(
                time * 1.7f
            ) * beklemeEgimi;


        Vector3 position =
            gorselBaslangicPos;

        position.x += titremeX;


        gorselTransform.localScale =
            scale;

        gorselTransform.localPosition =
            position;

        gorselTransform.localRotation =
            gorselBaslangicRotasyonu *
            Quaternion.Euler(0f, 0f, hafifEgim);
    }


    // =========================================================
    // PATLAMA HAZIRLIGI
    // =========================================================

    private void PatlamaHazirliginiBaslat()
    {
        if (
            isDead ||
            patlamaHazirlaniyor ||
            patlamaGerceklesti
        )
            return;


        patlamaHazirlaniyor = true;


        // Hazýrlýk sesi yalnýzca bir kez çalýnýr.
        SesCal(
            hazirlikSesAdi,
            hazirlikSesSeviyesi
        );


        patlamaRoutine =
            StartCoroutine(PatlamaHazirlikRoutini());
    }


    // =========================================================
    // PATLAMA TELGRAFI
    // =========================================================

    private IEnumerator PatlamaHazirlikRoutini()
    {
        float sure =
            Mathf.Max(0.1f, patlamaHazirlikSuresi);

        float gecenSure = 0f;


        while (gecenSure < sure && !isDead)
        {
            if (Time.timeScale > 0f)
            {
                gecenSure += Time.deltaTime;

                float oran =
                    Mathf.Clamp01(gecenSure / sure);


                float nabiz =
                    0.5f +
                    0.5f * Mathf.Sin(
                        gecenSure * titremeHizi
                    );


                // Hazýrlýk boyunca giderek büyür.
                float buyume =
                    Mathf.Lerp(
                        1f,
                        Mathf.Max(1f, patlamaSismeCarpani),
                        oran
                    );


                // Nabýz gibi þiþip küçülür.
                float nabizCarpani =
                    Mathf.Lerp(0.96f, 1.06f, nabiz);


                if (gorselTransform != null)
                {
                    float scaleX =
                        buyume * nabizCarpani;

                    float scaleY =
                        buyume * (1f - (nabizCarpani - 1f) * 0.7f);


                    gorselTransform.localScale =
                        new Vector3(
                            gorselTemelOlcek.x * scaleX,
                            gorselTemelOlcek.y * scaleY,
                            gorselTemelOlcek.z
                        );


                    // Organik titreme.
                    Vector2 shake =
                        Random.insideUnitCircle *
                        titremeMiktari *
                        (0.4f + oran);


                    gorselTransform.localPosition =
                        gorselBaslangicPos +
                        new Vector3(
                            shake.x,
                            shake.y,
                            0f
                        );


                    float aci =
                        Random.Range(-2f, 2f) *
                        (0.4f + oran);


                    gorselTransform.localRotation =
                        gorselBaslangicRotasyonu *
                        Quaternion.Euler(0f, 0f, aci);
                }


                // Kýrmýzýmsý uyarý rengi.
                if (sprite != null)
                {
                    sprite.color =
                        Color.Lerp(
                            orijinalRenk,
                            patlamaTelgrafRengi,
                            nabiz * Mathf.Clamp01(oran + 0.2f)
                        );
                }
            }

            yield return null;
        }


        if (!isDead)
        {
            PatlamayiGerceklestir();
        }

        patlamaRoutine = null;
    }


    // =========================================================
    // PATLAMA
    // =========================================================

    private void PatlamayiGerceklestir()
    {
        if (
            isDead ||
            patlamaGerceklesti
        )
            return;


        patlamaGerceklesti = true;

        patlamaHazirlaniyor = false;


        // Gerçek patlama sesi.
        SesCal(
            patlamaSesAdi,
            patlamaSesSeviyesi
        );


        // Patlama görsel efektleri.
        PatlamaEfektleriniOlustur();


        // Patlama yarýçapýndaki oyuncuya hasar.
        PatlamaHasariUygula();


        // Kamera tepkisi.
        if (KameraTakip.Instance != null)
        {
            KameraTakip.Instance.FerahlamaTepkisi(
                kameraTepkisi
            );
        }


        // Bitki artýk ölü kabul edilir.
        OlumuBaslat();
    }


    // =========================================================
    // PATLAMA EFEKTLERI
    // =========================================================

    private void PatlamaEfektleriniOlustur()
    {
        Vector3 pozisyon = transform.position;


        if (patlamaEfektiPrefab != null)
        {
            Instantiate(
                patlamaEfektiPrefab,
                pozisyon,
                Quaternion.identity
            );
        }


        if (patlamaHalkaPrefab != null)
        {
            GameObject halka = Instantiate(
                patlamaHalkaPrefab,
                pozisyon,
                Quaternion.identity
            );


            float cap =
                Mathf.Max(0f, patlamaYaricapi) *
                2f *
                Mathf.Max(0.05f, halkaOlcekCarpani);


            halka.transform.localScale *= cap;
        }
    }


    // =========================================================
    // PATLAMA HASARI
    // =========================================================

    private void PatlamaHasariUygula()
    {
        if (damage <= 0 || patlamaYaricapi <= 0f)
            return;


        Collider2D[] hits =
            Physics2D.OverlapCircleAll(
                transform.position,
                patlamaYaricapi,
                hasarKatmani
            );


        hasarAlanOyuncular.Clear();


        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];

            if (hit == null)
                continue;


            PlayerMovement playerMovement =
                hit.GetComponentInParent<PlayerMovement>();


            // Oyuncunun Rigidbody nesnesinde PlayerMovement bulunabilir.
            if (
                playerMovement == null &&
                hit.attachedRigidbody != null
            )
            {
                playerMovement =
                    hit.attachedRigidbody.GetComponentInParent<PlayerMovement>();
            }


            // Oyuncuyu taný.
            Transform oyuncuKoku =
                OyuncuKokunuBul(hit.transform);


            if (
                oyuncuKoku == null &&
                playerMovement == null
            )
                continue;


            if (playerMovement != null)
                oyuncuKoku = playerMovement.transform;


            // Ayný oyuncunun birden fazla Collider'ý varsa
            // tek bir hasar uygula.
            if (!hasarAlanOyuncular.Add(oyuncuKoku))
                continue;


            // Öncelikle IDamageable ara.
            IDamageable damageable = null;

            MonoBehaviour[] components =
                hit.GetComponentsInParent<MonoBehaviour>();


            foreach (MonoBehaviour component in components)
            {
                if (component is IDamageable hedef)
                {
                    damageable = hedef;
                    break;
                }
            }


            if (damageable != null)
            {
                damageable.TakeDamage(damage);
            }
            else if (playerMovement != null)
            {
                playerMovement.TakeDamage(damage);
            }
        }
    }


    // =========================================================
    // OYUNCU KOKUNU BUL
    // =========================================================

    private Transform OyuncuKokunuBul(Transform hedef)
    {
        Transform current = hedef;

        while (current != null)
        {
            if (current.CompareTag("Player"))
                return current;

            current = current.parent;
        }

        return null;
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
        if (
            isDead ||
            amount <= 0f
        )
            return;


        health -= amount;


        if (knockbackDirection.sqrMagnitude > 0.0001f)
        {
            sonDarbeYonu =
                knockbackDirection.normalized;
        }


        // Vuruþ yazýsý.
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


        // Vuruþ efekti.
        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                transform.position,
                Quaternion.identity
            );
        }


        // Hasar parlamasý.
        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine =
            StartCoroutine(FlashWhite());


        // Saðlýðý biterse patlamadan ölür.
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
                    hasarSesAdi,
                    hasarSesSeviyesi
                );

                sonrakiHasarSesiZamani =
                    Time.time +
                    Mathf.Max(0.05f, hasarSesiTekrarAraligi);
            }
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
                patlamaHazirlaniyor
                ? patlamaTelgrafRengi
                : orijinalRenk;
        }


        flashRoutine = null;
    }


    // =========================================================
    // NORMAL OLUM
    // =========================================================

    private void Die()
    {
        if (isDead)
            return;


        OlumuBaslat();
    }


    // =========================================================
    // OLUM SISTEMI
    // =========================================================

    private void OlumuBaslat()
    {
        if (isDead)
            return;


        isDead = true;

        gameObject.tag = "Untagged";

        patlamaHazirlaniyor = false;


        // Patlayarak ölmediyse normal ölüm sesini çal.
        // Patlama sesini zaten PatlamayiGerceklestir çaldý.
        if (!patlamaGerceklesti)
        {
            SesCal(
                olumSesAdi,
                olumSesSeviyesi
            );
        }


        // Hazýrlýk ve parlama coroutine'lerini durdur.
        if (patlamaRoutine != null)
        {
            StopCoroutine(patlamaRoutine);
            patlamaRoutine = null;
        }

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }


        GozleriAyarla(false);


        // Özel ölüm cesedi.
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
            // Ölüm cesedi yoksa bitki gövdesi ezilir.
            if (gorselTransform != null)
            {
                gorselTransform.localPosition =
                    gorselBaslangicPos +
                    new Vector3(0f, -0.04f, 0f);

                gorselTransform.localRotation =
                    gorselBaslangicRotasyonu *
                    Quaternion.Euler(0f, 0f, 8f);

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


        // Fizik sisteminden çýkar.
        if (rb != null)
        {
            SetVelocity(Vector2.zero);

            rb.bodyType = RigidbodyType2D.Static;
        }


        // Dalga sistemine bildir.
        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        if (waveManager != null)
            waveManager.EnemyDied();


        // Öldürme sayýsý.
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


        // Kamera tepkisi. Normal öldürmede daha hafif.
        if (
            !patlamaGerceklesti &&
            KameraTakip.Instance != null
        )
        {
            KameraTakip.Instance.FerahlamaTepkisi(0.12f);
        }


        // Ganimetler.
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
        yield return new WaitForSeconds(0.16f);


        float sonmeSuresi =
            Mathf.Min(0.8f, toplamSure * 0.2f);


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
    }


    public void SetStats(float newHealth, float unusedSpeed)
    {
        health = Mathf.Max(1f, newHealth);

        baslangicCani = health;
    }


    public void SetStats(
        float newHealth,
        float unusedSpeed,
        int newDamage,
        float unusedCooldown = -1f
    )
    {
        health = Mathf.Max(1f, newHealth);

        baslangicCani = health;

        damage = Mathf.Max(1, newDamage);

        baslangicHasari = damage;
    }


    // =========================================================
    // FIZIK HIZI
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
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        // Oyuncuyu tetikleyen mesafe.
        Gizmos.color =
            new Color(1f, 0.65f, 0.2f, 0.75f);

        Gizmos.DrawWireSphere(
            transform.position,
            tetiklenmeMesafesi
        );


        // Patlama hasar alaný.
        Gizmos.color =
            new Color(1f, 0.15f, 0.2f, 0.75f);

        Gizmos.DrawWireSphere(
            transform.position,
            patlamaYaricapi
        );
    }
}