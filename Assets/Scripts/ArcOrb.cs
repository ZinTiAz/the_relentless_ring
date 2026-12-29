
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArcOrb : MonoBehaviour
{
    [Header("Orb Ayarlarý")]
    public float donmeHizi = 200f;
    public float mesafe = 2.05f;
    public float temelHasar = 12f;
    public float temelVurusAraligi = 0.45f;
    public float minVurusAraligi = 0.16f;

    [Header("Ark Deþarjý (Alan Patlamasý)")]
    public int patlamaVurusSayisi = 6;
    public float patlamaYaricapi = 1.85f;
    public float patlamaHasarCarpani = 1.5f;

    [HideInInspector] public Transform oyuncu;
    [HideInInspector] public bool uyduMu = false;

    private float aci = 0f;
    private int vurusSayaci = 0;

    private Vector3 temelScale = Vector3.one;

    private PlayerMovement playerMovement;
    private CircleCollider2D circleCol;
    private SpriteRenderer sr;
    private TrailRenderer trail;

    private readonly Dictionary<Collider2D, float> dusmanSonVurus =
        new Dictionary<Collider2D, float>();

    private readonly List<ArcOrb> uydular = new List<ArcOrb>();

    private static Material ortakEfektMat;

    private readonly Color normalRenk = Color.white;
    private readonly Color desarjRengi =
        new Color(1f, 0.35f, 0.45f, 1f);

    private float efektScaleCarpani = 1f;
    private float efektScaleSuresi = 0f;
    private float efektRenkSuresi = 0f;
    private bool desarjEfektiAktif = false;

    private Coroutine halkaRoutine;

    private void Awake()
    {
        circleCol = GetComponent<CircleCollider2D>();
        sr = GetComponent<SpriteRenderer>();

        temelScale = transform.localScale;

        if (Mathf.Approximately(temelScale.x, 0f) ||
            Mathf.Approximately(temelScale.y, 0f))
        {
            temelScale = Vector3.one;
        }

        if (Mathf.Approximately(temelScale.z, 0f))
            temelScale.z = 1f;

        transform.localScale = temelScale;

        if (ortakEfektMat == null)
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
                ortakEfektMat = new Material(shader);
        }

        TrailKurulum();
    }

    private void Start()
    {
        if (sr != null)
            sr.sortingOrder = 8;

        OyuncuyuBul();
    }

    private void OyuncuyuBul()
    {
        if (oyuncu != null && playerMovement != null)
            return;

        GameObject p = null;

        try
        {
            p = GameObject.FindGameObjectWithTag("Player");
        }
        catch (UnityException)
        {
            Debug.LogWarning("ArcOrb: Player etiketi tanýmlanmamýþ.");
            return;
        }

        if (p != null)
        {
            if (oyuncu == null)
                oyuncu = p.transform;

            playerMovement = p.GetComponent<PlayerMovement>();
        }
    }

    private void TrailKurulum()
    {
        trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        trail.time = 0.20f;
        trail.startWidth = 0.38f;
        trail.endWidth = 0.04f;
        trail.numCapVertices = 2;
        trail.numCornerVertices = 2;
        trail.sortingOrder = 7;

        if (ortakEfektMat != null)
            trail.material = ortakEfektMat;

        Gradient grad = new Gradient();

        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(
                    new Color(0.25f, 0.85f, 0.9f), 0f
                ),
                new GradientColorKey(
                    new Color(0.75f, 0.12f, 0.22f), 1f
                )
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.60f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        trail.colorGradient = grad;
    }

    private float AktifVurusAraligi()
    {
        if (playerMovement != null)
        {
            return playerMovement.HesaplaBeklemeSuresi(
                temelVurusAraligi,
                minVurusAraligi
            );
        }

        return Mathf.Max(
            minVurusAraligi,
            temelVurusAraligi
        );
    }

    private float AktifHasar(float carpan = 1f)
    {
        float hamHasar = temelHasar * carpan;

        return playerMovement != null
            ? playerMovement.HesaplaHasar(hamHasar)
            : hamHasar;
    }

    private void Update()
    {
        if (oyuncu == null)
        {
            OyuncuyuBul();

            if (oyuncu == null)
                return;
        }

        float dt = Time.deltaTime;

        aci += donmeHizi * dt;

        if (aci >= 360f)
            aci %= 360f;

        float radyan = aci * Mathf.Deg2Rad;

        Vector3 ofset = new Vector3(
            Mathf.Cos(radyan),
            Mathf.Sin(radyan),
            0f
        ) * mesafe;

        transform.position = oyuncu.position + ofset;

        if (!uyduMu && uydular.Count > 0)
        {
            int toplamKure = uydular.Count + 1;
            float aciFarki = 360f / toplamKure;

            for (int i = 0; i < uydular.Count; i++)
            {
                if (uydular[i] != null)
                {
                    uydular[i].aci =
                        (aci + aciFarki * (i + 1)) % 360f;
                }
            }
        }

        EfektleriGuncelle(dt);

        HasarKontrol();
    }

    private void EfektleriGuncelle(float dt)
    {
        float nabiz = 1f + Mathf.Sin(Time.time * 7f) * 0.05f;

        if (efektScaleSuresi > 0f)
        {
            efektScaleSuresi -= dt;

            float hedefCarpan = Mathf.Lerp(
                1.38f,
                1f,
                1f - Mathf.Clamp01(efektScaleSuresi / 0.12f)
            );

            efektScaleCarpani = hedefCarpan;
        }
        else
        {
            efektScaleCarpani = 1f;
        }

        transform.localScale =
            temelScale * nabiz * efektScaleCarpani;

        if (efektRenkSuresi > 0f)
        {
            efektRenkSuresi -= dt;

            if (sr != null)
            {
                sr.color = desarjEfektiAktif
                    ? desarjRengi
                    : new Color(0.75f, 1f, 1f, 1f);
            }
        }
        else
        {
            desarjEfektiAktif = false;

            if (sr != null)
                sr.color = normalRenk;
        }
    }

    private void HasarKontrol()
    {
        if (oyuncu == null)
            return;

        float yaricap = 0.85f;
        Vector2 merkez = transform.position;

        if (circleCol != null)
        {
            float maksScale = Mathf.Max(
                Mathf.Abs(transform.lossyScale.x),
                Mathf.Abs(transform.lossyScale.y)
            );

            yaricap = circleCol.radius * maksScale;
            merkez = circleCol.bounds.center;
        }

        float cooldown = AktifVurusAraligi();

        Collider2D[] carpanlar =
            Physics2D.OverlapCircleAll(merkez, yaricap);

        bool buKaredeVurdu = false;
        bool patlamaTetiklendi = false;

        foreach (Collider2D col in carpanlar)
        {
            if (col == null ||
                !col.enabled ||
                !col.CompareTag("Enemy"))
            {
                continue;
            }

            if (dusmanSonVurus.TryGetValue(
                col,
                out float sonZaman))
            {
                if (Time.time < sonZaman + cooldown)
                    continue;
            }

            dusmanSonVurus[col] = Time.time;

            buKaredeVurdu = true;
            vurusSayaci++;

            Vector2 merkezRef = oyuncu != null
                ? (Vector2)oyuncu.position
                : (Vector2)transform.position;

            Vector2 knockback =
                ((Vector2)col.transform.position - merkezRef)
                .normalized * 2f;

            HasarUygula(col, AktifHasar(), knockback);

            if (vurusSayaci >= Mathf.Max(1, patlamaVurusSayisi))
            {
                vurusSayaci = 0;
                patlamaTetiklendi = true;
            }
        }

        if (patlamaTetiklendi)
        {
            ArkDesarjiPatlat();
        }
        else if (buKaredeVurdu)
        {
            VurusEfekti();
        }
    }

    private void VurusEfekti()
    {
        efektRenkSuresi = 0.06f;
        desarjEfektiAktif = false;
    }

    private void ArkDesarjiPatlat()
    {
        float patlamaHasari =
            AktifHasar(patlamaHasarCarpani);

        Collider2D[] alan =
            Physics2D.OverlapCircleAll(
                transform.position,
                patlamaYaricapi
            );

        foreach (Collider2D col in alan)
        {
            if (col == null ||
                !col.enabled ||
                !col.CompareTag("Enemy"))
            {
                continue;
            }

            Vector2 itme =
                ((Vector2)col.transform.position -
                 (Vector2)transform.position).normalized * 3.8f;

            HasarUygula(col, patlamaHasari, itme);
        }

        DesarjParlamasi();

        if (halkaRoutine != null)
            StopCoroutine(halkaRoutine);

        halkaRoutine = StartCoroutine(
            DesarjSokHalkasi(transform.position)
        );
    }

    private IEnumerator DesarjSokHalkasi(Vector3 merkez)
    {
        GameObject halka =
            new GameObject("ArcOrb_DischargeRing");

        halka.transform.position = merkez;

        LineRenderer lr = halka.AddComponent<LineRenderer>();

        lr.useWorldSpace = false;
        lr.loop = true;

        int segment = 20;
        lr.positionCount = segment;
        lr.sortingOrder = 9;

        if (ortakEfektMat != null)
            lr.material = ortakEfektMat;

        for (int i = 0; i < segment; i++)
        {
            float a = (i / (float)segment) * Mathf.PI * 2f;

            lr.SetPosition(
                i,
                new Vector3(
                    Mathf.Cos(a),
                    Mathf.Sin(a),
                    0f
                )
            );
        }

        halka.transform.localScale =
            new Vector3(0.25f, 0.25f, 1f);

        float sure = 0.18f;
        float gecen = 0f;

        while (gecen < sure)
        {
            if (halka == null)
                yield break;

            gecen += Time.deltaTime;

            float t = Mathf.Clamp01(gecen / sure);

            float r = Mathf.Lerp(
                0.25f,
                patlamaYaricapi,
                1f - Mathf.Pow(1f - t, 3f)
            );

            halka.transform.localScale =
                new Vector3(r, r, 1f);

            float kalinlik = Mathf.Lerp(
                0.14f,
                0.01f,
                t
            );

            lr.startWidth = kalinlik;
            lr.endWidth = kalinlik;

            Color c = Color.Lerp(
                new Color(0.35f, 0.9f, 1f),
                desarjRengi,
                t
            );

            c.a = 1f - t;

            lr.startColor = c;
            lr.endColor = c;

            yield return null;
        }

        if (halka != null)
            Destroy(halka);

        halkaRoutine = null;
    }

    private void DesarjParlamasi()
    {
        efektScaleSuresi = 0.12f;
        efektRenkSuresi = 0.12f;
        desarjEfektiAktif = true;
    }

    private void HasarUygula(
        Collider2D col,
        float miktar,
        Vector2 itme)
    {
        if (col == null)
            return;

        IDamageable damageable =
            col.GetComponentInParent<IDamageable>();

        if (damageable == null)
            damageable = col.GetComponent<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(miktar, itme);
            return;
        }

        Enemy enemy =
            col.GetComponentInParent<Enemy>();

        if (enemy == null)
            enemy = col.GetComponent<Enemy>();

        if (enemy != null)
        {
            enemy.TakeDamage(miktar, itme);
            return;
        }

        DashEnemyAI dash =
            col.GetComponentInParent<DashEnemyAI>();

        if (dash == null)
            dash = col.GetComponent<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(miktar, itme);
            return;
        }

        OkcuAI okcu =
            col.GetComponentInParent<OkcuAI>();

        if (okcu == null)
            okcu = col.GetComponent<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(miktar);
    }

    public void SeviyeGuncelle(int seviye)
    {
        OyuncuyuBul();

        int hedefUyduSayisi = 0;

        if (seviye <= 1)
        {
            temelHasar = 12f;
            donmeHizi = 200f;
            mesafe = 2.05f;
            temelVurusAraligi = 0.45f;
            patlamaVurusSayisi = 6;
            patlamaYaricapi = 1.85f;

            hedefUyduSayisi = 0;
        }
        else if (seviye == 2)
        {
            temelHasar = 18f;
            donmeHizi = 230f;
            mesafe = 2.20f;
            temelVurusAraligi = 0.42f;
            patlamaVurusSayisi = 5;
            patlamaYaricapi = 2.05f;

            hedefUyduSayisi = 1;
        }
        else
        {
            temelHasar = 25f;
            donmeHizi = 260f;
            mesafe = 2.35f;
            temelVurusAraligi = 0.40f;
            patlamaVurusSayisi = 5;
            patlamaYaricapi = 2.25f;

            hedefUyduSayisi = 2;
        }

        if (uyduMu)
            return;

        // Gereðinden fazla uydu varsa kaldýr.
        while (uydular.Count > hedefUyduSayisi)
        {
            int sonIndex = uydular.Count - 1;
            ArcOrb uydu = uydular[sonIndex];

            uydular.RemoveAt(sonIndex);

            if (uydu != null)
                Destroy(uydu.gameObject);
        }

        // Eksik uydu varsa oluþtur.
        while (uydular.Count < hedefUyduSayisi)
        {
            GameObject kopya = Instantiate(
                gameObject,
                transform.position,
                Quaternion.identity
            );

            ArcOrb uyduScript =
                kopya.GetComponent<ArcOrb>();

            if (uyduScript != null)
            {
                uyduScript.uydular.Clear();
                uyduScript.uyduMu = true;
                uyduScript.oyuncu = oyuncu;
                uyduScript.playerMovement = playerMovement;

                uydular.Add(uyduScript);
            }
            else
            {
                Destroy(kopya);
                break;
            }
        }

        foreach (ArcOrb uydu in uydular)
        {
            if (uydu == null)
                continue;

            uydu.temelHasar = temelHasar;
            uydu.donmeHizi = donmeHizi;
            uydu.mesafe = mesafe;
            uydu.temelVurusAraligi = temelVurusAraligi;
            uydu.minVurusAraligi = minVurusAraligi;
            uydu.patlamaVurusSayisi = patlamaVurusSayisi;
            uydu.patlamaYaricapi = patlamaYaricapi;
            uydu.patlamaHasarCarpani = patlamaHasarCarpani;
        }
    }

    private void OnDestroy()
    {
        if (!uyduMu)
        {
            foreach (ArcOrb uydu in uydular)
            {
                if (uydu != null)
                    Destroy(uydu.gameObject);
            }

            uydular.Clear();
        }

        if (halkaRoutine != null)
            StopCoroutine(halkaRoutine);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            patlamaYaricapi
        );
    }
}
