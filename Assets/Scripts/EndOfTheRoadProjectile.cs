
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EndOfTheRoadProjectile : MonoBehaviour
{
    [Header("Temel Ayarlar")]
    public float hasar = 30f;
    public float hiz = 15f;
    public float omur = 2.2f;
    public float sonPatlamaYaricapi = 2.4f;

    [Header("Kod Tabanlý Animasyon Ayarlarý")]
    public float hayaletIzAraligi = 0.035f;
    public float hayaletIzOmru = 0.16f;

    private Vector2 hareketYonu = Vector2.right;
    private float temelAci;
    private float guncelHiz;
    private float gecenSure;
    private float hayaletSayaci;
    private int delinenDusmanSayisi;
    private bool coktuMu;

    private Vector3 hedefScale = Vector3.one;
    private SpriteRenderer sr;
    private TrailRenderer trail;
    private Collider2D projCol;

    // Ayný düþmanýn farklý collider'larýný tek hedef sayar.
    private readonly HashSet<int> vurulanlar = new HashSet<int>();

    private static Material ortakEfektMat;

    private readonly Color normalRenk = Color.white;
    private readonly Color nabizRenk = new Color(1f, 0.76f, 0.74f, 1f);
    private readonly Color vurusParlamaRengi = new Color(1f, 0.45f, 0.45f, 1f);

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        projCol = GetComponent<Collider2D>();

        hedefScale = transform.localScale;

        if (Mathf.Approximately(hedefScale.x, 0f) ||
            Mathf.Approximately(hedefScale.y, 0f))
        {
            hedefScale = Vector3.one;
        }

        if (Mathf.Approximately(hedefScale.z, 0f))
            hedefScale.z = 1f;

        if (ortakEfektMat == null)
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
                ortakEfektMat = new Material(shader);
        }

        KuyrukKurulumu();
    }

    private void KuyrukKurulumu()
    {
        Transform mevcutKuyruk = transform.Find("KozmikKuyruk");

        GameObject kuyrukObj = mevcutKuyruk != null
            ? mevcutKuyruk.gameObject
            : new GameObject("KozmikKuyruk");

        kuyrukObj.transform.SetParent(transform);
        kuyrukObj.transform.localPosition = new Vector3(-1.95f, 0f, 0f);
        kuyrukObj.transform.localRotation = Quaternion.identity;

        trail = kuyrukObj.GetComponent<TrailRenderer>();

        if (trail == null)
            trail = kuyrukObj.AddComponent<TrailRenderer>();

        trail.time = 0.26f;
        trail.startWidth = 0.40f * Mathf.Abs(hedefScale.y);
        trail.endWidth = 0.04f;
        trail.numCapVertices = 2;
        trail.numCornerVertices = 2;
        trail.sortingOrder = 8;

        if (ortakEfektMat != null)
            trail.material = ortakEfektMat;

        Gradient grad = new Gradient();

        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.92f, 0.22f, 0.25f), 0f),
                new GradientColorKey(new Color(0.18f, 0.14f, 0.24f), 1f)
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

    public void Firlat(Vector2 yon, float mermiHasari)
    {
        hareketYonu = yon.sqrMagnitude > 0.0001f
            ? yon.normalized
            : Vector2.right;

        hasar = mermiHasari;
        guncelHiz = hiz * 0.65f;

        if (sr != null)
            sr.sortingOrder = 9;

        temelAci = Mathf.Atan2(hareketYonu.y, hareketYonu.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, temelAci);

        transform.localScale = new Vector3(
            hedefScale.x * 0.50f,
            hedefScale.y * 1.20f,
            hedefScale.z
        );
    }

    private void Update()
    {
        if (coktuMu || Time.timeScale == 0f)
            return;

        gecenSure += Time.deltaTime;
        hayaletSayaci += Time.deltaTime;

        if (gecenSure <= 0.14f)
        {
            float t = Mathf.Clamp01(gecenSure / 0.14f);
            float yumusak = 1f - Mathf.Pow(1f - t, 3f);

            transform.localScale = Vector3.Lerp(
                new Vector3(hedefScale.x * 0.50f, hedefScale.y * 1.20f, hedefScale.z),
                hedefScale,
                yumusak
            );

            guncelHiz = Mathf.Lerp(hiz * 0.65f, hiz, yumusak);
        }
        else
        {
            guncelHiz = Mathf.Min(
                hiz * 1.35f,
                guncelHiz + hiz * 0.25f * Time.deltaTime
            );

            float dalgaX = 1f + Mathf.Sin(gecenSure * 26f) * 0.04f;
            float dalgaY = 1f + Mathf.Cos(gecenSure * 32f) * 0.06f;

            transform.localScale = new Vector3(
                hedefScale.x * dalgaX,
                hedefScale.y * dalgaY,
                hedefScale.z
            );

            float aciSalinimi = Mathf.Sin(gecenSure * 28f) * 1.4f;

            transform.rotation = Quaternion.Euler(
                0f,
                0f,
                temelAci + aciSalinimi
            );

            if (sr != null)
            {
                float renkT = (Mathf.Sin(gecenSure * 20f) + 1f) * 0.5f;
                sr.color = Color.Lerp(normalRenk, nabizRenk, renkT);
            }
        }

        if (hayaletSayaci >= hayaletIzAraligi)
        {
            hayaletSayaci = 0f;
            HayaletIzOlustur();
        }

        transform.position += (Vector3)(hareketYonu * guncelHiz * Time.deltaTime);

        if (gecenSure >= omur)
            StartCoroutine(KiyametCokusu());
    }

    private void HayaletIzOlustur()
    {
        if (sr == null || sr.sprite == null)
            return;

        GameObject izObj = new GameObject("EOTR_Ghost");

        izObj.transform.position = transform.position;
        izObj.transform.rotation = transform.rotation;
        izObj.transform.localScale = transform.localScale * 0.96f;

        SpriteRenderer izSr = izObj.AddComponent<SpriteRenderer>();

        izSr.sprite = sr.sprite;
        izSr.sortingLayerID = sr.sortingLayerID;
        izSr.sortingOrder = 8;
        izSr.color = new Color(0.85f, 0.25f, 0.30f, 0.38f);

        StartCoroutine(HayaletIzSoldur(izObj, izSr));
    }

    private IEnumerator HayaletIzSoldur(GameObject izObj, SpriteRenderer izSr)
    {
        float gecen = 0f;

        Color baslangicRenk = izSr.color;
        Vector3 baslangicScale = izObj.transform.localScale;

        while (gecen < hayaletIzOmru)
        {
            if (izObj == null)
                yield break;

            gecen += Time.deltaTime;

            float oran = Mathf.Clamp01(gecen / hayaletIzOmru);

            izSr.color = new Color(
                baslangicRenk.r,
                baslangicRenk.g,
                baslangicRenk.b,
                baslangicRenk.a * (1f - oran)
            );

            izObj.transform.localScale = new Vector3(
                baslangicScale.x,
                baslangicScale.y * (1f - oran * 0.35f),
                baslangicScale.z
            );

            yield return null;
        }

        if (izObj != null)
            Destroy(izObj);
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (coktuMu || col == null || !col.enabled)
            return;

        Transform dusman = DusmanKokunuBul(col);

        if (dusman != null)
        {
            int dusmanID = dusman.GetInstanceID();

            if (vurulanlar.Contains(dusmanID))
                return;

            vurulanlar.Add(dusmanID);
            delinenDusmanSayisi++;

            float bonusCarpani =
                1f + Mathf.Min(delinenDusmanSayisi - 1, 5) * 0.12f;

            HasarVer(dusman, hasar * bonusCarpani, hareketYonu * 3.2f);

            StartCoroutine(VurusParlamasi());

            SokHalkasiOlustur(dusman.position, 1.15f, 0.18f);

            if (delinenDusmanSayisi % 3 == 0)
                KutlecekimCekisi(dusman.position);
        }
        else if (col.CompareTag("Wall") ||
                 col.name.Contains("Duvar") ||
                 col.name.Contains("Sinir"))
        {
            StartCoroutine(KiyametCokusu());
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

    private void SokHalkasiOlustur(Vector3 merkez, float maxYaricap, float sure)
    {
        GameObject halkaObj = new GameObject("EOTR_ShockRing");

        halkaObj.transform.position = merkez;

        LineRenderer lr = halkaObj.AddComponent<LineRenderer>();

        lr.useWorldSpace = false;
        lr.loop = true;

        int noktaSayisi = 24;

        lr.positionCount = noktaSayisi;
        lr.startWidth = 0.14f;
        lr.endWidth = 0.14f;
        lr.sortingOrder = 10;

        if (ortakEfektMat != null)
            lr.material = ortakEfektMat;

        for (int i = 0; i < noktaSayisi; i++)
        {
            float aci = (i / (float)noktaSayisi) * Mathf.PI * 2f;

            lr.SetPosition(
                i,
                new Vector3(Mathf.Cos(aci), Mathf.Sin(aci), 0f)
            );
        }

        halkaObj.transform.localScale = new Vector3(0.15f, 0.15f, 1f);

        StartCoroutine(SokHalkasiAnimasyonu(halkaObj, lr, maxYaricap, sure));
    }

    private IEnumerator SokHalkasiAnimasyonu(
        GameObject halkaObj,
        LineRenderer lr,
        float maxYaricap,
        float sure)
    {
        float gecen = 0f;

        while (gecen < sure)
        {
            if (halkaObj == null || lr == null)
                yield break;

            gecen += Time.deltaTime;

            float t = Mathf.Clamp01(gecen / sure);
            float yumusakT = 1f - Mathf.Pow(1f - t, 3f);

            float anlikYaricap = Mathf.Lerp(0.15f, maxYaricap, yumusakT);

            halkaObj.transform.localScale = new Vector3(
                anlikYaricap,
                anlikYaricap,
                1f
            );

            float kalinlik = Mathf.Lerp(0.16f, 0.01f, t);

            lr.startWidth = kalinlik;
            lr.endWidth = kalinlik;

            Color c = Color.Lerp(
                Color.white,
                new Color(0.95f, 0.22f, 0.25f),
                t
            );

            c.a = 1f - t;

            lr.startColor = c;
            lr.endColor = c;

            yield return null;
        }

        if (halkaObj != null)
            Destroy(halkaObj);
    }

    private void KutlecekimCekisi(Vector3 merkez)
    {
        Collider2D[] cevre = Physics2D.OverlapCircleAll(merkez, 2.8f);

        HashSet<int> cekilenDusmanlar = new HashSet<int>();

        for (int i = 0; i < cevre.Length; i++)
        {
            Collider2D c = cevre[i];

            if (c == null || !c.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(c);

            if (dusman == null)
                continue;

            int id = dusman.GetInstanceID();

            if (vurulanlar.Contains(id) || !cekilenDusmanlar.Add(id))
                continue;

            Vector2 fark = (Vector2)merkez - (Vector2)dusman.position;

            if (fark.sqrMagnitude > 0.0001f)
            {
                dusman.position += (Vector3)(fark.normalized * 0.45f);
            }
        }
    }

    private IEnumerator VurusParlamasi()
    {
        if (sr == null || coktuMu)
            yield break;

        sr.color = vurusParlamaRengi;

        yield return new WaitForSeconds(0.06f);

        if (sr != null && !coktuMu)
            sr.color = normalRenk;
    }

    private IEnumerator KiyametCokusu()
    {
        if (coktuMu)
            yield break;

        coktuMu = true;

        if (projCol != null)
            projCol.enabled = false;

        if (trail != null)
        {
            trail.emitting = false;

            // Kuyruðu mermiden ayýrarak son izinin sönmesine izin ver.
            trail.transform.SetParent(null);

            Destroy(trail.gameObject, Mathf.Max(0.05f, trail.time));
        }

        SokHalkasiOlustur(
            transform.position,
            sonPatlamaYaricapi,
            0.24f
        );

        Collider2D[] hedefler = Physics2D.OverlapCircleAll(
            transform.position,
            sonPatlamaYaricapi
        );

        HashSet<int> patlamaHedefleri = new HashSet<int>();

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col);

            if (dusman == null)
                continue;

            if (!patlamaHedefleri.Add(dusman.GetInstanceID()))
                continue;

            Vector2 fark =
                (Vector2)dusman.position - (Vector2)transform.position;

            Vector2 savurma = fark.sqrMagnitude > 0.0001f
                ? fark.normalized * 4.5f
                : Vector2.up * 4.5f;

            HasarVer(dusman, hasar * 0.75f, savurma);
        }

        Vector3 baslangic = transform.localScale;

        Vector3 parlamaScale = new Vector3(
            baslangic.x * 0.28f,
            baslangic.y * 2.2f,
            baslangic.z
        );

        float faz1Sure = 0.09f;
        float t = 0f;

        while (t < faz1Sure)
        {
            t += Time.deltaTime;

            float oran = Mathf.Clamp01(t / faz1Sure);

            transform.localScale = Vector3.Lerp(
                baslangic,
                parlamaScale,
                oran
            );

            if (sr != null)
            {
                sr.color = Color.Lerp(
                    normalRenk,
                    new Color(1f, 0.85f, 0.85f, 1f),
                    oran
                );
            }

            yield return null;
        }

        float faz2Sure = 0.11f;
        t = 0f;

        while (t < faz2Sure)
        {
            t += Time.deltaTime;

            float oran = Mathf.Clamp01(t / faz2Sure);

            transform.localScale = Vector3.Lerp(
                parlamaScale,
                Vector3.zero,
                oran
            );

            if (sr != null)
            {
                sr.color = new Color(
                    1f,
                    0.35f,
                    0.35f,
                    1f - oran
                );
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private void HasarVer(Transform dusman, float miktar, Vector2 itme)
    {
        if (dusman == null)
            return;

        IDamageable d = dusman.GetComponentInParent<IDamageable>();

        if (d == null)
            d = dusman.GetComponent<IDamageable>();

        if (d != null)
        {
            d.TakeDamage(miktar, itme);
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
        Gizmos.DrawWireSphere(transform.position, sonPatlamaYaricapi);
    }
}
