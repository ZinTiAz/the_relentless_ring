
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DontDieForMe : MonoBehaviour
{
    public enum KlonTuru { YakinDovus, Okcu, Dash, Tank }

    [Header("Temel Ayarlar")]
    public KlonTuru klonTuru = KlonTuru.YakinDovus;
    public float temelHasar = 16f;
    public float hareketHizi = 6f;
    public float omur = 5.5f;
    public float temelPatlamaHasari = 25f;
    public float patlamaMenzili = 3.2f;
    public float saldiriAraligi = 0.8f;
    public float saldiriMenzili = 0.9f;
    [HideInInspector] public int seviye = 1;

    private float olumZamani;
    private float sonrakiVurusZamani;
    private bool saldiriyorMu;
    private bool patladi;

    private Transform hedefDusman;
    private PlayerMovement playerMovement;
    private SpriteRenderer sr;
    private Animator anim;
    private TrailRenderer trail;

    private GameObject kopyaOkPrefabi;
    private Vector3 orijinalScale = Vector3.one;

    private static Material ortakKuyrukMat;

    private readonly Color golgeRengi = new Color(0.42f, 0.78f, 1f, 0.82f);
    private readonly Color parlamaRengi = new Color(0.8f, 0.95f, 1f, 1f);

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        orijinalScale = transform.localScale;

        if (ortakKuyrukMat == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s != null)
                ortakKuyrukMat = new Material(s);
        }

        TrailKurulum();
    }

    void TrailKurulum()
    {
        trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        trail.time = 0.22f;
        trail.startWidth = 0.5f;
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
                new GradientColorKey(new Color(0.35f, 0.75f, 1f), 0f),
                new GradientColorKey(new Color(0.15f, 0.35f, 0.85f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.6f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        trail.colorGradient = grad;
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");

        if (p != null)
            playerMovement = p.GetComponent<PlayerMovement>();

        olumZamani = Time.time + Mathf.Max(0.1f, omur);

        if (sr != null)
        {
            sr.color = parlamaRengi;
            sr.sortingOrder = 7;
        }

        StartCoroutine(DogusEfekti());
    }

    float AktifHasar(float carpan = 1f)
    {
        float ham = temelHasar * carpan;

        return playerMovement != null
            ? playerMovement.HesaplaHasar(ham)
            : ham;
    }

    float AktifPatlamaHasari()
    {
        return playerMovement != null
            ? playerMovement.HesaplaHasar(temelPatlamaHasari)
            : temelPatlamaHasari;
    }

    IEnumerator DogusEfekti()
    {
        Vector3 hedefScale = orijinalScale;
        Vector3 baslangic = hedefScale * 0.3f;

        float sure = 0.22f;
        float gecen = 0f;

        while (gecen < sure)
        {
            gecen += Time.deltaTime;

            float t = Mathf.Clamp01(gecen / sure);
            float egri = 1f - Mathf.Pow(1f - t, 3f);

            transform.localScale = Vector3.Lerp(baslangic, hedefScale, egri);

            yield return null;
        }

        transform.localScale = hedefScale;

        if (sr != null)
            sr.color = golgeRengi;
    }

    public void DusmaniKopyala(GameObject orijinalDusman)
    {
        if (orijinalDusman == null)
            return;

        SpriteRenderer dusmanSr =
            orijinalDusman.GetComponentInChildren<SpriteRenderer>() ??
            orijinalDusman.GetComponent<SpriteRenderer>();

        if (dusmanSr != null && sr != null)
        {
            sr.sprite = dusmanSr.sprite;
            sr.flipX = dusmanSr.flipX;
        }

        float sx = Mathf.Abs(orijinalDusman.transform.localScale.x);
        float sy = Mathf.Abs(orijinalDusman.transform.localScale.y);

        float sz = Mathf.Approximately(orijinalDusman.transform.localScale.z, 0f)
            ? 1f
            : orijinalDusman.transform.localScale.z;

        if (sx < 0.05f) sx = 1f;
        if (sy < 0.05f) sy = 1f;

        orijinalScale = new Vector3(sx, sy, sz);
        transform.localScale = orijinalScale;

        Animator dusmanAnim =
            orijinalDusman.GetComponentInChildren<Animator>() ??
            orijinalDusman.GetComponent<Animator>();

        if (dusmanAnim != null && anim != null)
            anim.runtimeAnimatorController = dusmanAnim.runtimeAnimatorController;

        OkcuAI okcu = orijinalDusman.GetComponent<OkcuAI>();

        if (okcu != null)
        {
            klonTuru = KlonTuru.Okcu;
            kopyaOkPrefabi = okcu.okPrefab;
            hareketHizi = 3.8f;
            saldiriMenzili = 6.8f;
            saldiriAraligi = 1.3f;
            return;
        }

        DashEnemyAI dash = orijinalDusman.GetComponent<DashEnemyAI>();

        if (dash != null)
        {
            klonTuru = KlonTuru.Dash;
            hareketHizi = 4.8f;
            saldiriMenzili = 4.5f;
            saldiriAraligi = 1.45f;
            return;
        }

        TankEnemyAI tank = orijinalDusman.GetComponent<TankEnemyAI>();

        if (tank != null)
        {
            klonTuru = KlonTuru.Tank;
            hareketHizi = 2.8f;
            saldiriMenzili = 1.25f;
            saldiriAraligi = 1.05f;
            temelHasar *= 1.45f;
            return;
        }

        klonTuru = KlonTuru.YakinDovus;
        hareketHizi = 6.4f;
        saldiriMenzili = 0.9f;
        saldiriAraligi = 0.72f;
    }

    void Update()
    {
        if (patladi || Time.timeScale == 0f)
            return;

        float kalanOmur = olumZamani - Time.time;

        if (kalanOmur <= 0f)
        {
            StartCoroutine(AyrilikVaktiPatla());
            return;
        }

        GorselNabizGuncelle(kalanOmur);

        if (saldiriyorMu)
            return;

        if (hedefDusman == null ||
            !hedefDusman.gameObject.activeInHierarchy ||
            !ColliderAktifMi(hedefDusman))
        {
            HedefBul();
        }

        if (hedefDusman == null)
        {
            YurumeAnimasyonu(false);
            return;
        }

        YonCevir(hedefDusman.position.x - transform.position.x);

        float mesafe = Vector2.Distance(transform.position, hedefDusman.position);

        if (klonTuru == KlonTuru.Okcu && mesafe < 2.2f)
        {
            Vector2 kacisYonu =
                ((Vector2)transform.position - (Vector2)hedefDusman.position).normalized;

            transform.position +=
                (Vector3)(kacisYonu * hareketHizi * 0.85f * Time.deltaTime);

            YurumeAnimasyonu(true);

            if (Time.time >= sonrakiVurusZamani)
                SaldiriBaslat();

            return;
        }

        if (mesafe > saldiriMenzili)
        {
            transform.position = Vector2.MoveTowards(
                transform.position,
                hedefDusman.position,
                hareketHizi * Time.deltaTime
            );

            YurumeAnimasyonu(true);
        }
        else
        {
            YurumeAnimasyonu(false);

            if (Time.time >= sonrakiVurusZamani)
                SaldiriBaslat();
        }
    }

    void GorselNabizGuncelle(float kalanOmur)
    {
        if (sr == null || saldiriyorMu)
            return;

        if (kalanOmur <= 1.2f)
        {
            float hiz = Mathf.Lerp(12f, 32f, 1f - (kalanOmur / 1.2f));
            float t = (Mathf.Sin(Time.time * hiz) + 1f) * 0.5f;

            sr.color = Color.Lerp(golgeRengi, parlamaRengi, t);
        }
        else
        {
            float alfa = 0.74f + Mathf.Sin(Time.time * 5f) * 0.1f;

            sr.color = new Color(
                golgeRengi.r,
                golgeRengi.g,
                golgeRengi.b,
                alfa
            );
        }
    }

    void SaldiriBaslat()
    {
        float hizCarpan = playerMovement != null
            ? playerMovement.HesaplaBeklemeSuresi(saldiriAraligi, 0.25f)
            : saldiriAraligi;

        sonrakiVurusZamani = Time.time + hizCarpan;

        if (klonTuru == KlonTuru.Okcu)
            StartCoroutine(OkcuSaldirisi());
        else if (klonTuru == KlonTuru.Dash)
            StartCoroutine(DashSaldirisi());
        else
            StartCoroutine(YakinDovusSaldirisi());
    }

    IEnumerator OkcuSaldirisi()
    {
        saldiriyorMu = true;
        SaldiriAnimasyonu();

        yield return new WaitForSeconds(0.22f);

        if (hedefDusman != null &&
            hedefDusman.gameObject.activeInHierarchy &&
            kopyaOkPrefabi != null)
        {
            Vector2 fark = (Vector2)(hedefDusman.position - transform.position);

            Vector2 anaYon = fark.sqrMagnitude > 0.0001f
                ? fark.normalized
                : Vector2.right;

            if (seviye >= 2)
            {
                TekOkAt(Quaternion.Euler(0f, 0f, -7f) * anaYon);
                TekOkAt(Quaternion.Euler(0f, 0f, 7f) * anaYon);
            }
            else
            {
                TekOkAt(anaYon);
            }
        }

        yield return new WaitForSeconds(0.18f);

        saldiriyorMu = false;
    }

    void TekOkAt(Vector2 yon)
    {
        if (kopyaOkPrefabi == null)
            return;

        GameObject yeniOk = Instantiate(
            kopyaOkPrefabi,
            transform.position,
            Quaternion.identity
        );

        SpriteRenderer okSr =
            yeniOk.GetComponentInChildren<SpriteRenderer>() ??
            yeniOk.GetComponent<SpriteRenderer>();

        if (okSr != null)
            okSr.color = parlamaRengi;

        Ok okScript = yeniOk.GetComponent<Ok>();

        if (okScript != null)
        {
            okScript.Kurulum(
                yon.normalized,
                Mathf.Max(1, Mathf.RoundToInt(AktifHasar(1f))),
                true
            );
        }
    }

    IEnumerator DashSaldirisi()
    {
        saldiriyorMu = true;

        Vector2 hedefPozisyon = hedefDusman != null
            ? (Vector2)hedefDusman.position
            : (Vector2)transform.position;

        Vector2 fark = hedefPozisyon - (Vector2)transform.position;

        Vector2 dashYonu = fark.sqrMagnitude > 0.0001f
            ? fark.normalized
            : Vector2.right;

        if (sr != null)
            sr.color = new Color(0.95f, 0.45f, 0.65f, 0.95f);

        yield return new WaitForSeconds(0.28f);

        if (sr != null)
            sr.color = parlamaRengi;

        if (trail != null)
            trail.startWidth = 0.8f;

        float gecen = 0f;
        float dashSuresi = 0.24f;

        while (gecen < dashSuresi)
        {
            gecen += Time.deltaTime;

            transform.position +=
                (Vector3)(dashYonu * 12.5f * Time.deltaTime);

            yield return null;
        }

        if (trail != null)
            trail.startWidth = 0.5f;

        float dashHasari = AktifHasar(1.25f);

        Collider2D[] vurulanlar =
            Physics2D.OverlapCircleAll(transform.position, 1.25f);

        HashSet<int> vurulanDusmanlar = new HashSet<int>();

        for (int i = 0; i < vurulanlar.Length; i++)
        {
            Collider2D col = vurulanlar[i];

            if (col == null || !col.enabled || !col.CompareTag("Enemy"))
                continue;

            Transform kok = col.transform.root;

            if (!ColliderAktifMi(kok))
                continue;

            int id = kok.gameObject.GetInstanceID();

            if (!vurulanDusmanlar.Add(id))
                continue;

            HasarVer(kok, dashHasari, 3.2f);
        }

        if (sr != null)
            sr.color = golgeRengi;

        saldiriyorMu = false;
    }

    IEnumerator YakinDovusSaldirisi()
    {
        saldiriyorMu = true;
        SaldiriAnimasyonu();

        if (hedefDusman != null)
        {
            Vector2 fark =
                (Vector2)(hedefDusman.position - transform.position);

            Vector2 hamle = fark.sqrMagnitude > 0.0001f
                ? fark.normalized * 0.25f
                : Vector2.zero;

            transform.position += (Vector3)hamle;
        }

        yield return new WaitForSeconds(0.16f);

        float vurusHasari = AktifHasar(1f);

        if (klonTuru == KlonTuru.Tank)
        {
            Collider2D[] cevre =
                Physics2D.OverlapCircleAll(transform.position, 1.8f);

            HashSet<int> vurulanDusmanlar = new HashSet<int>();

            for (int i = 0; i < cevre.Length; i++)
            {
                Collider2D col = cevre[i];

                if (col == null || !col.enabled || !col.CompareTag("Enemy"))
                    continue;

                Transform kok = col.transform.root;

                if (!ColliderAktifMi(kok))
                    continue;

                int id = kok.gameObject.GetInstanceID();

                if (!vurulanDusmanlar.Add(id))
                    continue;

                HasarVer(kok, vurusHasari, 1.8f);
            }
        }
        else if (hedefDusman != null &&
                 hedefDusman.gameObject.activeInHierarchy &&
                 ColliderAktifMi(hedefDusman))
        {
            if (Vector2.Distance(transform.position, hedefDusman.position)
                <= saldiriMenzili + 0.55f)
            {
                HasarVer(hedefDusman, vurusHasari, 2.2f);
            }
        }

        yield return new WaitForSeconds(0.14f);

        saldiriyorMu = false;
    }

    void YonCevir(float xFarki)
    {
        if (Mathf.Abs(xFarki) <= 0.1f)
            return;

        if (klonTuru == KlonTuru.Okcu)
        {
            float isaret = xFarki >= 0f ? 1f : -1f;

            transform.localScale = new Vector3(
                orijinalScale.x * isaret,
                orijinalScale.y,
                orijinalScale.z
            );
        }
        else if (sr != null)
        {
            sr.flipX = xFarki < 0f;
        }
    }

    void YurumeAnimasyonu(bool yuruyor)
    {
        if (anim == null || anim.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Bool &&
                (param.name == "isWalking" || param.name == "IsMoving"))
            {
                anim.SetBool(param.name, yuruyor);
            }
        }
    }

    void SaldiriAnimasyonu()
    {
        if (anim == null || anim.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Trigger &&
                (param.name == "attack" || param.name == "Attack"))
            {
                anim.SetTrigger(param.name);
            }
        }
    }

    void HedefBul()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        if (enemies == null || enemies.Length == 0)
        {
            hedefDusman = null;
            return;
        }

        float enYuksekSkor = -Mathf.Infinity;
        Transform enIyiHedef = null;

        for (int i = 0; i < enemies.Length; i++)
        {
            GameObject e = enemies[i];

            if (e == null ||
                e == gameObject ||
                !e.activeInHierarchy ||
                !ColliderAktifMi(e.transform))
            {
                continue;
            }

            float d = Vector2.Distance(transform.position, e.transform.position);

            if (d > 11f)
                continue;

            float oncelik = 0f;

            if (e.GetComponent<FinalBossAI>() != null ||
                e.GetComponent<MiniBossAI>() != null)
            {
                oncelik = 3.5f;
            }
            else if (e.GetComponent<TankEnemyAI>() != null)
            {
                oncelik = 2f;
            }

            float skor = oncelik - d;

            if (skor > enYuksekSkor)
            {
                enYuksekSkor = skor;
                enIyiHedef = e.transform;
            }
        }

        hedefDusman = enIyiHedef;
    }

    bool ColliderAktifMi(Transform t)
    {
        if (t == null)
            return false;

        Collider2D col =
            t.GetComponentInChildren<Collider2D>() ??
            t.GetComponent<Collider2D>();

        return col != null && col.enabled;
    }

    void HasarVer(Transform dusman, float miktar, float itmeGucu)
    {
        if (dusman == null)
            return;

        Vector2 fark = (Vector2)(dusman.position - transform.position);

        Vector2 yon = fark.sqrMagnitude > 0.0001f
            ? fark.normalized
            : Vector2.right;

        IDamageable d =
            dusman.GetComponentInParent<IDamageable>() ??
            dusman.GetComponent<IDamageable>();

        if (d != null)
        {
            d.TakeDamage(miktar, yon * itmeGucu);
            return;
        }

        DashEnemyAI dash =
            dusman.GetComponentInParent<DashEnemyAI>() ??
            dusman.GetComponent<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(miktar, yon * itmeGucu);
            return;
        }

        Enemy yarasa =
            dusman.GetComponentInParent<Enemy>() ??
            dusman.GetComponent<Enemy>();

        if (yarasa != null)
        {
            yarasa.TakeDamage(miktar, yon * itmeGucu);
            return;
        }

        OkcuAI okcu =
            dusman.GetComponentInParent<OkcuAI>() ??
            dusman.GetComponent<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(miktar);
    }

    IEnumerator AyrilikVaktiPatla()
    {
        if (patladi)
            yield break;

        patladi = true;

        if (trail != null)
            trail.emitting = false;

        float patlamaHasar = AktifPatlamaHasari();

        Collider2D[] hedefler =
            Physics2D.OverlapCircleAll(transform.position, patlamaMenzili);

        HashSet<int> vurulanDusmanlar = new HashSet<int>();

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled || !col.CompareTag("Enemy"))
                continue;

            Transform kok = col.transform.root;

            if (!ColliderAktifMi(kok))
                continue;

            int id = kok.gameObject.GetInstanceID();

            if (!vurulanDusmanlar.Add(id))
                continue;

            HasarVer(kok, patlamaHasar, 4.5f);
        }

        Vector3 baslangicScale = transform.localScale;
        Vector3 bitisScale = baslangicScale * 1.75f;

        float patlamaSuresi = 0.2f;
        float gecen = 0f;

        while (gecen < patlamaSuresi)
        {
            gecen += Time.deltaTime;

            float t = Mathf.Clamp01(gecen / patlamaSuresi);

            transform.localScale = Vector3.Lerp(
                baslangicScale,
                bitisScale,
                t
            );

            if (sr != null)
            {
                sr.color = new Color(
                    0.85f,
                    0.96f,
                    1f,
                    1f - t
                );
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, patlamaMenzili);
    }
}
