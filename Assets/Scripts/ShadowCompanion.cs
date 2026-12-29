
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShadowCompanion : MonoBehaviour
{
    [Header("Temel Ayarlar")]
    public float temelHasar = 15f;
    public float hareketHizi = 8.0f;
    public float saldiriSonrasiDuraksama = 0.32f;
    public float oyuncuAramaMenzili = 8.0f;
    public float yoldasAramaMenzili = 6.0f;
    public float tasmaMenzili = 11.5f;
    public float vurmaMesafesi = 1.15f;
    public float hasarGecikmesi = 0.22f;

    [Header("Gölge Atýlmasý (Shadow Dash)")]
    public float atilmaHizi = 18.5f;
    public float temelAtilmaBeklemeSuresi = 1.6f;
    public float minAtilmaBeklemeSuresi = 0.55f;

    [Header("Takip Ayarlarý (Sadece Düþman Yokken)")]
    public Vector2 korumaOfseti = new Vector2(1.15f, 0.25f);
    public float donusYumusatma = 0.30f;

    [Header("Seviye")]
    public int seviye = 1;

    [HideInInspector] public Transform oyuncu;

    private PlayerMovement playerMovement;
    private Transform hedef;

    private float duraksamaBitisZamani = 0f;
    private float sonAtilmaZamani = -10f;
    private bool saldiriyorMu = false;
    private bool atiliyorMu = false;
    private bool kosuyorMu = false;

    private Vector2 mevcutHizRef = Vector2.zero;
    private float sonYonDegisimZamani = 0f;
    private Vector3 temelScale = Vector3.one;

    private SpriteRenderer sr;
    private SpriteRenderer oyuncuSr;
    private Animator anim;
    private TrailRenderer trail;

    private static Material ortakKuyrukMat;

    private readonly Color normalGolgeRengi = new Color(1f, 1f, 1f, 0.88f);
    private readonly Color saldiriParlamaRengi = new Color(1f, 0.55f, 0.55f, 1f);

    private readonly HashSet<int> vurulanDusmanlar = new HashSet<int>();

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        temelScale = transform.localScale;

        if (Mathf.Approximately(temelScale.x, 0f) ||
            Mathf.Approximately(temelScale.y, 0f))
        {
            temelScale = Vector3.one;
        }

        if (Mathf.Approximately(temelScale.z, 0f))
            temelScale.z = 1f;

        if (ortakKuyrukMat == null)
        {
            Shader s = Shader.Find("Sprites/Default");

            if (s != null)
                ortakKuyrukMat = new Material(s);
        }

        TrailKurulum();
    }

    void Start()
    {
        OyuncuyuBul();

        if (sr != null)
        {
            sr.color = normalGolgeRengi;
            sr.sortingOrder = 7;
        }
    }

    void TrailKurulum()
    {
        trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        trail.time = 0.18f;
        trail.startWidth = 0.55f;
        trail.endWidth = 0.05f;
        trail.numCapVertices = 2;
        trail.numCornerVertices = 2;
        trail.sortingOrder = 6;

        if (ortakKuyrukMat != null)
            trail.material = ortakKuyrukMat;

        Gradient grad = new Gradient();

        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.55f, 0.08f, 0.12f), 0f),
                new GradientColorKey(new Color(0.05f, 0.05f, 0.08f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.65f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        trail.colorGradient = grad;
        trail.emitting = false;
    }

    void OyuncuyuBul()
    {
        if (oyuncu == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null)
                oyuncu = p.transform;
        }

        if (oyuncu != null)
        {
            if (oyuncuSr == null)
            {
                oyuncuSr = oyuncu.GetComponentInChildren<SpriteRenderer>();

                if (oyuncuSr == null)
                    oyuncuSr = oyuncu.GetComponent<SpriteRenderer>();
            }

            if (playerMovement == null)
                playerMovement = oyuncu.GetComponent<PlayerMovement>();
        }
    }

    float AktifHasar(float carpan = 1f)
    {
        float ham = temelHasar * carpan;

        return playerMovement != null
            ? playerMovement.HesaplaHasar(ham)
            : ham;
    }

    float AktifAtilmaBeklemeSuresi()
    {
        return playerMovement != null
            ? playerMovement.HesaplaBeklemeSuresi(
                temelAtilmaBeklemeSuresi,
                minAtilmaBeklemeSuresi)
            : Mathf.Max(minAtilmaBeklemeSuresi, temelAtilmaBeklemeSuresi);
    }

    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (oyuncu == null || playerMovement == null)
        {
            OyuncuyuBul();

            if (oyuncu == null)
                return;
        }

        if (saldiriyorMu || atiliyorMu)
            return;

        if (Time.time < duraksamaBitisZamani)
        {
            mevcutHizRef = Vector2.zero;
            AnimasyonDurumuAyarla(false);
            return;
        }

        float oyuncuyaMesafe =
            Vector2.Distance(transform.position, oyuncu.position);

        if (oyuncuyaMesafe > tasmaMenzili * 1.25f)
        {
            hedef = null;
            GolgeIsinlanmasi();
            return;
        }

        if (oyuncuyaMesafe > tasmaMenzili)
            hedef = null;

        if (hedef != null)
        {
            bool hedefCanli =
                hedef.gameObject.activeInHierarchy &&
                DusmaninAktifCollideriVarMi(hedef);

            if (!hedefCanli ||
                Vector2.Distance(oyuncu.position, hedef.position) > tasmaMenzili)
            {
                hedef = null;
            }
        }

        if (hedef == null && oyuncuyaMesafe <= tasmaMenzili)
            EnUygunHedefiBul();

        if (hedef != null)
        {
            mevcutHizRef = Vector2.zero;

            float hedefeMesafe =
                Vector2.Distance(transform.position, hedef.position);

            if (hedefeMesafe > 2.2f &&
                hedefeMesafe <= 5.2f &&
                Time.time >= sonAtilmaZamani + AktifAtilmaBeklemeSuresi())
            {
                StartCoroutine(GolgeAtilmasi(hedef));
                return;
            }

            if (hedefeMesafe > vurmaMesafesi)
            {
                transform.position = Vector2.MoveTowards(
                    transform.position,
                    hedef.position,
                    hareketHizi * Time.deltaTime);

                YonCevir(hedef.position.x - transform.position.x);
                AnimasyonDurumuAyarla(true);
            }
            else
            {
                StartCoroutine(SaldiriSekansi(hedef));
            }
        }
    }

    void LateUpdate()
    {
        if (Time.timeScale == 0f ||
            oyuncu == null ||
            saldiriyorMu ||
            atiliyorMu ||
            Time.time < duraksamaBitisZamani)
        {
            return;
        }

        if (hedef == null)
            KorumaKonumunaSuzul();
    }

    void GolgeIsinlanmasi()
    {
        float arkaYon =
            (oyuncuSr != null && oyuncuSr.flipX) ? 1f : -1f;

        transform.position =
            (Vector2)oyuncu.position +
            new Vector2(korumaOfseti.x * arkaYon, korumaOfseti.y);

        mevcutHizRef = Vector2.zero;

        StartCoroutine(IsinlanmaEfekti());
    }

    IEnumerator IsinlanmaEfekti()
    {
        if (sr == null)
            yield break;

        sr.color = new Color(0.6f, 0.2f, 0.25f, 0.35f);

        yield return new WaitForSeconds(0.15f);

        if (sr != null && !saldiriyorMu && !atiliyorMu)
            sr.color = normalGolgeRengi;
    }

    IEnumerator GolgeAtilmasi(Transform atilacakHedef)
    {
        if (atilacakHedef == null)
            yield break;

        atiliyorMu = true;
        sonAtilmaZamani = Time.time;

        if (trail != null)
            trail.emitting = true;

        if (sr != null)
            sr.color = new Color(0.85f, 0.65f, 0.7f, 0.75f);

        float maxAtilmaSuresi = 0.28f;
        float gecen = 0f;

        while (gecen < maxAtilmaSuresi &&
               atilacakHedef != null &&
               atilacakHedef.gameObject.activeInHierarchy)
        {
            gecen += Time.deltaTime;

            float kalan =
                Vector2.Distance(transform.position, atilacakHedef.position);

            if (kalan <= vurmaMesafesi * 0.9f)
                break;

            transform.position = Vector2.MoveTowards(
                transform.position,
                atilacakHedef.position,
                atilmaHizi * Time.deltaTime);

            YonCevir(atilacakHedef.position.x - transform.position.x, true);
            AnimasyonDurumuAyarla(true);

            yield return null;
        }

        if (trail != null)
            trail.emitting = false;

        if (sr != null)
            sr.color = normalGolgeRengi;

        atiliyorMu = false;

        if (atilacakHedef != null &&
            atilacakHedef.gameObject.activeInHierarchy &&
            Vector2.Distance(transform.position, atilacakHedef.position)
                <= vurmaMesafesi + 0.4f)
        {
            StartCoroutine(SaldiriSekansi(atilacakHedef));
        }
    }

    void KorumaKonumunaSuzul()
    {
        float arkaYon = -1f;

        if (oyuncuSr != null && oyuncuSr.flipX)
            arkaYon = 1f;
        else if (oyuncu.localScale.x < 0f)
            arkaYon = 1f;

        float suzulmeY = Mathf.Sin(Time.time * 3.5f) * 0.12f;

        Vector2 hedefKonum =
            (Vector2)oyuncu.position +
            new Vector2(
                korumaOfseti.x * arkaYon,
                korumaOfseti.y + suzulmeY);

        float kalanMesafe =
            Vector2.Distance(transform.position, hedefKonum);

        float maxDonusHizi =
            kalanMesafe > tasmaMenzili * 0.75f
                ? hareketHizi * 1.25f
                : hareketHizi * 0.8f;

        transform.position = Vector2.SmoothDamp(
            transform.position,
            hedefKonum,
            ref mevcutHizRef,
            donusYumusatma,
            maxDonusHizi);

        if (kalanMesafe > 0.35f)
            kosuyorMu = true;
        else if (kalanMesafe <= 0.15f)
            kosuyorMu = false;

        AnimasyonDurumuAyarla(kosuyorMu);

        if (kosuyorMu)
            YonCevir(hedefKonum.x - transform.position.x);
        else if (oyuncuSr != null && sr != null)
            sr.flipX = oyuncuSr.flipX;
    }

    void AnimasyonDurumuAyarla(bool kosuyor)
    {
        if (anim != null)
            anim.SetBool("IsMoving", kosuyor);
    }

    IEnumerator SaldiriSekansi(Transform saldirilanHedef)
    {
        if (saldirilanHedef == null)
            yield break;

        saldiriyorMu = true;
        kosuyorMu = false;
        mevcutHizRef = Vector2.zero;

        AnimasyonDurumuAyarla(false);

        float bakisYonu = (sr != null && sr.flipX) ? -1f : 1f;

        if (saldirilanHedef != null)
        {
            float farkX =
                saldirilanHedef.position.x - transform.position.x;

            YonCevir(farkX, true);

            if (Mathf.Abs(farkX) > 0.05f)
                bakisYonu = farkX < 0f ? -1f : 1f;
        }

        if (anim != null)
            anim.SetTrigger("Attack");

        yield return new WaitForSeconds(hasarGecikmesi);

        if (sr != null)
            sr.color = saldiriParlamaRengi;

        transform.localScale = new Vector3(
            temelScale.x * 1.12f,
            temelScale.y * 0.94f,
            temelScale.z);

        PenceBicmesiUygula(bakisYonu, saldirilanHedef);

        yield return new WaitForSeconds(0.10f);

        if (sr != null)
            sr.color = normalGolgeRengi;

        transform.localScale = temelScale;

        yield return new WaitForSeconds(0.10f);

        duraksamaBitisZamani = Time.time + saldiriSonrasiDuraksama;
        hedef = null;
        saldiriyorMu = false;
    }

    void PenceBicmesiUygula(float bakisYonu, Transform anaHedef)
    {
        float vurusHasari = AktifHasar(1f);

        Vector2 penceMerkezi =
            (Vector2)transform.position +
            new Vector2(bakisYonu * 0.85f, 0f);

        Collider2D[] vurulanlar =
            Physics2D.OverlapCircleAll(penceMerkezi, 1.15f);

        bool anaHedefVuruldu = false;

        vurulanDusmanlar.Clear();

        for (int i = 0; i < vurulanlar.Length; i++)
        {
            Collider2D col = vurulanlar[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col.transform);

            if (dusman == null)
                continue;

            int dusmanID = dusman.gameObject.GetInstanceID();

            if (!vurulanDusmanlar.Add(dusmanID))
                continue;

            if (anaHedef != null &&
                (dusman == anaHedef || dusman.IsChildOf(anaHedef)))
            {
                anaHedefVuruldu = true;
            }

            Vector2 itme =
                new Vector2(bakisYonu, 0.15f).normalized * 2.4f;

            HasariUygula(dusman, vurusHasari, itme);
        }

        if (!anaHedefVuruldu &&
            anaHedef != null &&
            anaHedef.gameObject.activeInHierarchy)
        {
            if (Vector2.Distance(transform.position, anaHedef.position)
                <= vurmaMesafesi + 0.85f)
            {
                int anaHedefID = anaHedef.gameObject.GetInstanceID();

                if (vurulanDusmanlar.Add(anaHedefID))
                {
                    Vector2 itme =
                        new Vector2(bakisYonu, 0.15f).normalized * 2.4f;

                    HasariUygula(anaHedef, vurusHasari, itme);
                }
            }
        }
    }

    void YonCevir(float xFarki, bool zorla = false)
    {
        if (sr == null || Mathf.Abs(xFarki) < 0.15f)
            return;

        if (!zorla && Time.time - sonYonDegisimZamani < 0.14f)
            return;

        bool yeniFlip = xFarki < 0f;

        if (sr.flipX != yeniFlip)
        {
            sr.flipX = yeniFlip;
            sonYonDegisimZamani = Time.time;
        }
    }

    void EnUygunHedefiBul()
    {
        Transform enIyiHedef = null;
        float enYuksekSkor = -Mathf.Infinity;

        Collider2D[] cevre =
            Physics2D.OverlapCircleAll(oyuncu.position, tasmaMenzili);

        HashSet<int> kontrolEdilenler = new HashSet<int>();

        for (int i = 0; i < cevre.Length; i++)
        {
            Collider2D col = cevre[i];

            if (col == null ||
                !col.enabled ||
                !col.gameObject.activeInHierarchy)
            {
                continue;
            }

            Transform dusman = DusmanKokunuBul(col.transform);

            if (dusman == null)
                continue;

            int dusmanID = dusman.gameObject.GetInstanceID();

            if (!kontrolEdilenler.Add(dusmanID))
                continue;

            float oyuncuyaUzaklik =
                Vector2.Distance(oyuncu.position, dusman.position);

            float mesafe =
                Vector2.Distance(transform.position, dusman.position);

            if (mesafe > yoldasAramaMenzili &&
                oyuncuyaUzaklik > oyuncuAramaMenzili)
            {
                continue;
            }

            float oncelikBonusu = 0f;

            if (dusman.GetComponentInChildren<FinalBossAI>() != null ||
                dusman.GetComponentInChildren<MiniBossAI>() != null)
            {
                oncelikBonusu = 3.5f;
            }
            else if (dusman.GetComponentInChildren<TankEnemyAI>() != null)
            {
                oncelikBonusu = 2.0f;
            }

            float skor = oncelikBonusu - mesafe;

            if (skor > enYuksekSkor)
            {
                enYuksekSkor = skor;
                enIyiHedef = dusman;
            }
        }

        hedef = enIyiHedef;
    }

    Transform DusmanKokunuBul(Transform baslangic)
    {
        if (baslangic == null)
            return null;

        Transform mevcut = baslangic;

        while (mevcut != null)
        {
            if (mevcut.CompareTag("Enemy"))
                return mevcut;

            mevcut = mevcut.parent;
        }

        return null;
    }

    bool DusmaninAktifCollideriVarMi(Transform dusman)
    {
        if (dusman == null)
            return false;

        Collider2D[] colliders =
            dusman.GetComponentsInChildren<Collider2D>();

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null &&
                colliders[i].enabled &&
                colliders[i].gameObject.activeInHierarchy)
            {
                return true;
            }
        }

        return false;
    }

    void HasariUygula(Transform dusmanTransform, float miktar, Vector2 itme)
    {
        if (dusmanTransform == null)
            return;

        IDamageable damageable =
            dusmanTransform.GetComponentInParent<IDamageable>() ??
            dusmanTransform.GetComponent<IDamageable>() ??
            dusmanTransform.GetComponentInChildren<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(miktar, itme);
            return;
        }

        DashEnemyAI dash =
            dusmanTransform.GetComponentInParent<DashEnemyAI>() ??
            dusmanTransform.GetComponent<DashEnemyAI>() ??
            dusmanTransform.GetComponentInChildren<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(miktar, itme);
            return;
        }

        Enemy yarasa =
            dusmanTransform.GetComponentInParent<Enemy>() ??
            dusmanTransform.GetComponent<Enemy>() ??
            dusmanTransform.GetComponentInChildren<Enemy>();

        if (yarasa != null)
        {
            yarasa.TakeDamage(miktar, itme);
            return;
        }

        OkcuAI okcu =
            dusmanTransform.GetComponentInParent<OkcuAI>() ??
            dusmanTransform.GetComponent<OkcuAI>() ??
            dusmanTransform.GetComponentInChildren<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(miktar);
    }

    public void SeviyeGuncelle(int yeniSeviye)
    {
        seviye = Mathf.Max(1, yeniSeviye);

        if (seviye == 1)
        {
            temelHasar = 15f;
            hareketHizi = 8.0f;
            saldiriSonrasiDuraksama = 0.32f;
            temelAtilmaBeklemeSuresi = 1.6f;
        }
        else if (seviye == 2)
        {
            temelHasar = 24f;
            hareketHizi = 9.5f;
            saldiriSonrasiDuraksama = 0.22f;
            temelAtilmaBeklemeSuresi = 1.25f;
        }
        else
        {
            temelHasar = 36f;
            hareketHizi = 11.0f;
            saldiriSonrasiDuraksama = 0.16f;
            temelAtilmaBeklemeSuresi = 0.95f;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (oyuncu != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(oyuncu.position, oyuncuAramaMenzili);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(oyuncu.position, tasmaMenzili);
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, yoldasAramaMenzili);
    }
}
