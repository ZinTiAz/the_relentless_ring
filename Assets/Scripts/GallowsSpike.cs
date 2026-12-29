
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GallowsSpike : MonoBehaviour
{
    [Header("Düþüþ ve Boyut")]
    public float dususHizi = 24f;
    public float temelHasar = 45f;
    public float temelYakmaSaniyeBasiHasar = 14f;
    public float yerdeKalmaSuresi = 2.0f;

    [Header("Kýlýç Alaný Geometrisi (Haç Biçimi)")]
    public Vector2 dikeyKutuBoyutu = new Vector2(2.52f, 4.29f);
    public Vector2 yatayKutuBoyutu = new Vector2(2.21f, 0.8f);
    public Vector2 kutuOfseti = new Vector2(-0.03f, 0.23f);

    [HideInInspector] public PlayerMovement playerMovement;

    private Vector3 hedefNokta;
    private Vector3 temelScale = Vector3.one;

    private bool hedefBelirlendi;
    private bool saplandi;
    private float anlikDususHizi;

    private Animator anim;
    private SpriteRenderer sr;
    private TrailRenderer trail;

    private static Material ortakKuyrukMat;

    private readonly Color normalRenk = Color.white;
    private readonly Color darbeRengi = new Color(1f, 0.7f, 0.7f, 1f);
    private Coroutine alevNabziCoroutine;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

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

    private void TrailKurulum()
    {
        trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        trail.time = 0.16f;
        trail.startWidth = 0.55f;
        trail.endWidth = 0.05f;
        trail.numCapVertices = 2;
        trail.numCornerVertices = 2;
        trail.sortingOrder = 10;

        if (ortakKuyrukMat != null)
            trail.material = ortakKuyrukMat;

        Gradient grad = new Gradient();

        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.85f, 0.15f, 0.15f), 0f),
                new GradientColorKey(new Color(0.08f, 0.05f, 0.08f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.75f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        trail.colorGradient = grad;
        trail.emitting = true;
    }

    public void Baslat(Vector3 hedef, float vurulacakHasar, PlayerMovement pm = null)
    {
        hedefNokta = hedef;
        temelHasar = vurulacakHasar;

        if (pm != null)
            playerMovement = pm;

        anlikDususHizi = dususHizi * 0.65f;
        hedefBelirlendi = true;

        if (sr != null)
            sr.sortingOrder = 12;

        transform.localScale = new Vector3(
            temelScale.x * 0.85f,
            temelScale.y * 1.18f,
            temelScale.z
        );

        Destroy(gameObject, yerdeKalmaSuresi + 3.5f);
    }

    private float AktifHasar(float hamHasar)
    {
        return playerMovement != null
            ? playerMovement.HesaplaHasar(hamHasar)
            : hamHasar;
    }

    private void Update()
    {
        if (!hedefBelirlendi || saplandi || Time.timeScale == 0f)
            return;

        anlikDususHizi += dususHizi * 2.4f * Time.deltaTime;

        transform.position = Vector3.MoveTowards(
            transform.position,
            hedefNokta,
            anlikDususHizi * Time.deltaTime
        );

        if (Vector2.Distance(transform.position, hedefNokta) <= 0.12f)
            Saplan();
    }

    private void Saplan()
    {
        if (saplandi)
            return;

        saplandi = true;
        transform.position = hedefNokta;

        if (trail != null)
        {
            trail.emitting = false;
            trail.transform.SetParent(null);
            Destroy(trail.gameObject, Mathf.Max(0.05f, trail.time));
            trail = null;
        }

        if (anim != null)
            anim.SetTrigger("Impact");

        if (sr != null)
            sr.sortingOrder = 11;

        KilicAlaniHasarUygula(AktifHasar(temelHasar), true);

        StartCoroutine(SaplanmaVeYanmaSekansi());
    }

    private IEnumerator SaplanmaVeYanmaSekansi()
    {
        transform.localScale = new Vector3(
            temelScale.x * 1.24f,
            temelScale.y * 0.82f,
            temelScale.z
        );

        if (sr != null)
            sr.color = darbeRengi;

        yield return new WaitForSeconds(0.08f);

        transform.localScale = temelScale;

        if (sr != null)
            sr.color = normalRenk;

        float gecenSure = 0.08f;
        float yanmaSayaci = 0f;

        while (gecenSure < yerdeKalmaSuresi)
        {
            gecenSure += Time.deltaTime;
            yanmaSayaci += Time.deltaTime;

            if (yanmaSayaci >= 0.5f)
            {
                yanmaSayaci -= 0.5f;

                float yanmaTikHasari = AktifHasar(
                    temelYakmaSaniyeBasiHasar * 0.5f
                );

                KilicAlaniHasarUygula(yanmaTikHasari, false);

                if (alevNabziCoroutine != null)
                    StopCoroutine(alevNabziCoroutine);

                alevNabziCoroutine = StartCoroutine(AlevNabzi());
            }

            float kalanSure = yerdeKalmaSuresi - gecenSure;

            if (kalanSure <= 0.45f && sr != null)
            {
                float alfa = Mathf.Clamp01(kalanSure / 0.45f);

                Color c = sr.color;
                c.a = Mathf.Min(c.a, alfa);

                sr.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator AlevNabzi()
    {
        if (sr == null)
            yield break;

        Color mevcut = sr.color;

        sr.color = new Color(
            1f,
            0.75f,
            0.75f,
            mevcut.a
        );

        yield return new WaitForSeconds(0.08f);

        if (sr != null)
        {
            Color guncel = sr.color;

            sr.color = new Color(
                1f,
                1f,
                1f,
                guncel.a
            );
        }

        alevNabziCoroutine = null;
    }

    private void KilicAlaniHasarUygula(float verilecekHasar, bool ilkDarbeMi)
    {
        Vector2 merkez = (Vector2)transform.position + kutuOfseti;

        Collider2D[] dikeyHedefler = Physics2D.OverlapBoxAll(
            merkez,
            dikeyKutuBoyutu,
            0f
        );

        Collider2D[] yatayHedefler = Physics2D.OverlapBoxAll(
            merkez,
            yatayKutuBoyutu,
            0f
        );

        // Ayný düþmanýn birden fazla collider'ý tek hedef sayýlýr.
        HashSet<int> vurulanDusmanlar = new HashSet<int>();

        HasarHedefleriniIsle(
            dikeyHedefler,
            merkez,
            verilecekHasar,
            ilkDarbeMi,
            vurulanDusmanlar
        );

        HasarHedefleriniIsle(
            yatayHedefler,
            merkez,
            verilecekHasar,
            ilkDarbeMi,
            vurulanDusmanlar
        );
    }

    private void HasarHedefleriniIsle(
        Collider2D[] hedefler,
        Vector2 merkez,
        float verilecekHasar,
        bool ilkDarbeMi,
        HashSet<int> vurulanDusmanlar)
    {
        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col);

            if (dusman == null)
                continue;

            int dusmanID = dusman.GetInstanceID();

            if (!vurulanDusmanlar.Add(dusmanID))
                continue;

            Vector2 fark = merkez - (Vector2)dusman.position;

            Vector2 itmeVektoru = ilkDarbeMi
                ? (fark.sqrMagnitude > 0.0001f
                    ? fark.normalized * 1.4f
                    : Vector2.zero)
                : Vector2.down * 0.4f;

            float finalHasar = verilecekHasar;

            if (ilkDarbeMi &&
                Vector2.Distance(merkez, dusman.position) <= 1.15f)
            {
                finalHasar *= 1.4f;
            }

            HasarVer(dusman, finalHasar, itmeVektoru);
        }
    }

    private Transform DusmanKokunuBul(Collider2D col)
    {
        if (col == null)
            return null;

        Transform mevcut = col.transform;

        while (mevcut != null)
        {
            if (mevcut.CompareTag("Enemy"))
                return mevcut;

            mevcut = mevcut.parent;
        }

        return null;
    }

    private void HasarVer(Transform dusman, float miktar, Vector2 itme)
    {
        if (dusman == null)
            return;

        IDamageable damageable = dusman.GetComponentInParent<IDamageable>();

        if (damageable == null)
            damageable = dusman.GetComponent<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(miktar, itme);
            return;
        }

        DashEnemyAI dash = dusman.GetComponentInParent<DashEnemyAI>();

        if (dash == null)
            dash = dusman.GetComponent<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(miktar, itme);
            return;
        }

        Enemy enemy = dusman.GetComponentInParent<Enemy>();

        if (enemy == null)
            enemy = dusman.GetComponent<Enemy>();

        if (enemy != null)
        {
            enemy.TakeDamage(miktar, itme);
            return;
        }

        OkcuAI okcu = dusman.GetComponentInParent<OkcuAI>();

        if (okcu == null)
            okcu = dusman.GetComponent<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(miktar);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Vector2 merkez = (Vector2)transform.position + kutuOfseti;

        Gizmos.DrawWireCube(merkez, dikeyKutuBoyutu);
        Gizmos.DrawWireCube(merkez, yatayKutuBoyutu);
    }
}
