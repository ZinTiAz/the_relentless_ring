using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class DashEnemyAI : MonoBehaviour, IDamageable
{
    [Header("Temel Ayarlar")]
    public float maxCan = 22f;
    private float mevcutCan;
    public float normalHiz = 2.8f;
    public float hasar = 8f;
    public float dashHasari = 14f;
    public float dashItmeGucu = 4.5f;
    public float saldiriAraligi = 1.0f;
    private float sonSaldiriZamani = -10f;

    [Header("Dash Mesafesi ve Zamanlama")]
    [Tooltip("Düþman bu mesafeye girdiðinde dash hazýrlýðýna baþlar.")]
    public float tetiklenmeMesafesi = 6.2f;

    [Tooltip("Bunun çok yakýnýna gelmiþse dash baþlatmaz; takip etmeyi sürdürür.")]
    public float minimumDashMesafesi = 2.3f;

    [Tooltip("Dash öncesi uyarý süresi. Oyuncunun tepki verebilmesi için çok kýsa tutulmamalý.")]
    public float gerilmeSuresi = 0.58f;

    [Tooltip("Oyuncunun hareketinden alýnacak tahmin süresi.")]
    public float oyuncuHizTahminSuresi = 0.25f;

    [Range(0f, 1.5f)]
    public float onAlmaGucu = 0.65f;

    [Tooltip("Tahmin edilen oyuncu konumunun ne kadar ilerisine geçileceði.")]
    public float dashAsimPayi = 0.55f;

    [Tooltip("Bir dash'in ulaþabileceði en uzun mesafe.")]
    public float dashMesafesi = 7.2f;

    [Tooltip("Dash'in hedef çok yakýn olsa bile kat edeceði en az mesafe.")]
    public float minimumDashYolculugu = 3.2f;

    public float dashHizi = 15f;
    public float beklemeSuresi = 2.8f;

    [Range(0f, 2f)]
    public float dashSonrasiGeriSekme = 0.75f;

    [Tooltip("Dash bittikten sonra kýsa toparlanma süresi.")]
    public float toparlanmaSuresi = 0.38f;

    [Header("Hazýrlýk Görseli")]
    [Tooltip("Hazýrlýk sýrasýnda kullanýlacak hafif, soðuk ton. Kýrmýzý yol/çizgi kullanýlmaz.")]
    public Color gerilmeTelgrafRengi = new Color(0.68f, 0.70f, 0.79f, 1f);

    [Range(0f, 0.4f)]
    [Tooltip("Hazýrlýk sýrasýnda sprite rengine eklenecek hafif renk etkisi.")]
    public float gerilmeRenkGucu = 0.18f;

    [Tooltip("Dash boyunca oluþan iz. Parlak bir yol göstergesi deðildir; yalnýzca kýsa hareket izi oluþturur.")]
    public bool dashIziAktif = true;

    [Range(0.05f, 0.35f)]
    public float dashIziSuresi = 0.14f;

    [Range(0.08f, 0.5f)]
    public float dashIziKalinligi = 0.23f;

    public Color dashIziRengi = new Color(0.53f, 0.57f, 0.67f, 0.30f);


    // =========================================================
    // SESLER
    // =========================================================

    [Header("Sesler")]

    [Range(0f, 1f)]
    public float hirlamaSesSeviyesi = 0.35f;

    [Range(0f, 1f)]
    public float dashSarjSesSeviyesi = 0.7f;

    [Range(0f, 1f)]
    public float dashSesSeviyesi = 0.85f;

    [Range(0f, 1f)]
    public float isirikSesSeviyesi = 0.75f;

    [Range(0f, 1f)]
    public float hasarSesSeviyesi = 0.8f;

    [Range(0f, 1f)]
    public float olumSesSeviyesi = 0.9f;

    [Tooltip("Hýrlama sesleri arasýndaki minimum bekleme.")]
    public float hirlamaMinAraligi = 4.5f;

    [Tooltip("Hýrlama sesleri arasýndaki maksimum bekleme.")]
    public float hirlamaMaxAraligi = 7f;

    [Tooltip("Hýrlama sesinin duyulabileceði yaklaþýk mesafe.")]
    public float hirlamaDuyulmaMesafesi = 8f;


    [Header("Düþük Can Öfke Ayarý")]
    public bool ofkeBeklemeAktif = true;

    [Range(0.05f, 0.7f)]
    public float ofkeCanOrani = 0.35f;

    [Range(0.55f, 1f)]
    public float ofkeBeklemeCarpani = 0.82f;


    [Header("Takip ve Sürü Ayrýlmasý")]
    public float ayrilmaMesafesi = 1.25f;
    public float ayrilmaGucu = 2.7f;
    public LayerMask ayrilmaKatmani;

    [Range(0f, 1.1f)]
    public float kanatAcisiOfseti = 0.34f;

    public float kanatDegistirmeAraligi = 2.2f;
    public bool sikismaKurtarmaAktif = true;
    public float sikismaEsikHizi = 0.35f;
    public float sikismaKontrolSuresi = 0.4f;


    [Header("Dash Duvar Kontrolü")]
    [Tooltip("0 býrakýlýrsa tüm katmanlar taranýr; Player/Enemy ve trigger collider'lar engel sayýlmaz. Ýstersen yalnýzca duvar katmanýný seç.")]
    public LayerMask dashEngelKatmani;

    [Range(0.05f, 0.8f)]
    public float dashCastYaricapCarpani = 0.72f;


    [Header("Dash Animasyon Kareleri (7 Kare Sýrayla)")]
    [Tooltip("0-1: Gerilme, 2-3: Fýrlama, 4: Dash boyunca kalan form, 5-6: Yere konma")]
    public Sprite[] dashKareleri;


    [Header("Görsel Tepki ve Ölüm / Kül Ayarý")]
    public bool varsayilanSagaBakiyor = true;
    public bool squashStretchAktif = true;

    [Range(1f, 1.35f)]
    public float darbeEsnekligi = 1.12f;

    public float kulKalmaSuresi = 4.0f;
    public bool kulEfektiIleSonme = true;

    [Range(0.5f, 1f)]
    public float olumKuculmeOrani = 0.84f;

    public bool kanIzindeRastgeleDondur = true;

    public Color hasarFlashRengi = new Color(1f, 0.86f, 0.87f, 1f);


    [Header("Ekonomi ve XP")]
    public int minGold = 2;
    public int maxGold = 3;
    public float xpDagilmaYaricapi = 0.35f;

    [Range(0f, 1f)]
    public float ekstraKristalSansi = 0.20f;

    public GameObject xpKristaliPrefab;


    [Header("Efektler")]
    [Tooltip("Ýsteðe baðlý: Dash baþlangýcýnda yalnýzca bir kez çýkan küçük kalkýþ efekti. Yol boyunca tekrarlanmaz.")]
    public GameObject dashIzPrefabi;

    public GameObject vurusEfektiPrefab;
    public GameObject hasarYazisiPrefab;
    public GameObject[] kanBirikintisiPrefablari;


    private Transform oyuncu;
    private Rigidbody2D oyuncuRb;
    private Collider2D kendiCollider;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;
    private TrailRenderer trail;
    private Material trailMat;
    private Color orijinalRenk = Color.white;
    private int orijinalSortingOrder;
    private Vector3 temelOlcek = Vector3.one;
    private bool orijinalColliderTrigger;

    private bool hasIsWalking;
    private bool hasIsDashing;
    private bool hasHurt;
    private bool hasDie;

    private enum Durum { Takip, Gerilme, Dash, Bekleme }

    private Durum aktifDurum = Durum.Takip;

    private float sonDashZamani = -10f;
    private float bireyselHizCarpani = 1f;
    private float bireyselBeklemeCarpani = 1f;
    private float sonrakiHirlamaZamani;

    private Vector2 dashYonu = Vector2.right;
    private Vector2 dashBaslangicPos;
    private Vector2 kilitliHedefKonumu;

    private float aktifDashMesafesi;
    private float dashIlerlemeMesafesi;

    private bool dashHasariVerildi;
    private bool duvaraCarpti;
    private bool isDead;
    private bool isHurt;

    private float kanatYonu = 1f;
    private float sonrakiKanatDegisimZamani;
    private float sikismaSayaci;
    private float kurtarmaSayaci;
    private float kurtarmaYonuX = 1f;

    private Coroutine dashRoutine;
    private Coroutine hurtRoutine;
    private Coroutine flashRoutine;
    private Coroutine scaleRoutine;
    private Coroutine kulRoutine;

    private readonly HashSet<int> ayrilmaKimlikleri =
        new HashSet<int>();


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


    private void HirlamaZamaniniAyarla()
    {
        float minSure = Mathf.Max(1f, hirlamaMinAraligi);

        float maxSure = Mathf.Max(
            minSure,
            hirlamaMaxAraligi
        );

        sonrakiHirlamaZamani =
            Time.time + Random.Range(minSure, maxSure);
    }


    private void HirlamaKontrolEt()
    {
        if (
            isDead ||
            isHurt ||
            aktifDurum != Durum.Takip ||
            oyuncu == null
        )
            return;

        float mesafe = Vector2.Distance(
            transform.position,
            oyuncu.position
        );

        if (mesafe > hirlamaDuyulmaMesafesi)
            return;

        if (Time.time < sonrakiHirlamaZamani)
            return;

        SesCal(
            "kopek_hirlama",
            hirlamaSesSeviyesi
        );

        HirlamaZamaniniAyarla();
    }


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        sr = GetComponentInChildren<SpriteRenderer>();

        anim = GetComponent<Animator>();

        if (anim == null)
            anim = GetComponentInChildren<Animator>();

        kendiCollider = GetComponent<Collider2D>();

        temelOlcek = transform.localScale;

        if (temelOlcek.sqrMagnitude < 0.0001f)
            temelOlcek = Vector3.one;

        kanatYonu = Random.value < 0.5f ? 1f : -1f;

        if (sr != null)
        {
            orijinalRenk = sr.color;
            orijinalSortingOrder = sr.sortingOrder;
        }

        if (kendiCollider != null)
            orijinalColliderTrigger = kendiCollider.isTrigger;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode =
                CollisionDetectionMode2D.Continuous;

            rb.interpolation =
                RigidbodyInterpolation2D.Interpolate;
        }

        CacheAnimatorParameters();
        TrailKurulum();
    }


    private void Start()
    {
        if (mevcutCan <= 0f)
            mevcutCan = maxCan;

        bireyselHizCarpani =
            Random.Range(0.94f, 1.06f);

        bireyselBeklemeCarpani =
            Random.Range(0.92f, 1.08f);

        kanatYonu =
            Random.value < 0.5f ? 1f : -1f;

        sonrakiKanatDegisimZamani =
            Time.time
            + Mathf.Max(0.5f, kanatDegistirmeAraligi)
            * Random.Range(0.7f, 1.3f);

        // Her düþmanýn hýrlama zamanýný farklý baþlat.
        HirlamaZamaniniAyarla();

        // Ayný anda doðan dash düþmanlarýnýn ayný karede saldýrmasýný önler.
        float ilkDashGecikmesi =
            Random.Range(0.55f, 1.35f);

        sonDashZamani =
            Time.time + ilkDashGecikmesi - AktifBeklemeSuresi();

        OyuncuyuBul();
    }


    private void OnEnable()
    {
        isDead = false;
        isHurt = false;

        if (mevcutCan <= 0f)
            mevcutCan = maxCan;

        aktifDurum = Durum.Takip;

        dashHasariVerildi = false;
        duvaraCarpti = false;
        dashIlerlemeMesafesi = 0f;

        HirlamaZamaniniAyarla();

        if (
            rb != null &&
            rb.bodyType == RigidbodyType2D.Static
        )
            rb.bodyType = RigidbodyType2D.Dynamic;

        if (kendiCollider != null)
        {
            kendiCollider.enabled = true;
            kendiCollider.isTrigger = orijinalColliderTrigger;
        }

        if (sr != null)
        {
            sr.enabled = true;
            sr.color = orijinalRenk;
        }

        if (trail != null)
        {
            trail.emitting = false;
            trail.Clear();
        }

        transform.localScale = temelOlcek;
    }


    private void CacheAnimatorParameters()
    {
        hasIsWalking = false;
        hasIsDashing = false;
        hasHurt = false;
        hasDie = false;

        if (
            anim == null ||
            anim.runtimeAnimatorController == null
        )
            return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (
                param.name == "isWalking" &&
                param.type == AnimatorControllerParameterType.Bool
            )
                hasIsWalking = true;

            else if (
                param.name == "isDashing" &&
                param.type == AnimatorControllerParameterType.Bool
            )
                hasIsDashing = true;

            else if (
                param.name == "hurt" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasHurt = true;

            else if (
                param.name == "die" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasDie = true;
        }
    }


    private void TrailKurulum()
    {
        trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        trail.time = Mathf.Clamp(
            dashIziSuresi,
            0.05f,
            0.35f
        );

        trail.startWidth = Mathf.Clamp(
            dashIziKalinligi,
            0.08f,
            0.5f
        );

        trail.endWidth = Mathf.Max(
            0.015f,
            trail.startWidth * 0.10f
        );

        trail.minVertexDistance = 0.08f;
        trail.numCornerVertices = 2;
        trail.numCapVertices = 2;
        trail.textureMode = LineTextureMode.Stretch;
        trail.alignment = LineAlignment.View;

        Shader spriteShader =
            Shader.Find("Sprites/Default");

        if (spriteShader != null)
        {
            trailMat = new Material(spriteShader);
            trail.sharedMaterial = trailMat;
        }

        if (sr != null)
        {
            trail.sortingLayerID = sr.sortingLayerID;
            trail.sortingOrder = sr.sortingOrder - 1;
        }

        Gradient grad = new Gradient();

        Color bas = dashIziRengi;

        Color son = new Color(
            bas.r * 0.72f,
            bas.g * 0.76f,
            bas.b * 0.82f,
            0f
        );

        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(bas, 0f),
                new GradientColorKey(son, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(
                    Mathf.Clamp01(bas.a),
                    0f
                ),
                new GradientAlphaKey(0f, 1f)
            }
        );

        trail.colorGradient = grad;
        trail.emitting = false;
    }


    private bool EtiketVarMi(Transform hedef, string etiket)
    {
        Transform kontrol = hedef;

        while (kontrol != null)
        {
            if (kontrol.CompareTag(etiket))
                return true;

            kontrol = kontrol.parent;
        }

        return false;
    }


    private bool OyuncuMu(Collider2D col)
    {
        return col != null &&
               EtiketVarMi(col.transform, "Player");
    }


    private bool DusmanMi(Collider2D col)
    {
        return col != null &&
               EtiketVarMi(col.transform, "Enemy");
    }


    private IDamageable HasarAlabilenBul(Collider2D col)
    {
        if (col == null)
            return null;

        return col.GetComponentInParent<IDamageable>()
            ?? col.GetComponent<IDamageable>();
    }


    private Rigidbody2D RigidbodyBul(Collider2D col)
    {
        if (col == null)
            return null;

        return col.GetComponentInParent<Rigidbody2D>()
            ?? col.GetComponent<Rigidbody2D>();
    }


    private Vector2 GetOyuncuHizi()
    {
        if (oyuncuRb == null && oyuncu != null)
        {
            oyuncuRb =
                oyuncu.GetComponentInParent<Rigidbody2D>()
                ?? oyuncu.GetComponent<Rigidbody2D>();
        }

        if (oyuncuRb == null)
            return Vector2.zero;

#if UNITY_6000_0_OR_NEWER
        return oyuncuRb.linearVelocity;
#else
        return oyuncuRb.velocity;
#endif
    }


    private Vector2 TahminliHedefKonumuHesapla()
    {
        if (oyuncu == null)
            return transform.position;

        Vector2 hiz = GetOyuncuHizi();

        float sure =
            Mathf.Clamp(oyuncuHizTahminSuresi, 0f, 0.6f)
            * Mathf.Clamp01(onAlmaGucu);

        Vector2 tahminOffset = hiz * sure;

        // Çok hýzlý oyuncu hareketinde tahminin ekranýn öbür ucuna kaçmasýný önler.
        tahminOffset = Vector2.ClampMagnitude(
            tahminOffset,
            1.15f
        );

        return (Vector2)oyuncu.position + tahminOffset;
    }


    private Vector2 TahminliDashYonuHesapla()
    {
        Vector2 hedef = TahminliHedefKonumuHesapla();

        Vector2 fark =
            hedef - (Vector2)transform.position;

        return fark.sqrMagnitude > 0.0001f
            ? fark.normalized
            : Vector2.right;
    }


    private float AktifBeklemeSuresi()
    {
        float bekleme =
            beklemeSuresi * bireyselBeklemeCarpani;

        if (
            ofkeBeklemeAktif &&
            maxCan > 0f &&
            mevcutCan <= maxCan * ofkeCanOrani
        )
            bekleme *= ofkeBeklemeCarpani;

        return Mathf.Max(0.45f, bekleme);
    }


    private void OyuncuyuBul()
    {
        if (oyuncu != null)
            return;

        GameObject p =
            GameObject.FindGameObjectWithTag("Player");

        if (p != null)
        {
            oyuncu = p.transform;

            oyuncuRb =
                p.GetComponentInParent<Rigidbody2D>()
                ?? p.GetComponent<Rigidbody2D>();
        }
    }


    public void DalgaOlcekle(
        float canCarpani,
        float hasarCarpani,
        float hizCarpani)
    {
        maxCan *= Mathf.Max(0.05f, canCarpani);

        mevcutCan = maxCan;

        hasar *= Mathf.Max(0.05f, hasarCarpani);

        dashHasari *= Mathf.Max(0.05f, hasarCarpani);

        normalHiz *= Mathf.Max(0.05f, hizCarpani);
    }


    private void BakisYonunuAyarla(float dx)
    {
        if (sr == null)
            return;

        if (dx > 0.02f)
            sr.flipX = !varsayilanSagaBakiyor;

        else if (dx < -0.02f)
            sr.flipX = varsayilanSagaBakiyor;
    }


    private void YoneDondur(Vector2 yon)
    {
        if (yon.sqrMagnitude < 0.001f)
            return;

        bool solaBakiyor = yon.x < 0f;

        BakisYonunuAyarla(yon.x);

        float aci =
            Mathf.Atan2(yon.y, Mathf.Abs(yon.x))
            * Mathf.Rad2Deg;

        if (solaBakiyor)
            aci = -aci;

        transform.rotation =
            Quaternion.Euler(0f, 0f, aci);
    }


    private void RotasyonuSifirla()
    {
        transform.rotation = Quaternion.identity;
    }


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


    private Vector2 AyrilmaVektoruHesapla()
    {
        if (
            ayrilmaMesafesi <= 0.01f ||
            ayrilmaGucu <= 0.01f
        )
            return Vector2.zero;

        Collider2D[] yakinlar =
            ayrilmaKatmani.value != 0
            ? Physics2D.OverlapCircleAll(
                transform.position,
                ayrilmaMesafesi,
                ayrilmaKatmani
            )
            : Physics2D.OverlapCircleAll(
                transform.position,
                ayrilmaMesafesi
            );

        if (yakinlar == null || yakinlar.Length <= 1)
            return Vector2.zero;

        Vector2 itme = Vector2.zero;
        int komsuSayisi = 0;

        ayrilmaKimlikleri.Clear();

        for (int i = 0; i < yakinlar.Length; i++)
        {
            Collider2D col = yakinlar[i];

            if (col == null || !col.enabled || col.isTrigger)
                continue;

            if (
                col.transform.root == transform.root ||
                OyuncuMu(col)
            )
                continue;

            if (
                col.GetComponentInParent<IDamageable>() == null &&
                col.GetComponent<IDamageable>() == null
            )
                continue;

            Rigidbody2D otherRb = col.attachedRigidbody;

            int kimlik = otherRb != null
                ? otherRb.GetInstanceID()
                : col.transform.root.GetInstanceID();

            if (!ayrilmaKimlikleri.Add(kimlik))
                continue;

            Vector2 fark =
                (Vector2)transform.position -
                (Vector2)col.bounds.center;

            float mesafe = fark.magnitude;

            if (
                mesafe > 0.001f &&
                mesafe < ayrilmaMesafesi
            )
            {
                float oran =
                    1f - mesafe / ayrilmaMesafesi;

                itme +=
                    (fark / mesafe) * (oran * oran);

                komsuSayisi++;
            }
        }

        if (komsuSayisi == 0)
            return Vector2.zero;

        return (itme / komsuSayisi) * ayrilmaGucu;
    }


    private Vector2 TakipYonuHesapla()
    {
        if (oyuncu == null)
            return Vector2.zero;

        Vector2 fark =
            (Vector2)oyuncu.position -
            (Vector2)transform.position;

        float mesafe = fark.magnitude;

        Vector2 dogrudanYon =
            mesafe > 0.001f
            ? fark / mesafe
            : Vector2.right;

        if (
            kanatDegistirmeAraligi > 0.2f &&
            Time.time >= sonrakiKanatDegisimZamani
        )
        {
            kanatYonu *= -1f;

            sonrakiKanatDegisimZamani =
                Time.time +
                kanatDegistirmeAraligi *
                Random.Range(0.75f, 1.35f);
        }

        float aci =
            kanatYonu *
            kanatAcisiOfseti *
            Mathf.Clamp01(
                mesafe / Mathf.Max(1f, tetiklenmeMesafesi)
            );

        float cos = Mathf.Cos(aci);
        float sin = Mathf.Sin(aci);

        Vector2 kanatliYon = new Vector2(
            dogrudanYon.x * cos - dogrudanYon.y * sin,
            dogrudanYon.x * sin + dogrudanYon.y * cos
        ).normalized;

        Vector2 ayrilma = AyrilmaVektoruHesapla();

        Vector2 dikYon = new Vector2(
            -kanatliYon.y,
            kanatliYon.x
        );

        if (sikismaKurtarmaAktif)
        {
            if (kurtarmaSayaci > 0f)
            {
                kurtarmaSayaci -= Time.fixedDeltaTime;

                ayrilma += dikYon * kurtarmaYonuX * 1.8f;
            }
            else if (
                GetCurrentSpeed() < sikismaEsikHizi &&
                mesafe > 1.5f
            )
            {
                sikismaSayaci += Time.fixedDeltaTime;

                if (
                    sikismaSayaci >=
                    Mathf.Max(0.1f, sikismaKontrolSuresi)
                )
                {
                    sikismaSayaci = 0f;

                    kurtarmaSayaci = 0.32f;

                    kurtarmaYonuX =
                        Random.value < 0.5f ? -1f : 1f;
                }
            }
            else
            {
                sikismaSayaci = Mathf.Max(
                    0f,
                    sikismaSayaci - Time.fixedDeltaTime * 2f
                );
            }
        }

        Vector2 toplam =
            kanatliYon *
            normalHiz *
            bireyselHizCarpani +
            ayrilma;

        return toplam.sqrMagnitude > 0.0001f
            ? toplam
            : dogrudanYon * normalHiz;
    }


    private float DashColliderYaricapi()
    {
        if (kendiCollider == null)
            return 0.18f;

        Vector3 e = kendiCollider.bounds.extents;

        float kucukKenar = Mathf.Min(e.x, e.y);

        return Mathf.Max(
            0.06f,
            kucukKenar * dashCastYaricapCarpani
        );
    }


    private bool DashOnundeEngelVarMi(float mesafe)
    {
        if (mesafe <= 0f)
            return false;

        Vector2 merkez = kendiCollider != null
            ? (Vector2)kendiCollider.bounds.center
            : (Vector2)transform.position;

        float yaricap = DashColliderYaricapi();

        int maske =
            dashEngelKatmani.value == 0
            ? Physics2D.AllLayers
            : dashEngelKatmani.value;

        RaycastHit2D[] hits = Physics2D.CircleCastAll(
            merkez,
            yaricap,
            dashYonu,
            mesafe + 0.04f,
            maske
        );

        float enYakin = float.PositiveInfinity;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;

            if (col == null || !col.enabled || col.isTrigger)
                continue;

            if (
                col == kendiCollider ||
                col.transform.root == transform.root
            )
                continue;

            if (OyuncuMu(col) || DusmanMi(col))
                continue;

            if (
                hits[i].distance > 0.015f &&
                hits[i].distance < enYakin
            )
                enYakin = hits[i].distance;
        }

        return enYakin <= mesafe + 0.02f;
    }


    private void TetikleEsnekTepki(
        float yatayCarpan,
        float dikeyCarpan,
        float sure = 0.11f)
    {
        if (
            !squashStretchAktif ||
            isDead ||
            aktifDurum == Durum.Gerilme ||
            aktifDurum == Durum.Dash
        )
            return;

        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);

        scaleRoutine = StartCoroutine(
            EsnekOlcekRoutini(
                yatayCarpan,
                dikeyCarpan,
                sure
            )
        );
    }


    private IEnumerator EsnekOlcekRoutini(
        float yatay,
        float dikey,
        float sure)
    {
        Vector3 hedefOlcek = new Vector3(
            temelOlcek.x * yatay,
            temelOlcek.y * dikey,
            temelOlcek.z
        );

        float yariSure = Mathf.Max(0.02f, sure * 0.45f);

        float t = 0f;

        while (t < yariSure && !isDead)
        {
            t += Time.deltaTime;

            transform.localScale = Vector3.Lerp(
                temelOlcek,
                hedefOlcek,
                Mathf.Clamp01(t / yariSure)
            );

            yield return null;
        }

        t = 0f;

        while (t < yariSure && !isDead)
        {
            t += Time.deltaTime;

            transform.localScale = Vector3.Lerp(
                hedefOlcek,
                temelOlcek,
                Mathf.Clamp01(t / yariSure)
            );

            yield return null;
        }

        if (!isDead)
            transform.localScale = temelOlcek;

        scaleRoutine = null;
    }


    private IEnumerator DarbeFlashRoutini()
    {
        if (sr == null || isDead)
        {
            flashRoutine = null;
            yield break;
        }

        sr.color = hasarFlashRengi;

        yield return new WaitForSeconds(0.09f);

        if (sr != null && !isDead)
        {
            if (aktifDurum == Durum.Gerilme)
                GerilmeRenginiUygula(0.5f);
            else
                sr.color = orijinalRenk;
        }

        flashRoutine = null;
    }


    private void GerilmeRenginiUygula(float nabiz)
    {
        if (sr == null || isDead || flashRoutine != null)
            return;

        float etki =
            gerilmeRenkGucu *
            Mathf.Lerp(0.55f, 1f, nabiz);

        sr.color = Color.Lerp(
            orijinalRenk,
            gerilmeTelgrafRengi,
            etki
        );
    }


    private void AnimasyonDurumuGuncelle(
        bool walking,
        bool dashing,
        float animHizi)
    {
        if (
            anim == null ||
            anim.runtimeAnimatorController == null
        )
            return;

        if (!anim.enabled)
            anim.enabled = true;

        anim.speed = animHizi;

        if (hasIsWalking)
            anim.SetBool("isWalking", walking);

        if (hasIsDashing)
            anim.SetBool("isDashing", dashing);
    }


    private void ManuelKareGoster(int indeks)
    {
        if (
            dashKareleri == null ||
            indeks < 0 ||
            indeks >= dashKareleri.Length ||
            dashKareleri[indeks] == null ||
            sr == null
        )
            return;

        if (anim != null)
            anim.enabled = false;

        sr.sprite = dashKareleri[indeks];
    }


    private float DashMesafesiniHesapla()
    {
        float maxMesafe = Mathf.Max(0.5f, dashMesafesi);

        float minMesafe = Mathf.Clamp(
            minimumDashYolculugu,
            0.5f,
            maxMesafe
        );

        float hedefeIleriMesafe = Vector2.Dot(
            kilitliHedefKonumu -
            (Vector2)transform.position,
            dashYonu
        );

        return Mathf.Clamp(
            hedefeIleriMesafe + dashAsimPayi,
            minMesafe,
            maxMesafe
        );
    }


    private void DashColliderDurumunuAyarla(bool dashAktif)
    {
        if (kendiCollider == null)
            return;

        // Dash sýrasýnda düþmanlarýn içinden geçebilir; duvarlar CircleCast ile durdurulur.
        kendiCollider.isTrigger =
            dashAktif ? true : orijinalColliderTrigger;
    }


    private void DashTemizleVeTakibeDon(bool beklemeSuresiGuncelle)
    {
        DashColliderDurumunuAyarla(false);

        if (trail != null)
            trail.emitting = false;

        if (rb != null && rb.bodyType != RigidbodyType2D.Static)
            SetVelocity(Vector2.zero);

        if (!isDead)
        {
            RotasyonuSifirla();

            transform.localScale = temelOlcek;

            if (sr != null)
                sr.color = orijinalRenk;

            if (anim != null)
                anim.enabled = true;

            aktifDurum = Durum.Takip;

            AnimasyonDurumuGuncelle(
                true,
                false,
                0.9f
            );
        }

        if (beklemeSuresiGuncelle)
            sonDashZamani = Time.time;

        dashRoutine = null;
    }


    // =========================================================
    // DASH HAZIRLIK VE HAMLE
    // =========================================================

    private IEnumerator DengeliSicramaRoutini()
    {
        bool ozelKarelerVar =
            dashKareleri != null &&
            dashKareleri.Length >= 7;

        aktifDurum = Durum.Gerilme;

        // Dash öncesi gerilme sesi.
        SesCal(
            "kopek_dash_sarj",
            dashSarjSesSeviyesi
        );

        SetVelocity(Vector2.zero);

        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        if (!ozelKarelerVar)
            AnimasyonDurumuGuncelle(false, false, 0.85f);
        else
            ManuelKareGoster(0);

        float toplamSure = Mathf.Max(0.18f, gerilmeSuresi);

        float takipSuresi = toplamSure * 0.68f;

        float kilitSuresi = toplamSure - takipSuresi;

        float gecen = 0f;

        // Ýlk bölümde yön oyuncunun hareketine göre yumuþakça güncellenir.
        while (gecen < takipSuresi)
        {
            if (isDead || oyuncu == null)
            {
                DashTemizleVeTakibeDon(false);
                yield break;
            }

            if (Time.timeScale > 0f)
            {
                gecen += Time.deltaTime;

                dashYonu = TahminliDashYonuHesapla();

                YoneDondur(dashYonu);

                float t = Mathf.Clamp01(gecen / toplamSure);

                float nabiz =
                    0.5f +
                    0.5f * Mathf.Sin(Time.time * 13f);

                GerilmeRenginiUygula(nabiz);

                if (squashStretchAktif)
                {
                    float sikisma =
                        Mathf.SmoothStep(0f, 1f, t);

                    Vector3 hedef = new Vector3(
                        temelOlcek.x *
                        Mathf.Lerp(1f, 0.88f, sikisma),

                        temelOlcek.y *
                        Mathf.Lerp(1f, 1.10f, sikisma),

                        temelOlcek.z
                    );

                    transform.localScale = hedef;
                }
            }

            yield return null;
        }

        // Son bölümde yön kilitlenir; oyuncu son anda küçük bir kaçýþ þansý bulur.
        kilitliHedefKonumu = TahminliHedefKonumuHesapla();

        Vector2 sonFark =
            kilitliHedefKonumu -
            (Vector2)transform.position;

        if (sonFark.sqrMagnitude > 0.0001f)
            dashYonu = sonFark.normalized;

        YoneDondur(dashYonu);

        if (ozelKarelerVar)
            ManuelKareGoster(1);

        float kilitGecen = 0f;

        while (kilitGecen < kilitSuresi)
        {
            if (isDead || oyuncu == null)
            {
                DashTemizleVeTakibeDon(false);
                yield break;
            }

            if (Time.timeScale > 0f)
            {
                kilitGecen += Time.deltaTime;

                float nabiz =
                    0.55f +
                    0.25f * Mathf.Sin(Time.time * 17f);

                GerilmeRenginiUygula(nabiz);
            }

            yield return null;
        }

        if (isDead || oyuncu == null)
        {
            DashTemizleVeTakibeDon(false);
            yield break;
        }

        // Fýrlama baþlangýcý.
        dashBaslangicPos = transform.position;

        dashHasariVerildi = false;
        duvaraCarpti = false;
        dashIlerlemeMesafesi = 0f;

        aktifDashMesafesi = DashMesafesiniHesapla();

        aktifDurum = Durum.Dash;

        isHurt = false;

        // Gerçek dash hareketi baþlarken ses çalar.
        SesCal(
            "kopek_dash",
            dashSesSeviyesi
        );

        if (sr != null && flashRoutine == null)
            sr.color = orijinalRenk;

        YoneDondur(dashYonu);

        if (squashStretchAktif)
        {
            transform.localScale = new Vector3(
                temelOlcek.x * 1.18f,
                temelOlcek.y * 0.84f,
                temelOlcek.z
            );
        }

        DashColliderDurumunuAyarla(true);

        if (dashIzPrefabi != null)
            Instantiate(
                dashIzPrefabi,
                dashBaslangicPos,
                transform.rotation
            );

        if (trail != null && dashIziAktif)
        {
            trail.time = Mathf.Clamp(
                dashIziSuresi,
                0.05f,
                0.35f
            );

            trail.startWidth = Mathf.Clamp(
                dashIziKalinligi,
                0.08f,
                0.5f
            );

            trail.endWidth = Mathf.Max(
                0.015f,
                trail.startWidth * 0.10f
            );

            trail.Clear();
            trail.emitting = true;
        }

        if (!ozelKarelerVar)
        {
            AnimasyonDurumuGuncelle(false, true, 1f);
        }
        else
        {
            ManuelKareGoster(2);

            yield return new WaitForSeconds(0.035f);

            if (isDead)
            {
                DashTemizleVeTakibeDon(false);
                yield break;
            }

            ManuelKareGoster(3);

            yield return new WaitForSeconds(0.035f);

            if (isDead)
            {
                DashTemizleVeTakibeDon(false);
                yield break;
            }

            ManuelKareGoster(4);
        }

        float dashSuresi =
            aktifDashMesafesi /
            Mathf.Max(
                0.1f,
                dashHizi * bireyselHizCarpani
            ) + 0.12f;

        float dashTimer = 0f;

        while (
            dashTimer < dashSuresi &&
            dashIlerlemeMesafesi < aktifDashMesafesi
        )
        {
            if (isDead)
            {
                DashTemizleVeTakibeDon(false);
                yield break;
            }

            if (duvaraCarpti)
                break;

            if (Time.timeScale > 0f)
            {
                dashTimer += Time.deltaTime;

                dashIlerlemeMesafesi = Mathf.Max(
                    dashIlerlemeMesafesi,
                    Vector2.Dot(
                        (Vector2)transform.position -
                        dashBaslangicPos,
                        dashYonu
                    )
                );

                if (
                    ozelKarelerVar &&
                    sr != null &&
                    sr.sprite != dashKareleri[4]
                )
                    ManuelKareGoster(4);
            }

            yield return null;
        }

        if (isDead)
        {
            DashTemizleVeTakibeDon(false);
            yield break;
        }

        // Ýniþ ve toparlanma.
        DashColliderDurumunuAyarla(false);

        aktifDurum = Durum.Bekleme;

        if (trail != null)
            trail.emitting = false;

        RotasyonuSifirla();

        SetVelocity(Vector2.zero);

        if (squashStretchAktif)
        {
            transform.localScale = new Vector3(
                temelOlcek.x * 0.88f,
                temelOlcek.y * 1.14f,
                temelOlcek.z
            );
        }

        if (dashSonrasiGeriSekme > 0.05f)
        {
            SetVelocity(
                -dashYonu * dashSonrasiGeriSekme
            );

            yield return new WaitForSeconds(0.07f);

            if (!isDead)
                SetVelocity(Vector2.zero);
        }

        if (ozelKarelerVar)
        {
            ManuelKareGoster(5);

            yield return new WaitForSeconds(0.12f);

            if (isDead)
            {
                DashTemizleVeTakibeDon(false);
                yield break;
            }

            ManuelKareGoster(6);

            yield return new WaitForSeconds(
                Mathf.Max(0.08f, toparlanmaSuresi - 0.12f)
            );
        }
        else
        {
            AnimasyonDurumuGuncelle(false, false, 1f);

            yield return new WaitForSeconds(
                Mathf.Max(0.1f, toparlanmaSuresi)
            );
        }

        DashTemizleVeTakibeDon(true);
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
            return;

        if (oyuncu == null)
            OyuncuyuBul();

        if (oyuncu == null)
            return;

        // Takip sýrasýnda aralýklý hýrlama kontrolü.
        HirlamaKontrolEt();

        if (aktifDurum == Durum.Takip && !isHurt)
        {
            RotasyonuSifirla();

            BakisYonunuAyarla(
                oyuncu.position.x - transform.position.x
            );
        }

        if (aktifDurum == Durum.Takip && !isHurt)
        {
            float mesafe = Vector2.Distance(
                transform.position,
                oyuncu.position
            );

            AnimasyonDurumuGuncelle(
                true,
                false,
                0.9f
            );

            if (
                mesafe <= tetiklenmeMesafesi &&
                mesafe >= minimumDashMesafesi &&
                Time.time >= sonDashZamani + AktifBeklemeSuresi()
            )
            {
                if (dashRoutine != null)
                    StopCoroutine(dashRoutine);

                dashRoutine = StartCoroutine(
                    DengeliSicramaRoutini()
                );
            }
        }
    }


    // =========================================================
    // FIXED UPDATE
    // =========================================================

    private void FixedUpdate()
    {
        if (
            isDead ||
            oyuncu == null ||
            Time.timeScale == 0f ||
            rb == null
        )
            return;

        if (isHurt)
            return;

        if (aktifDurum == Durum.Takip)
        {
            SetVelocity(TakipYonuHesapla());
        }
        else if (aktifDurum == Durum.Bekleme)
        {
            Vector2 ayrilma = AyrilmaVektoruHesapla();

            SetVelocity(
                ayrilma.sqrMagnitude > 0.01f
                ? ayrilma * 0.35f
                : Vector2.zero
            );
        }
        else if (aktifDurum == Durum.Dash)
        {
            float adimMesafesi =
                dashHizi *
                bireyselHizCarpani *
                Time.fixedDeltaTime;

            if (DashOnundeEngelVarMi(adimMesafesi + 0.04f))
            {
                duvaraCarpti = true;

                SetVelocity(Vector2.zero);

                return;
            }

            SetVelocity(
                dashYonu *
                dashHizi *
                bireyselHizCarpani
            );
        }
        else
        {
            SetVelocity(Vector2.zero);
        }
    }


    // =========================================================
    // DASH VE NORMAL SALDIRI
    // =========================================================

    private void UygulaDashIsabeti(Collider2D other)
    {
        if (
            isDead ||
            aktifDurum != Durum.Dash ||
            dashHasariVerildi
        )
            return;

        if (
            other == null ||
            !other.enabled ||
            !OyuncuMu(other)
        )
            return;

        dashHasariVerildi = true;

        // Dash sýrasýnda oyuncuya temas.
        SesCal(
            "kopek_isirik",
            isirikSesSeviyesi
        );

        IDamageable dmg = HasarAlabilenBul(other);

        if (dmg != null)
        {
            dmg.TakeDamage(
                dashHasari,
                dashYonu * dashItmeGucu
            );
        }
        else
        {
            PlayerMovement p =
                other.GetComponentInParent<PlayerMovement>()
                ?? other.GetComponent<PlayerMovement>();

            if (p != null)
                p.TakeDamage(Mathf.RoundToInt(dashHasari));
        }

        if (vurusEfektiPrefab != null)
        {
            Instantiate(
                vurusEfektiPrefab,
                other.bounds.ClosestPoint(transform.position),
                Quaternion.identity
            );
        }

        sonSaldiriZamani = Time.time;
    }


    private void UygulaNormalTemasHasari(Collider2D other)
    {
        if (
            isDead ||
            aktifDurum != Durum.Takip ||
            other == null ||
            !OyuncuMu(other)
        )
            return;

        if (
            Time.time <
            sonSaldiriZamani +
            Mathf.Max(0.05f, saldiriAraligi)
        )
            return;

        // Normal temas saldýrýsýnda ýsýrýk sesi.
        SesCal(
            "kopek_isirik",
            isirikSesSeviyesi
        );

        IDamageable dmg = HasarAlabilenBul(other);

        if (dmg != null)
        {
            dmg.TakeDamage(hasar);
        }
        else
        {
            PlayerMovement p =
                other.GetComponentInParent<PlayerMovement>()
                ?? other.GetComponent<PlayerMovement>();

            if (p == null)
                return;

            p.TakeDamage(Mathf.RoundToInt(hasar));
        }

        sonSaldiriZamani = Time.time;
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        UygulaDashIsabeti(other);

        UygulaNormalTemasHasari(other);
    }


    private void OnTriggerStay2D(Collider2D other)
    {
        UygulaDashIsabeti(other);

        UygulaNormalTemasHasari(other);
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null)
            return;

        UygulaDashIsabeti(collision.collider);

        UygulaNormalTemasHasari(collision.collider);
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision == null)
            return;

        UygulaDashIsabeti(collision.collider);

        UygulaNormalTemasHasari(collision.collider);
    }


    // =========================================================
    // HASAR ALMA
    // =========================================================

    public void TakeDamage(float hasarMiktari)
    {
        TakeDamage(hasarMiktari, Vector2.zero);
    }


    public void TakeDamage(
        float hasarMiktari,
        Vector2 itmeYonu)
    {
        if (isDead || hasarMiktari <= 0f)
            return;

        mevcutCan -= hasarMiktari;

        if (hasarYazisiPrefab != null)
        {
            Vector3 yaziPozisyonu =
                transform.position +
                new Vector3(0f, 0.8f, 0f);

            GameObject yaziObj = Instantiate(
                hasarYazisiPrefab,
                yaziPozisyonu,
                Quaternion.identity
            );

            FloatingText ft =
                yaziObj.GetComponent<FloatingText>();

            if (ft != null)
                ft.Kurulum(Mathf.RoundToInt(hasarMiktari));
        }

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

        flashRoutine = StartCoroutine(
            DarbeFlashRoutini()
        );

        // Ölümcül olmayan hasarda hasar sesi.
        // Ölümcül darbede yalnýzca ölüm sesi çalacak.
        if (mevcutCan <= 0f)
        {
            Olum();
            return;
        }

        SesCal(
            "kopek_hasar",
            hasarSesSeviyesi
        );

        // Hazýrlýk sýrasýnda isabet alýrsa dash iptal olur.
        // Bu, oyuncuya karþýlýk verme fýrsatý tanýr.
        if (aktifDurum == Durum.Gerilme)
        {
            if (dashRoutine != null)
            {
                StopCoroutine(dashRoutine);
                dashRoutine = null;
            }

            aktifDurum = Durum.Takip;

            DashColliderDurumunuAyarla(false);

            transform.localScale = temelOlcek;

            RotasyonuSifirla();

            if (sr != null)
                sr.color = orijinalRenk;

            sonDashZamani = Time.time;
        }

        TetikleEsnekTepki(
            darbeEsnekligi,
            2f - darbeEsnekligi,
            0.11f
        );

        if (aktifDurum != Durum.Dash)
        {
            if (hurtRoutine != null)
                StopCoroutine(hurtRoutine);

            hurtRoutine = StartCoroutine(
                HasarTepkiRoutini(itmeYonu)
            );
        }
    }


    private IEnumerator HasarTepkiRoutini(Vector2 itmeYonu)
    {
        isHurt = true;

        RotasyonuSifirla();

        if (itmeYonu.sqrMagnitude > 0.0001f)
            SetVelocity(itmeYonu.normalized * 3.2f);
        else
            SetVelocity(Vector2.zero);

        if (
            anim != null &&
            anim.runtimeAnimatorController != null
        )
        {
            if (!anim.enabled)
                anim.enabled = true;

            anim.speed = 1f;

            if (hasIsWalking)
                anim.SetBool("isWalking", false);

            if (hasHurt)
            {
                anim.ResetTrigger("hurt");

                anim.SetTrigger("hurt");
            }
        }

        yield return new WaitForSeconds(0.24f);

        isHurt = false;

        hurtRoutine = null;
    }


    // =========================================================
    // ÖLÜM
    // =========================================================

    private void Olum()
    {
        if (isDead)
            return;

        isDead = true;

        // Ölüm sesi yalnýzca bir kez çalar.
        SesCal(
            "kopek_olum",
            olumSesSeviyesi
        );

        gameObject.tag = "Untagged";

        aktifDurum = Durum.Bekleme;

        if (dashRoutine != null)
        {
            StopCoroutine(dashRoutine);
            dashRoutine = null;
        }

        if (hurtRoutine != null)
        {
            StopCoroutine(hurtRoutine);
            hurtRoutine = null;
        }

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        transform.localScale = temelOlcek;

        RotasyonuSifirla();

        if (trail != null)
            trail.emitting = false;

        if (kendiCollider != null)
        {
            kendiCollider.isTrigger = orijinalColliderTrigger;

            kendiCollider.enabled = false;
        }

        if (sr != null)
        {
            sr.color = orijinalRenk;

            sr.sortingOrder = orijinalSortingOrder - 1;
        }

        if (KameraTakip.Instance != null)
        {
            KameraTakip.Instance.FerahlamaTepkisi(0.16f);
        }

        WaveManager wm =
            FindFirstObjectByType<WaveManager>();

        if (wm != null)
            wm.EnemyDied();

        if (GameManager.Instance != null)
            GameManager.Instance.AddKill();

        if (oyuncu == null)
            OyuncuyuBul();

        if (oyuncu != null)
        {
            PlayerMovement p =
                oyuncu.GetComponentInParent<PlayerMovement>()
                ?? oyuncu.GetComponent<PlayerMovement>();

            if (p != null)
            {
                int alt = Mathf.Min(minGold, maxGold);

                int ust = Mathf.Max(minGold, maxGold);

                int verilecekAltin =
                    Random.Range(alt, ust + 1);

                if (verilecekAltin > 0)
                    p.AddGold(verilecekAltin);
            }
        }

        XPOlustur();

        KanBiriktisiOlustur();

        SetVelocity(Vector2.zero);

        if (rb != null)
            rb.bodyType = RigidbodyType2D.Static;

        if (
            anim != null &&
            anim.runtimeAnimatorController != null
        )
        {
            anim.enabled = true;

            anim.speed = 1f;

            if (hasIsWalking)
                anim.SetBool("isWalking", false);

            if (hasIsDashing)
                anim.SetBool("isDashing", false);

            if (hasHurt)
                anim.ResetTrigger("hurt");

            if (hasDie)
                anim.SetTrigger("die");
        }

        if (kulRoutine != null)
            StopCoroutine(kulRoutine);

        kulRoutine = StartCoroutine(
            KulYokOlmaRoutini()
        );
    }


    // =========================================================
    // XP VE KAN
    // =========================================================

    private void XPOlustur()
    {
        if (xpKristaliPrefab == null)
            return;

        Vector2 offset =
            Random.insideUnitCircle * xpDagilmaYaricapi;

        Instantiate(
            xpKristaliPrefab,
            transform.position +
            new Vector3(offset.x, offset.y, 0f),
            Quaternion.identity
        );

        if (Random.value < ekstraKristalSansi)
        {
            Vector2 extraOffset =
                Random.insideUnitCircle * xpDagilmaYaricapi;

            Instantiate(
                xpKristaliPrefab,
                transform.position +
                new Vector3(extraOffset.x, extraOffset.y, 0f),
                Quaternion.identity
            );
        }
    }


    private void KanBiriktisiOlustur()
    {
        if (
            kanBirikintisiPrefablari == null ||
            kanBirikintisiPrefablari.Length == 0
        )
            return;

        List<GameObject> uygunlar =
            new List<GameObject>();

        for (
            int i = 0;
            i < kanBirikintisiPrefablari.Length;
            i++
        )
        {
            if (kanBirikintisiPrefablari[i] != null)
                uygunlar.Add(kanBirikintisiPrefablari[i]);
        }

        if (uygunlar.Count == 0)
            return;

        GameObject prefab =
            uygunlar[Random.Range(0, uygunlar.Count)];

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
    // KÜL VE ÖLÜM ANÝMASYONU
    // =========================================================

    private IEnumerator KulYokOlmaRoutini()
    {
        yield return new WaitForSeconds(0.75f);

        if (anim != null)
            anim.enabled = false;

        yield return new WaitForSeconds(
            Mathf.Max(0.1f, kulKalmaSuresi)
        );

        if (sr != null)
        {
            const float sure = 0.55f;

            float gecen = 0f;

            Color baslangic = sr.color;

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

            while (gecen < sure && sr != null)
            {
                if (Time.timeScale > 0f)
                {
                    gecen += Time.deltaTime;

                    float oran =
                        Mathf.Clamp01(gecen / sure);

                    sr.color = Color.Lerp(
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

        kulRoutine = null;

        if (this != null && gameObject != null)
            Destroy(gameObject);
    }


    // =========================================================
    // TEMÝZLÝK
    // =========================================================

    private void OnDestroy()
    {
        isDead = true;

        if (dashRoutine != null)
            StopCoroutine(dashRoutine);

        if (hurtRoutine != null)
            StopCoroutine(hurtRoutine);

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);

        if (kulRoutine != null)
            StopCoroutine(kulRoutine);

        if (trailMat != null)
        {
            Destroy(trailMat);

            trailMat = null;
        }
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color =
            new Color(0.62f, 0.66f, 0.78f, 0.22f);

        Gizmos.DrawWireSphere(
            transform.position,
            tetiklenmeMesafesi
        );

        Gizmos.color =
            new Color(0.55f, 0.60f, 0.72f, 0.28f);

        Gizmos.DrawWireSphere(
            transform.position,
            ayrilmaMesafesi
        );

        if (
            aktifDurum == Durum.Gerilme ||
            aktifDurum == Durum.Dash
        )
        {
            // Yalnýzca Scene görünümünde debug çizgisi; oyun ekranýnda kýrmýzý yol yok.
            Gizmos.color =
                new Color(0.62f, 0.66f, 0.78f, 0.45f);

            Gizmos.DrawRay(
                transform.position,
                dashYonu * aktifDashMesafesi
            );
        }
    }
}