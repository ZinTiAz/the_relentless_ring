using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour, IDamageable
{
    public enum DavranisRolu
    {
        Otomatik,
        DogrudanGel,
        TakipEt,
        ArkadanDon,
        CemberKapat
    }

    [Header("Temel Nitelikler")]
    public float health = 10f;
    public float moveSpeed = 2.65f;
    public int damage = 10;
    public float attackCooldown = 1.05f;
    public float knockbackLength = 0.12f;

    [Range(0f, 1f)]
    public float knockbackResistance = 0.35f;


    [Header("Sürü Rol Dağılımı")]
    public DavranisRolu davranisRolu = DavranisRolu.CemberKapat;

    [Range(0f, 1f)]
    public float dogrudanGelOrani = 0.45f;

    [Range(0f, 1f)]
    public float takipEtOrani = 0.25f;

    [Range(0f, 1f)]
    public float arkadanDonOrani = 0.15f;

    [Range(0f, 1f)]
    public float cemberKapatOrani = 0.15f;

    public float arkadanDonmeMesafesi = 3.2f;
    public float arkadanDonmeKuvveti = 0.85f;
    public float cemberBaslangicYaricapi = 3.6f;
    public float cemberKapatmaHizi = 0.55f;


    [Header("Düşük Can Öfke İvmesi")]
    public bool ofkeAktif = true;

    [Range(0.05f, 0.7f)]
    public float ofkeCanOrani = 0.35f;

    public float ofkeHizCarpani = 1.25f;

    public Color ofkeSurekliRenk =
        new Color(1f, 0.28f, 0.36f, 1f);


    [Header("Kalabalık Ayrışması")]
    public float ayrismaMesafesi = 1.35f;
    public float ayrismaGucu = 2.15f;
    public float hareketYumusakligi = 10f;
    public LayerMask dusmanKatmani;


    [Header("Sıkışma Kurtarma")]
    public bool sikismaKurtarmaAktif = true;
    public float sikismaEsikHizi = 0.28f;
    public float sikismaSuresi = 0.32f;
    public float kurtarmaSuresi = 0.28f;


    [Header("Saldırı Telgrafı ve Hamle")]
    public float saldiriHazirlikSuresi = 0.22f;
    public float saldiriMenzili = 2.15f;
    public float saldiriHamleHizi = 6.5f;
    public float saldiriHamleSuresi = 0.18f;

    public Color saldiriUyariRengi =
        new Color(0.72f, 0.82f, 0.92f, 1f);

    [Tooltip("Collider bulunmuyorsa merkezler arasındaki saldırı temas mesafesi.")]
    [Min(0.1f)]
    public float saldiriColliderYoksaMenzil = 0.85f;

    [Tooltip("Collider'lar arasında kabul edilen küçük temas toleransı.")]
    [Min(0f)]
    public float saldiriEkTemasMesafesi = 0.12f;

    public bool saldiriSonrasiGeriAdim = false;
    public float geriAdimSuresi = 0.12f;
    public float geriAdimHizi = 1.2f;


    [Header("Ses Efektleri")]

    [Tooltip("Düşman doğduğunda çalınacak ses. Boş bırakılabilir.")]
    [SerializeField] private string dogusSesi = "";

    [Tooltip("Saldırı hazırlığı sırasında çalınacak ses.")]
    [SerializeField] private string saldiriHazirlikSesi = "";

    [Tooltip("Saldırı gerçekten başladığında çalınacak ses.")]
    [SerializeField] private string saldiriSesi = "";

    [Tooltip("Düşman hasar aldığında çalınacak ses.")]
    [SerializeField] private string hasarSesi = "";

    [Tooltip("Düşman öldüğünde çalınacak ses.")]
    [SerializeField] private string olumSesi = "";

    [Range(0f, 1f)]
    [SerializeField] private float dogusSesSeviyesi = 0.55f;

    [Range(0f, 1f)]
    [SerializeField] private float saldiriHazirlikSesSeviyesi = 0.7f;

    [Range(0f, 1f)]
    [SerializeField] private float saldiriSesSeviyesi = 0.8f;

    [Range(0f, 1f)]
    [SerializeField] private float hasarSesSeviyesi = 0.65f;

    [Range(0f, 1f)]
    [SerializeField] private float olumSesSeviyesi = 0.75f;

    [Tooltip("Arka arkaya alınan hasarlarda seslerin üst üste binmesini sınırlar.")]
    [Min(0f)]
    [SerializeField] private float hasarSesiAraligi = 0.08f;


    [Header("Görsel Tepki ve Ölüm")]
    public bool varsayilanSagaBakiyor = true;
    public bool squashStretchAktif = true;

    [Range(1f, 1.35f)]
    public float darbeEsnekligi = 1.12f;

    public Color hasarParlamaRengi =
        new Color(0.92f, 0.96f, 1f, 1f);

    public int cesetSortingOrder = 3;
    public int maxSahnedekiCesetSayisi = 20;
    public float cesetKalmaSuresi = 30f;

    public Color cesetRengi =
        new Color(0.42f, 0.38f, 0.40f, 1f);

    [Range(0f, 35f)]
    public float olumYatirAcisi = 16f;

    public bool kulEfektiIleSonme = true;

    [Range(0.5f, 1f)]
    public float olumKuculmeOrani = 0.82f;

    public float olumSavrulmaGucu = 1.4f;
    public bool kanIzindeRastgeleDondur = true;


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


    private static readonly List<Enemy> aktifDusmanlar =
        new List<Enemy>();

    private static readonly List<Enemy> aktifCesetler =
        new List<Enemy>();


    private Transform player;
    private Rigidbody2D playerRb;
    private Collider2D playerCol;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;
    private Collider2D col;
    private WaveManager waveManager;


    private bool hasIsWalking;
    private bool hasHurt;
    private bool hasAttack;
    private bool hasIsDead;


    private DavranisRolu aktifRol =
        DavranisRolu.CemberKapat;

    private float rolHizCarpani = 1f;
    private float donusYonu = 1f;
    private float mevcutCemberYaricapi;


    private float baslangicCani = 10f;

    private Vector3 temelOlcek = Vector3.one;
    private Color temelSpriteRengi = Color.white;


    private float knockbackCount;

    private float geriAdimSayaci;
    private Vector2 geriAdimYonu;

    private float hamleSayaci;
    private Vector2 hamleYonu;
    private bool hamleHasariVerildi;


    private float lastAttackTime;

    private float sonrakiSaldiriTetikZamani = -1f;

    private Vector2 kilitliSaldiriYonu;


    private float sikismaSayaci;
    private float kurtarmaSayaci;
    private float kurtarmaYonuX = 1f;

    private Vector2 sonDarbeYonu;


    private bool isDead;
    private bool erkenSonmeBaslatildi;

    private float sonrakiHasarSesiZamani;


    private Coroutine flashRoutine;
    private Coroutine scaleRoutine;
    private Coroutine deathRoutine;


    // =========================================================
    // SES
    // =========================================================

    private void DusmanSesiCal(string sesAdi, float sesSeviyesi)
    {
        if (string.IsNullOrWhiteSpace(sesAdi))
            return;

        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySFX(
            sesAdi,
            Mathf.Clamp01(sesSeviyesi)
        );
    }


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        sprite =
            GetComponentInChildren<SpriteRenderer>() ??
            GetComponent<SpriteRenderer>();

        col = GetComponent<Collider2D>();

        baslangicCani = Mathf.Max(1f, health);

        temelOlcek = transform.localScale;

        if (temelOlcek.sqrMagnitude < 0.0001f)
            temelOlcek = Vector3.one;

        if (sprite != null)
            temelSpriteRengi = sprite.color;

        donusYonu = Random.value < 0.5f ? 1f : -1f;

        mevcutCemberYaricapi =
            Mathf.Max(1.4f, cemberBaslangicYaricapi);

        attackCooldown = Mathf.Max(0.1f, attackCooldown);

        lastAttackTime =
            Time.time -
            Random.Range(0f, attackCooldown * 0.65f);

        if (rb != null)
            rb.freezeRotation = true;

        RolBelirle();
        CacheAnimatorParameters();
    }


    private void OnEnable()
    {
        if (!isDead && !aktifDusmanlar.Contains(this))
            aktifDusmanlar.Add(this);
    }


    private void Start()
    {
        OyuncuyuBul();

        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        // Düşman doğuş sesi. Inspector'da boş bırakılabilir.
        DusmanSesiCal(dogusSesi, dogusSesSeviyesi);
    }


    private void OnDisable()
    {
        aktifDusmanlar.Remove(this);
        aktifCesetler.Remove(this);

        CoroutineleriDurdur();
    }


    private void OnDestroy()
    {
        isDead = true;

        aktifDusmanlar.Remove(this);
        aktifCesetler.Remove(this);

        CoroutineleriDurdur();
    }


    private void CoroutineleriDurdur()
    {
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

        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }
    }


    private void OyuncuyuBul()
    {
        if (player == null)
        {
            GameObject p =
                GameObject.FindGameObjectWithTag("Player");

            if (p == null)
                return;

            player = p.transform;
        }

        if (playerRb == null)
        {
            playerRb =
                player.GetComponentInParent<Rigidbody2D>() ??
                player.GetComponent<Rigidbody2D>();
        }

        if (playerCol == null)
        {
            playerCol =
                player.GetComponent<Collider2D>() ??
                player.GetComponentInChildren<Collider2D>() ??
                player.GetComponentInParent<Collider2D>();
        }
    }


    private void RolBelirle()
    {
        if (davranisRolu != DavranisRolu.Otomatik)
        {
            aktifRol = davranisRolu;
        }
        else
        {
            float toplam = Mathf.Max(
                0.01f,
                dogrudanGelOrani +
                takipEtOrani +
                arkadanDonOrani +
                cemberKapatOrani
            );

            float secim = Random.value * toplam;

            if (secim < dogrudanGelOrani)
                aktifRol = DavranisRolu.DogrudanGel;

            else if (
                secim <
                dogrudanGelOrani + takipEtOrani
            )
                aktifRol = DavranisRolu.TakipEt;

            else if (
                secim <
                dogrudanGelOrani +
                takipEtOrani +
                arkadanDonOrani
            )
                aktifRol = DavranisRolu.ArkadanDon;

            else
                aktifRol = DavranisRolu.CemberKapat;
        }


        switch (aktifRol)
        {
            case DavranisRolu.DogrudanGel:
                rolHizCarpani = 1f;
                break;

            case DavranisRolu.TakipEt:
                rolHizCarpani = 1.08f;
                break;

            case DavranisRolu.ArkadanDon:
                rolHizCarpani = 1.12f;
                break;

            case DavranisRolu.CemberKapat:
                rolHizCarpani = 1.10f;
                break;

            default:
                rolHizCarpani = 1f;
                break;
        }
    }


    private bool VahsiModdaMi()
    {
        return ofkeAktif &&
               health > 0f &&
               health <= baslangicCani * ofkeCanOrani;
    }


    private Color AktifNormalRenk()
    {
        if (sonrakiSaldiriTetikZamani > 0f)
            return saldiriUyariRengi;

        if (VahsiModdaMi())
            return ofkeSurekliRenk;

        return temelSpriteRengi;
    }


    private void DevamliDurumRenginiGuncelle()
    {
        if (sprite == null ||
            isDead ||
            flashRoutine != null)
            return;

        sprite.color = AktifNormalRenk();
    }


    private void CacheAnimatorParameters()
    {
        hasIsWalking = false;
        hasHurt = false;
        hasAttack = false;
        hasIsDead = false;

        if (anim == null ||
            anim.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (
                param.name == "IsWalking" &&
                param.type == AnimatorControllerParameterType.Bool
            )
                hasIsWalking = true;

            else if (
                param.name == "Hurt" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasHurt = true;

            else if (
                param.name == "Attack" &&
                param.type == AnimatorControllerParameterType.Trigger
            )
                hasAttack = true;

            else if (
                param.name == "isDead" &&
                param.type == AnimatorControllerParameterType.Bool
            )
                hasIsDead = true;
        }
    }


    private void GuncelleAnimatorHareket(bool yuruyor)
    {
        if (anim != null && hasIsWalking)
            anim.SetBool("IsWalking", yuruyor);
    }


    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
            return;

        if (player == null)
            OyuncuyuBul();

        DevamliDurumRenginiGuncelle();


        // Hasar sonrası geri tepme.
        if (knockbackCount > 0f)
        {
            knockbackCount -= Time.deltaTime;

            GuncelleAnimatorHareket(false);

            if (knockbackCount <= 0f)
                SetVelocity(Vector2.zero);

            return;
        }


        // Saldırı hamlesi.
        if (hamleSayaci > 0f)
        {
            HamleGuncelle();
            return;
        }


        // Saldırı sonrası geri çekilme.
        if (geriAdimSayaci > 0f)
        {
            geriAdimSayaci -= Time.deltaTime;

            SetVelocity(geriAdimYonu * geriAdimHizi);

            GuncelleAnimatorHareket(true);

            if (geriAdimSayaci <= 0f)
                SetVelocity(Vector2.zero);

            return;
        }


        // Saldırı hazırlığı.
        if (sonrakiSaldiriTetikZamani > 0f)
        {
            SetVelocity(Vector2.zero);

            GuncelleAnimatorHareket(false);

            if (Time.time >= sonrakiSaldiriTetikZamani)
            {
                sonrakiSaldiriTetikZamani = -1f;

                DevamliDurumRenginiGuncelle();

                UygulaSaldiri();
            }

            return;
        }


        if (player == null)
        {
            SetVelocity(Vector2.zero);

            GuncelleAnimatorHareket(false);

            return;
        }


        Vector2 fark =
            (Vector2)(player.position - transform.position);

        float mesafe = fark.magnitude;

        Vector2 dogrudanYon =
            mesafe > 0.0001f
            ? fark / mesafe
            : Vector2.right;


        // Saldırı menziline girildiğinde hazırlığa başla.
        if (
            mesafe <= saldiriMenzili &&
            Time.time >= lastAttackTime +
            Mathf.Max(0.1f, attackCooldown)
        )
        {
            HazirlaSaldiri(dogrudanYon);
            return;
        }


        Vector2 rolYonu =
            HesaplaRolHareketi(dogrudanYon, mesafe);

        Vector2 ayrismaYon = HesaplaAyrisma();

        Vector2 kurtarmaYon = Vector2.zero;


        if (sikismaKurtarmaAktif)
        {
            Vector2 dik = new Vector2(
                -dogrudanYon.y,
                dogrudanYon.x
            );

            kurtarmaYon =
                HesaplaSikismaKurtarma(dogrudanYon, dik);
        }


        Vector2 finalYon =
            rolYonu +
            ayrismaYon * ayrismaGucu +
            kurtarmaYon;

        finalYon = finalYon.sqrMagnitude > 0.0001f
            ? finalYon.normalized
            : dogrudanYon;


        float ofkeCarpani =
            VahsiModdaMi()
            ? ofkeHizCarpani
            : 1f;

        float saldiriSonrasiTempo =
            Time.time < lastAttackTime + 0.25f
            ? 0.72f
            : 1f;


        float currentSpeed =
            moveSpeed *
            rolHizCarpani *
            ofkeCarpani *
            saldiriSonrasiTempo;


        Vector2 hedefHiz = finalYon * currentSpeed;

        Vector2 yumusakHiz = Vector2.Lerp(
            GetCurrentVelocity(),
            hedefHiz,
            Mathf.Clamp01(hareketYumusakligi * Time.deltaTime)
        );


        SetVelocity(yumusakHiz);

        GuncelleAnimatorHareket(
            yumusakHiz.magnitude > 0.05f
        );

        FaceDirection(dogrudanYon.x);
    }


    // =========================================================
    // SALDIRI VE HAMLE SİSTEMİ
    // =========================================================

    private void HazirlaSaldiri(Vector2 yon)
    {
        lastAttackTime = Time.time;

        kilitliSaldiriYonu =
            yon.sqrMagnitude > 0.0001f
            ? yon.normalized
            : Vector2.right;


        FaceDirection(kilitliSaldiriYonu.x);


        // Saldırı hazırlık sesi.
        DusmanSesiCal(
            saldiriHazirlikSesi,
            saldiriHazirlikSesSeviyesi
        );


        if (saldiriHazirlikSuresi > 0.01f)
        {
            sonrakiSaldiriTetikZamani =
                Time.time + saldiriHazirlikSuresi;

            SetVelocity(Vector2.zero);

            GuncelleAnimatorHareket(false);

            // Saldırı öncesi kısa hazırlık esnemesi.
            TetikleEsnekTepki(
                0.94f,
                1.06f,
                0.12f
            );

            DevamliDurumRenginiGuncelle();
        }
        else
        {
            UygulaSaldiri();
        }
    }


    private void UygulaSaldiri()
    {
        if (isDead)
            return;

        if (player == null)
            OyuncuyuBul();


        if (anim != null && hasAttack)
        {
            anim.SetTrigger("Attack");
            anim.Update(0f);
        }


        // Saldırı anındaki gövde hareketi.
        TetikleEsnekTepki(
            1.16f,
            0.88f,
            0.12f
        );


        if (player == null)
            return;


        // Gerçek saldırı sesi.
        DusmanSesiCal(
            saldiriSesi,
            saldiriSesSeviyesi
        );


        // Hazırlık sırasında belirlenen yön korunur.
        hamleYonu =
            kilitliSaldiriYonu.sqrMagnitude > 0.0001f
            ? kilitliSaldiriYonu.normalized
            : Vector2.right;


        hamleHasariVerildi = false;


        // Hamle aktifse hasar sadece temas kontrolünde verilecek.
        if (
            saldiriHamleHizi > 0.1f &&
            saldiriHamleSuresi > 0.01f
        )
        {
            hamleSayaci = saldiriHamleSuresi;
            return;
        }


        // Hamlesiz saldırıda da yalnızca gerçek temas hasar verir.
        if (SaldiriTemasEttiMi())
        {
            OyuncuyaHasarVer();
            hamleHasariVerildi = true;
        }


        GeriAdimBaslat();
    }


    private void HamleGuncelle()
    {
        hamleSayaci -= Time.deltaTime;

        SetVelocity(hamleYonu * saldiriHamleHizi);

        // Saldırı animasyonu sırasında yürüyüş animasyonuna geçme.
        GuncelleAnimatorHareket(false);


        // Hamle sırasında oyuncuyla gerçek temas kontrolü.
        if (
            !hamleHasariVerildi &&
            SaldiriTemasEttiMi()
        )
        {
            OyuncuyaHasarVer();

            hamleHasariVerildi = true;
        }


        if (hamleSayaci <= 0f)
        {
            hamleSayaci = 0f;

            SetVelocity(Vector2.zero);

            GeriAdimBaslat();
        }
    }


    private bool SaldiriTemasEttiMi()
    {
        if (player == null)
            return false;


        // Öncelik Collider2D temas kontrolünde.
        if (
            col != null &&
            playerCol != null &&
            col.enabled &&
            playerCol.enabled &&
            col.gameObject.activeInHierarchy &&
            playerCol.gameObject.activeInHierarchy
        )
        {
            ColliderDistance2D temas =
                col.Distance(playerCol);

            return temas.distance <=
                   Mathf.Max(0f, saldiriEkTemasMesafesi);
        }


        // Collider bulunamazsa merkez mesafesi kullanılır.
        float mesafe = Vector2.Distance(
            transform.position,
            player.position
        );

        return mesafe <=
               Mathf.Max(0.1f, saldiriColliderYoksaMenzil);
    }


    private void GeriAdimBaslat()
    {
        if (!saldiriSonrasiGeriAdim || player == null)
            return;

        Vector2 geriFark =
            (Vector2)(transform.position - player.position);

        if (geriFark.sqrMagnitude > 0.001f)
        {
            geriAdimYonu = geriFark.normalized;
            geriAdimSayaci = geriAdimSuresi;
        }
    }


    private void OyuncuyaHasarVer()
    {
        if (player == null)
            return;

        IDamageable pDmg =
            player.GetComponentInParent<IDamageable>() ??
            player.GetComponent<IDamageable>();

        if (pDmg != null)
            pDmg.TakeDamage(damage);
    }


    // =========================================================
    // HAREKET VE SÜRÜ DAVRANIŞI
    // =========================================================

    private Vector2 GetCurrentVelocity()
    {
        if (rb == null)
            return Vector2.zero;

#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }


    private Vector2 GetPlayerVelocity()
    {
        if (playerRb == null && player != null)
        {
            playerRb =
                player.GetComponentInParent<Rigidbody2D>() ??
                player.GetComponent<Rigidbody2D>();
        }

        if (playerRb == null)
            return Vector2.zero;

#if UNITY_6000_0_OR_NEWER
        return playerRb.linearVelocity;
#else
        return playerRb.velocity;
#endif
    }


    private Vector2 HesaplaRolHareketi(
        Vector2 dogrudanYon,
        float mesafe
    )
    {
        switch (aktifRol)
        {
            case DavranisRolu.DogrudanGel:
                return dogrudanYon;


            case DavranisRolu.TakipEt:
                {
                    Vector2 oyuncuHizi = GetPlayerVelocity();

                    if (
                        oyuncuHizi.sqrMagnitude > 0.25f &&
                        mesafe > 1.2f
                    )
                    {
                        Vector2 onHedef =
                            (
                                (Vector2)player.position +
                                oyuncuHizi.normalized *
                                Mathf.Min(1.6f, mesafe * 0.25f)
                            ) -
                            (Vector2)transform.position;

                        if (onHedef.sqrMagnitude > 0.001f)
                        {
                            return Vector2.Lerp(
                                dogrudanYon,
                                onHedef.normalized,
                                0.55f
                            ).normalized;
                        }
                    }

                    return dogrudanYon;
                }


            case DavranisRolu.ArkadanDon:
                {
                    if (mesafe <= 1.65f)
                        return dogrudanYon;

                    Vector2 oyuncuHizi = GetPlayerVelocity();

                    Vector2 oyuncuBakisi =
                        oyuncuHizi.sqrMagnitude > 0.25f
                        ? -oyuncuHizi.normalized
                        : -dogrudanYon;

                    Vector2 arkaYanOffset =
                        new Vector2(
                            -oyuncuBakisi.y,
                            oyuncuBakisi.x
                        ) *
                        (donusYonu * 1.15f);

                    Vector2 arkaHedefNokta =
                        (Vector2)player.position +
                        oyuncuBakisi *
                        Mathf.Min(2.1f, mesafe * 0.45f) +
                        arkaYanOffset;

                    Vector2 arkaYon =
                        arkaHedefNokta -
                        (Vector2)transform.position;

                    if (arkaYon.sqrMagnitude < 0.001f)
                        return dogrudanYon;

                    float dolanmaAgirligi =
                        mesafe > arkadanDonmeMesafesi * 0.45f
                        ? arkadanDonmeKuvveti
                        : 0.35f;

                    return Vector2.Lerp(
                        dogrudanYon,
                        arkaYon.normalized,
                        Mathf.Clamp01(dolanmaAgirligi)
                    ).normalized;
                }


            case DavranisRolu.CemberKapat:
                {
                    mevcutCemberYaricapi = Mathf.Max(
                        1.15f,
                        mevcutCemberYaricapi -
                        cemberKapatmaHizi * Time.deltaTime
                    );

                    if (mesafe <= 1.35f)
                        return dogrudanYon;

                    Vector2 oyuncudanBize = -dogrudanYon;

                    Vector2 yorungeNoktasi =
                        (Vector2)player.position +
                        oyuncudanBize * mevcutCemberYaricapi;

                    Vector2 yorungeFark =
                        yorungeNoktasi -
                        (Vector2)transform.position;

                    Vector2 cemberYon =
                        yorungeFark.sqrMagnitude > 0.001f
                        ? yorungeFark.normalized
                        : dogrudanYon;

                    Vector2 tegetYon =
                        new Vector2(
                            -dogrudanYon.y,
                            dogrudanYon.x
                        ) *
                        donusYonu;

                    float kapanmaAgirligi = Mathf.Clamp01(
                        1f -
                        mevcutCemberYaricapi /
                        Mathf.Max(1.5f, cemberBaslangicYaricapi)
                    );

                    Vector2 hedefYon = Vector2.Lerp(
                        cemberYon + tegetYon * 0.65f,
                        dogrudanYon,
                        0.25f + kapanmaAgirligi * 0.5f
                    );

                    return hedefYon.sqrMagnitude > 0.001f
                        ? hedefYon.normalized
                        : dogrudanYon;
                }


            default:
                return dogrudanYon;
        }
    }


    private Vector2 HesaplaSikismaKurtarma(
        Vector2 hedefYon,
        Vector2 dikYon
    )
    {
        if (kurtarmaSayaci > 0f)
        {
            kurtarmaSayaci -= Time.deltaTime;

            return dikYon * kurtarmaYonuX * 0.9f +
                   hedefYon * 0.25f;
        }


        float hiz = GetCurrentVelocity().magnitude;

        if (
            hiz < sikismaEsikHizi &&
            player != null &&
            Vector2.Distance(
                transform.position,
                player.position
            ) > 1.2f
        )
        {
            sikismaSayaci += Time.deltaTime;

            if (sikismaSayaci >= sikismaSuresi)
            {
                sikismaSayaci = 0f;

                kurtarmaSayaci = kurtarmaSuresi;

                kurtarmaYonuX =
                    Random.value < 0.5f ? -1f : 1f;
            }
        }
        else
        {
            sikismaSayaci = Mathf.Max(
                0f,
                sikismaSayaci - Time.deltaTime * 2f
            );
        }

        return Vector2.zero;
    }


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
            int i = aktifDusmanlar.Count - 1;
            i >= 0;
            i--
        )
        {
            Enemy diger = aktifDusmanlar[i];

            if (diger == null)
            {
                aktifDusmanlar.RemoveAt(i);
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
                float siddet =
                    1f - mesafe / ayrismaMesafesi;

                itme +=
                    fark / mesafe *
                    (siddet * siddet * 1.45f);

                komsuSayisi++;
            }
        }


        return komsuSayisi == 0
            ? Vector2.zero
            : itme / komsuSayisi;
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
    // SQUASH / STRETCH
    // =========================================================

    private void TetikleEsnekTepki(
        float yatayCarpan,
        float dikeyCarpan,
        float sure = 0.11f
    )
    {
        if (!squashStretchAktif || isDead)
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
        float sure
    )
    {
        Vector3 hedefOlcek = new Vector3(
            temelOlcek.x * yatay,
            temelOlcek.y * dikey,
            temelOlcek.z
        );

        float yariSure = Mathf.Max(
            0.02f,
            sure * 0.45f
        );

        float t = 0f;


        while (
            t < yariSure &&
            this != null &&
            !isDead
        )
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


        while (
            t < yariSure &&
            this != null &&
            !isDead
        )
        {
            t += Time.deltaTime;

            transform.localScale = Vector3.Lerp(
                hedefOlcek,
                temelOlcek,
                Mathf.Clamp01(t / yariSure)
            );

            yield return null;
        }


        if (this != null && !isDead)
            transform.localScale = temelOlcek;

        scaleRoutine = null;
    }


    // =========================================================
    // DALGA VE STAT SİSTEMİ
    // =========================================================

    public void DalgaOlcekle(
        float canCarpani,
        float hasarCarpani,
        float hizCarpani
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


        // Hasar sesi. Çok hızlı gelen vuruşlarda ses yığılmasını önler.
        if (Time.time >= sonrakiHasarSesiZamani)
        {
            DusmanSesiCal(
                hasarSesi,
                hasarSesSeviyesi
            );

            sonrakiHasarSesiZamani =
                Time.time + Mathf.Max(0f, hasarSesiAraligi);
        }


        health -= amount;

        knockbackCount = knockbackLength;

        geriAdimSayaci = 0f;
        hamleSayaci = 0f;

        // Hasar alınırsa devam eden saldırı hazırlığı iptal edilir.
        sonrakiSaldiriTetikZamani = -1f;

        hamleHasariVerildi = false;


        if (knockbackDir.sqrMagnitude > 0.0001f)
        {
            sonDarbeYonu = knockbackDir.normalized;
        }
        else if (player != null)
        {
            Vector2 fark =
                (Vector2)(transform.position - player.position);

            if (fark.sqrMagnitude > 0.0001f)
                sonDarbeYonu = fark.normalized;
        }


        float itmeCarpani =
            5f * (1f - knockbackResistance);

        SetVelocity(sonDarbeYonu * itmeCarpani);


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


        if (anim != null && hasHurt)
        {
            anim.SetTrigger("Hurt");
            anim.Update(0f);
        }


        TetikleEsnekTepki(
            darbeEsnekligi,
            2f - darbeEsnekligi,
            0.11f
        );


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
            Die();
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
            sprite.color = AktifNormalRenk();

        flashRoutine = null;
    }


    // =========================================================
    // ÖLÜM VE CESET YÖNETİMİ
    // =========================================================

    private static void CesetSiniriniKoru(int maxSayi)
    {
        if (maxSayi <= 0)
            return;


        for (
            int i = aktifCesetler.Count - 1;
            i >= 0;
            i--
        )
        {
            if (
                aktifCesetler[i] == null ||
                aktifCesetler[i].erkenSonmeBaslatildi
            )
            {
                aktifCesetler.RemoveAt(i);
            }
        }


        while (aktifCesetler.Count > maxSayi)
        {
            Enemy enEski = aktifCesetler[0];

            aktifCesetler.RemoveAt(0);

            if (
                enEski != null &&
                !enEski.erkenSonmeBaslatildi
            )
            {
                enEski.ErkenSonmeyeGec();
            }
        }
    }


    private void ErkenSonmeyeGec()
    {
        if (
            erkenSonmeBaslatildi ||
            this == null ||
            gameObject == null
        )
            return;


        erkenSonmeBaslatildi = true;

        if (deathRoutine != null)
            StopCoroutine(deathRoutine);

        deathRoutine = StartCoroutine(
            OlumVeSonmeRoutini(
                0.45f,
                transform.localScale,
                true
            )
        );
    }


    private void Die()
    {
        if (isDead)
            return;


        isDead = true;

        // Ölüm sesi yalnızca bir kez çalınır.
        DusmanSesiCal(
            olumSesi,
            olumSesSeviyesi
        );


        gameObject.tag = "Untagged";

        aktifDusmanlar.Remove(this);

        sonrakiSaldiriTetikZamani = -1f;

        hamleSayaci = 0f;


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

        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }


        float rastgeleAci = Random.Range(
            -olumYatirAcisi,
            olumYatirAcisi
        );

        float rastgeleOlcekFarki =
            Random.Range(0.92f, 1.08f);

        Vector3 olumOlcegi =
            temelOlcek * rastgeleOlcekFarki;


        transform.rotation =
            Quaternion.Euler(0f, 0f, rastgeleAci);

        transform.localScale = olumOlcegi;


        if (sprite != null)
        {
            float tonCarpan =
                Random.Range(0.88f, 1.12f);

            sprite.color = new Color(
                Mathf.Clamp01(cesetRengi.r * tonCarpan),
                Mathf.Clamp01(cesetRengi.g * tonCarpan),
                Mathf.Clamp01(cesetRengi.b * tonCarpan),
                cesetRengi.a
            );

            sprite.sortingOrder = cesetSortingOrder;
        }


        if (!aktifCesetler.Contains(this))
            aktifCesetler.Add(this);

        CesetSiniriniKoru(maxSahnedekiCesetSayisi);


        if (KameraTakip.Instance != null)
            KameraTakip.Instance.FerahlamaTepkisi(0.14f);


        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        if (waveManager != null)
            waveManager.EnemyDied();


        if (player == null)
            OyuncuyuBul();


        if (player != null)
        {
            PlayerMovement pScript =
                player.GetComponentInParent<PlayerMovement>() ??
                player.GetComponent<PlayerMovement>();

            if (pScript != null)
            {
                int verilecekAltin = Random.Range(
                    minGold,
                    Mathf.Max(minGold, maxGold) + 1
                );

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


        if (anim != null)
        {
            if (hasIsWalking)
                anim.SetBool("IsWalking", false);

            if (hasIsDead)
                anim.SetBool("isDead", true);

            anim.Update(0f);
        }


        KanBiriktisiOlustur();

        XPOlustur();

        CanKirintisiOlustur();


        deathRoutine = StartCoroutine(
            OlumVeSonmeRoutini(
                Mathf.Max(0.15f, cesetKalmaSuresi),
                olumOlcegi,
                false
            )
        );
    }


    private IEnumerator OlumVeSonmeRoutini(
        float toplamSure,
        Vector3 baslangicOlcegi,
        bool hizliSonme
    )
    {
        if (!hizliSonme)
        {
            yield return new WaitForSeconds(0.14f);

            if (rb != null && this != null)
            {
                SetVelocity(Vector2.zero);

                rb.bodyType = RigidbodyType2D.Static;
            }
        }
        else if (rb != null && this != null)
        {
            SetVelocity(Vector2.zero);

            rb.bodyType = RigidbodyType2D.Static;
        }


        float sonmeSuresi = hizliSonme
            ? Mathf.Max(0.15f, toplamSure)
            : Mathf.Min(0.65f, toplamSure * 0.25f);


        float beklemeSuresi = hizliSonme
            ? 0f
            : Mathf.Max(
                0f,
                toplamSure - sonmeSuresi - 0.14f
            );


        if (beklemeSuresi > 0f)
        {
            if (sprite != null)
            {
                Color baslangicCeset = sprite.color;

                Color dahaKoyuCeset = new Color(
                    baslangicCeset.r * 0.72f,
                    baslangicCeset.g * 0.70f,
                    baslangicCeset.b * 0.72f,
                    baslangicCeset.a
                );


                float tKararma = 0f;


                while (
                    tKararma < beklemeSuresi &&
                    sprite != null &&
                    !erkenSonmeBaslatildi
                )
                {
                    if (Time.timeScale > 0f)
                    {
                        tKararma += Time.deltaTime;

                        sprite.color = Color.Lerp(
                            baslangicCeset,
                            dahaKoyuCeset,
                            Mathf.Clamp01(
                                tKararma / beklemeSuresi
                            )
                        );
                    }

                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(
                    beklemeSuresi
                );
            }
        }


        if (sprite != null && sonmeSuresi > 0.01f)
        {
            float t = 0f;

            Color baslangic = sprite.color;

            Vector3 hedefOlcek =
                baslangicOlcegi * olumKuculmeOrani;

            Color hedefRenk = kulEfektiIleSonme
                ? new Color(0.18f, 0.18f, 0.20f, 0f)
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


                    sprite.color = Color.Lerp(
                        baslangic,
                        hedefRenk,
                        oran
                    );


                    if (this != null)
                    {
                        transform.localScale = Vector3.Lerp(
                            baslangicOlcegi,
                            hedefOlcek,
                            oran
                        );
                    }
                }

                yield return null;
            }
        }


        aktifCesetler.Remove(this);

        deathRoutine = null;


        if (this != null && gameObject != null)
            Destroy(gameObject);
    }


    // =========================================================
    // GANİMET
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


    private void CanKirintisiOlustur()
    {
        if (
            canKirintisiPrefab == null ||
            Random.value >= canKirintisiSansi
        )
            return;


        Vector2 offset =
            Random.insideUnitCircle * xpDagilmaYaricapi;


        Instantiate(
            canKirintisiPrefab,
            transform.position +
            new Vector3(offset.x, offset.y, 0f),
            Quaternion.identity
        );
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


        Gizmos.color =
            new Color(0.65f, 0.80f, 0.95f, 0.45f);

        Gizmos.DrawWireSphere(
            transform.position,
            Mathf.Max(1.2f, saldiriMenzili)
        );
    }
}