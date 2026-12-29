
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShroudPool : MonoBehaviour
{
    [Header("Temel Parametreler")]
    public float omurSuresi = 2.8f;
    public float hasarAraligi = 0.5f;
    public float temelTikBasiHasar = 6f;
    public float yaricap = 2.1f;
    public float merkezeCekimGucu = 0.9f;

    [Header("Yavaþlatma Oraný")]
    [Range(0.1f, 0.9f)]
    public float yavaslatmaOrani = 0.65f;

    [HideInInspector] public PlayerMovement playerMovement;

    private float timer;
    private float gecenSure;
    private float hasarSayaci;
    private bool sonPatlamaYapildi;

    private Vector3 hedefScale = Vector3.one;
    private SpriteRenderer sr;

    private readonly Dictionary<Enemy, float> yavaslayanYarasalar = new Dictionary<Enemy, float>();
    private readonly Dictionary<DashEnemyAI, float> yavaslayanDashler = new Dictionary<DashEnemyAI, float>();
    private readonly Dictionary<TankEnemyAI, float> yavaslayanTanklar = new Dictionary<TankEnemyAI, float>();
    private readonly Dictionary<OkcuAI, float> yavaslayanOkcular = new Dictionary<OkcuAI, float>();
    private readonly Dictionary<MiniBossAI, float> yavaslayanMiniBosslar = new Dictionary<MiniBossAI, float>();
    private readonly Dictionary<FinalBossAI, float> yavaslayanFinalBosslar = new Dictionary<FinalBossAI, float>();
    private readonly Dictionary<SpriteRenderer, Color> orijinalRenkler = new Dictionary<SpriteRenderer, Color>();

    private readonly HashSet<int> buTikVurulanlar = new HashSet<int>();

    private readonly Color lanetRengi = new Color(0.68f, 0.62f, 0.85f, 1f);

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    float AktifHasar(float hamHasar)
    {
        return playerMovement != null
            ? playerMovement.HesaplaHasar(hamHasar)
            : hamHasar;
    }

    public void SeviyeGuncelle(int seviye, PlayerMovement pm = null)
    {
        if (pm != null)
            playerMovement = pm;

        if (seviye <= 1)
        {
            temelTikBasiHasar = 6f;
            yaricap = 2.1f;
            omurSuresi = 2.8f;
            yavaslatmaOrani = 0.65f;
            merkezeCekimGucu = 0.9f;
        }
        else if (seviye == 2)
        {
            temelTikBasiHasar = 10f;
            yaricap = 2.4f;
            omurSuresi = 3.1f;
            yavaslatmaOrani = 0.55f;
            merkezeCekimGucu = 1.2f;
        }
        else
        {
            temelTikBasiHasar = 14f;
            yaricap = 2.7f;
            omurSuresi = 3.4f;
            yavaslatmaOrani = 0.48f;
            merkezeCekimGucu = 1.5f;
        }

        timer = omurSuresi;
        OlcekAyarla();
    }

    void Start()
    {
        if (playerMovement == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null)
                playerMovement = p.GetComponent<PlayerMovement>();
        }

        transform.position = new Vector3(
            transform.position.x,
            transform.position.y,
            0f);

        if (timer <= 0f)
            timer = omurSuresi;

        hasarSayaci = 0.15f;

        if (sr != null)
            sr.sortingOrder = 3;

        OlcekAyarla();
        transform.localScale = hedefScale * 0.25f;
    }

    void OlcekAyarla()
    {
        float bazOlcek = (yaricap / 2.9f) * 5f;
        hedefScale = new Vector3(bazOlcek, bazOlcek, 1f);
    }

    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        gecenSure += Time.deltaTime;
        timer -= Time.deltaTime;
        hasarSayaci -= Time.deltaTime;

        GorselAnimasyonGuncelle();
        AlandanCikanlariTemizle();

        if (hasarSayaci <= 0f)
        {
            EtkiyiUygula(
                AktifHasar(temelTikBasiHasar),
                merkezeCekimGucu);

            hasarSayaci = Mathf.Max(0.05f, hasarAraligi);

            StartCoroutine(RuhNabzi());
        }

        if (timer <= 0f && !sonPatlamaYapildi)
        {
            sonPatlamaYapildi = true;

            SonRuhCigligi();
            HizlariGeriYukle();

            Destroy(gameObject);
        }
    }

    void GorselAnimasyonGuncelle()
    {
        if (gecenSure < 0.25f)
        {
            float t = gecenSure / 0.25f;
            float yumusak = 1f - Mathf.Pow(1f - t, 3f);

            transform.localScale = Vector3.Lerp(
                hedefScale * 0.25f,
                hedefScale,
                yumusak);
        }
        else
        {
            float dalga = 1f + Mathf.Sin(gecenSure * 5.5f) * 0.04f;
            transform.localScale = hedefScale * dalga;
        }

        if (sr != null)
        {
            float alfa = timer > 0.45f
                ? 0.88f
                : Mathf.Clamp01(timer / 0.45f) * 0.88f;

            Color c = sr.color;
            sr.color = new Color(c.r, c.g, c.b, alfa);
        }
    }

    IEnumerator RuhNabzi()
    {
        if (sr == null)
            yield break;

        Color oncekiRenk = sr.color;

        sr.color = new Color(
            0.85f,
            0.78f,
            1f,
            oncekiRenk.a);

        yield return new WaitForSeconds(0.08f);

        if (sr != null)
        {
            Color guncel = sr.color;

            sr.color = new Color(
                1f,
                1f,
                1f,
                guncel.a);
        }
    }

    Transform DusmanKokunuBul(Transform baslangic)
    {
        Transform mevcut = baslangic;

        while (mevcut != null)
        {
            if (mevcut.CompareTag("Enemy"))
                return mevcut;

            mevcut = mevcut.parent;
        }

        return null;
    }

    void EtkiyiUygula(float verilecekHasar, float cekimGucu)
    {
        Collider2D[] hedefler =
            Physics2D.OverlapCircleAll(transform.position, yaricap);

        buTikVurulanlar.Clear();

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col.transform);

            if (dusman == null)
                continue;

            int dusmanID = dusman.gameObject.GetInstanceID();

            if (!buTikVurulanlar.Add(dusmanID))
                continue;

            Vector2 fark =
                (Vector2)transform.position - (Vector2)dusman.position;

            Vector2 cekimVektoru =
                fark.sqrMagnitude > 0.0001f
                    ? fark.normalized * cekimGucu
                    : Vector2.zero;

            HasarVer(dusman, verilecekHasar, cekimVektoru);
            Yavaslat(dusman);
        }
    }

    void SonRuhCigligi()
    {
        float patlamaHasari = AktifHasar(temelTikBasiHasar * 2f);

        Collider2D[] hedefler =
            Physics2D.OverlapCircleAll(
                transform.position,
                yaricap * 1.15f);

        buTikVurulanlar.Clear();

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col.transform);

            if (dusman == null)
                continue;

            int dusmanID = dusman.gameObject.GetInstanceID();

            if (!buTikVurulanlar.Add(dusmanID))
                continue;

            Vector2 fark =
                (Vector2)dusman.position - (Vector2)transform.position;

            Vector2 savurma =
                fark.sqrMagnitude > 0.0001f
                    ? fark.normalized * 3.5f
                    : Vector2.up * 3.5f;

            HasarVer(dusman, patlamaHasari, savurma);
        }
    }

    void HasarVer(Transform dusman, float miktar, Vector2 itme)
    {
        if (dusman == null)
            return;

        IDamageable damageable =
            dusman.GetComponentInParent<IDamageable>() ??
            dusman.GetComponent<IDamageable>() ??
            dusman.GetComponentInChildren<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(miktar, itme);
            return;
        }

        DashEnemyAI dash =
            dusman.GetComponentInParent<DashEnemyAI>() ??
            dusman.GetComponent<DashEnemyAI>() ??
            dusman.GetComponentInChildren<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(miktar, itme);
            return;
        }

        Enemy yarasa =
            dusman.GetComponentInParent<Enemy>() ??
            dusman.GetComponent<Enemy>() ??
            dusman.GetComponentInChildren<Enemy>();

        if (yarasa != null)
        {
            yarasa.TakeDamage(miktar, itme);
            return;
        }

        OkcuAI okcu =
            dusman.GetComponentInParent<OkcuAI>() ??
            dusman.GetComponent<OkcuAI>() ??
            dusman.GetComponentInChildren<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(miktar);
    }

    void Yavaslat(Transform dusman)
    {
        if (dusman == null)
            return;

        SpriteRenderer[] renderers =
            dusman.GetComponentsInChildren<SpriteRenderer>();

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer dusmanSr = renderers[i];

            if (dusmanSr != null &&
                !orijinalRenkler.ContainsKey(dusmanSr))
            {
                orijinalRenkler.Add(dusmanSr, dusmanSr.color);
                dusmanSr.color = lanetRengi;
            }
        }

        Enemy yarasa = dusman.GetComponentInChildren<Enemy>();

        if (yarasa != null && !yavaslayanYarasalar.ContainsKey(yarasa))
        {
            yavaslayanYarasalar.Add(yarasa, yarasa.moveSpeed);
            yarasa.moveSpeed *= yavaslatmaOrani;
            return;
        }

        DashEnemyAI dash = dusman.GetComponentInChildren<DashEnemyAI>();

        if (dash != null && !yavaslayanDashler.ContainsKey(dash))
        {
            yavaslayanDashler.Add(dash, dash.normalHiz);
            dash.normalHiz *= yavaslatmaOrani;
            return;
        }

        TankEnemyAI tank = dusman.GetComponentInChildren<TankEnemyAI>();

        if (tank != null && !yavaslayanTanklar.ContainsKey(tank))
        {
            yavaslayanTanklar.Add(tank, tank.moveSpeed);
            tank.moveSpeed *= yavaslatmaOrani;
            return;
        }

        OkcuAI okcu = dusman.GetComponentInChildren<OkcuAI>();

        if (okcu != null && !yavaslayanOkcular.ContainsKey(okcu))
        {
            yavaslayanOkcular.Add(okcu, okcu.hiz);
            okcu.hiz *= yavaslatmaOrani;
            return;
        }

        float bossYavaslatma =
            Mathf.Lerp(1f, yavaslatmaOrani, 0.5f);

        MiniBossAI miniBoss =
            dusman.GetComponentInChildren<MiniBossAI>();

        if (miniBoss != null &&
            !yavaslayanMiniBosslar.ContainsKey(miniBoss))
        {
            yavaslayanMiniBosslar.Add(miniBoss, miniBoss.walkSpeed);
            miniBoss.walkSpeed *= bossYavaslatma;
            return;
        }

        FinalBossAI finalBoss =
            dusman.GetComponentInChildren<FinalBossAI>();

        if (finalBoss != null &&
            !yavaslayanFinalBosslar.ContainsKey(finalBoss))
        {
            yavaslayanFinalBosslar.Add(finalBoss, finalBoss.walkSpeed);
            finalBoss.walkSpeed *= bossYavaslatma;
        }
    }

    void AlandanCikanlariTemizle()
    {
        float cikisMesafesi = yaricap + 0.35f;

        DisaridakileriGeriYukle(
            yavaslayanYarasalar,
            e => e.transform,
            (e, hiz) => e.moveSpeed = hiz,
            cikisMesafesi);

        DisaridakileriGeriYukle(
            yavaslayanDashler,
            e => e.transform,
            (e, hiz) => e.normalHiz = hiz,
            cikisMesafesi);

        DisaridakileriGeriYukle(
            yavaslayanTanklar,
            e => e.transform,
            (e, hiz) => e.moveSpeed = hiz,
            cikisMesafesi);

        DisaridakileriGeriYukle(
            yavaslayanOkcular,
            e => e.transform,
            (e, hiz) => e.hiz = hiz,
            cikisMesafesi);

        DisaridakileriGeriYukle(
            yavaslayanMiniBosslar,
            e => e.transform,
            (e, hiz) => e.walkSpeed = hiz,
            cikisMesafesi);

        DisaridakileriGeriYukle(
            yavaslayanFinalBosslar,
            e => e.transform,
            (e, hiz) => e.walkSpeed = hiz,
            cikisMesafesi);

        List<SpriteRenderer> cikanRenkler = null;

        foreach (var pair in orijinalRenkler)
        {
            if (pair.Key == null ||
                Vector2.Distance(transform.position, pair.Key.transform.position)
                    > cikisMesafesi)
            {
                if (pair.Key != null)
                    pair.Key.color = pair.Value;

                (cikanRenkler ??= new List<SpriteRenderer>()).Add(pair.Key);
            }
        }

        if (cikanRenkler != null)
        {
            foreach (var k in cikanRenkler)
                orijinalRenkler.Remove(k);
        }
    }

    void DisaridakileriGeriYukle<T>(
        Dictionary<T, float> liste,
        System.Func<T, Transform> transformBul,
        System.Action<T, float> hizAyarla,
        float mesafe) where T : Object
    {
        List<T> cikanlar = null;

        foreach (var pair in liste)
        {
            T hedef = pair.Key;

            if (hedef == null ||
                Vector2.Distance(transform.position, transformBul(hedef).position) > mesafe)
            {
                if (hedef != null)
                    hizAyarla(hedef, pair.Value);

                (cikanlar ??= new List<T>()).Add(hedef);
            }
        }

        if (cikanlar != null)
        {
            foreach (T hedef in cikanlar)
                liste.Remove(hedef);
        }
    }

    void HizlariGeriYukle()
    {
        foreach (var pair in yavaslayanYarasalar)
            if (pair.Key != null) pair.Key.moveSpeed = pair.Value;

        yavaslayanYarasalar.Clear();

        foreach (var pair in yavaslayanDashler)
            if (pair.Key != null) pair.Key.normalHiz = pair.Value;

        yavaslayanDashler.Clear();

        foreach (var pair in yavaslayanTanklar)
            if (pair.Key != null) pair.Key.moveSpeed = pair.Value;

        yavaslayanTanklar.Clear();

        foreach (var pair in yavaslayanOkcular)
            if (pair.Key != null) pair.Key.hiz = pair.Value;

        yavaslayanOkcular.Clear();

        foreach (var pair in yavaslayanMiniBosslar)
            if (pair.Key != null) pair.Key.walkSpeed = pair.Value;

        yavaslayanMiniBosslar.Clear();

        foreach (var pair in yavaslayanFinalBosslar)
            if (pair.Key != null) pair.Key.walkSpeed = pair.Value;

        yavaslayanFinalBosslar.Clear();

        foreach (var pair in orijinalRenkler)
            if (pair.Key != null) pair.Key.color = pair.Value;

        orijinalRenkler.Clear();
    }

    void OnDestroy()
    {
        HizlariGeriYukle();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.55f, 0.2f, 0.85f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, yaricap);
    }
}
