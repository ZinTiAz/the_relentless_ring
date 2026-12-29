
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BleedingStep : MonoBehaviour
{
    [Header("Zaman Ayarlarý")]
    public float aktifYanmaSuresi = 2.6f;
    public float sonmeSuresi = 0.9f;

    [Header("Hasar Ayarlarý")]
    public float hasar = 10f;
    public float hasarAraligi = 0.45f;
    public float korPatlamaYaricapi = 1.55f;
    public float korPatlamaCarpani = 1.5f;

    private readonly Dictionary<int, float> sonHasarZamanlari =
        new Dictionary<int, float>();

    private static readonly Dictionary<int, int> globalYanmaSayaclari =
        new Dictionary<int, int>();

    private static readonly Dictionary<int, float> sonYanmaZamanlari =
        new Dictionary<int, float>();

    private static int temizlikSayaci = 0;

    private Collider2D col;
    private SpriteRenderer sr;

    private Vector3 temelScale = Vector3.one;

    private bool aktifMi = true;

    private readonly Color tazeRenk = Color.white;
    private readonly Color sonukRenk =
        new Color(0.45f, 0.32f, 0.32f, 1f);

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();

        temelScale = transform.localScale;

        if (Mathf.Approximately(temelScale.x, 0f) ||
            Mathf.Approximately(temelScale.y, 0f))
        {
            temelScale = Vector3.one;
        }

        if (Mathf.Approximately(temelScale.z, 0f))
            temelScale.z = 1f;
    }

    private void Start()
    {
        if (sr != null)
            sr.sortingOrder = 2;

        StartCoroutine(YasamDongusu());
    }

    public void Baslat(
        float izHasari,
        Vector2 hareketYonu,
        float sure = 2.6f,
        float boyutCarpani = 1f)
    {
        hasar = Mathf.Max(1f, izHasari);

        aktifYanmaSuresi = Mathf.Max(0.2f, sure);

        temelScale *= Mathf.Max(0.2f, boyutCarpani);

        transform.localScale = temelScale;

        if (sr == null ||
            hareketYonu.sqrMagnitude < 0.01f)
        {
            return;
        }

        float absX = Mathf.Abs(hareketYonu.x);
        float absY = Mathf.Abs(hareketYonu.y);

        if (absY > absX * 1.5f)
        {
            if (hareketYonu.y > 0f)
            {
                transform.rotation =
                    Quaternion.Euler(0f, 0f, 90f);

                sr.flipX = false;
                sr.flipY = false;
            }
            else
            {
                transform.rotation =
                    Quaternion.Euler(0f, 0f, -90f);

                sr.flipX = false;
                sr.flipY = true;
            }

            return;
        }

        sr.flipY = false;
        sr.flipX = hareketYonu.x < 0f;

        float hedefAci = Mathf.Clamp(
            hareketYonu.y * 30f,
            -30f,
            30f
        );

        if (hareketYonu.x < 0f)
            hedefAci = -hedefAci;

        transform.rotation =
            Quaternion.Euler(0f, 0f, hedefAci);
    }

    private IEnumerator YasamDongusu()
    {
        float baslangicSuresi = 0.12f;
        float t = 0f;

        while (t < baslangicSuresi)
        {
            t += Time.deltaTime;

            float oran = Mathf.Clamp01(
                t / baslangicSuresi
            );

            transform.localScale = Vector3.Lerp(
                temelScale * 1.22f,
                temelScale,
                oran
            );

            yield return null;
        }

        transform.localScale = temelScale;

        float kalanAktifSure = Mathf.Max(
            0f,
            aktifYanmaSuresi - baslangicSuresi
        );

        yield return new WaitForSeconds(kalanAktifSure);

        aktifMi = false;

        if (col != null)
            col.enabled = false;

        if (sr != null)
        {
            float gecenZaman = 0f;
            float toplamSonmeSuresi = Mathf.Max(0.01f, sonmeSuresi);

            while (gecenZaman < toplamSonmeSuresi)
            {
                gecenZaman += Time.deltaTime;

                float oran = Mathf.Clamp01(
                    gecenZaman / toplamSonmeSuresi
                );

                Color araRenk = Color.Lerp(
                    tazeRenk,
                    sonukRenk,
                    oran
                );

                sr.color = new Color(
                    araRenk.r,
                    araRenk.g,
                    araRenk.b,
                    1f - oran
                );

                yield return null;
            }
        }

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D diger)
    {
        TemasKontrol(diger);
    }

    private void OnTriggerStay2D(Collider2D diger)
    {
        TemasKontrol(diger);
    }

    private void TemasKontrol(Collider2D diger)
    {
        if (!aktifMi ||
            diger == null ||
            !diger.enabled ||
            !diger.CompareTag("Enemy"))
        {
            return;
        }

        Transform dusmanKoku = diger.transform.root;
        int dusmanId = dusmanKoku.gameObject.GetInstanceID();

        if (sonHasarZamanlari.TryGetValue(
            dusmanId,
            out float sonZaman))
        {
            if (Time.time < sonZaman + hasarAraligi)
                return;
        }

        sonHasarZamanlari[dusmanId] = Time.time;

        if (!globalYanmaSayaclari.ContainsKey(dusmanId))
            globalYanmaSayaclari[dusmanId] = 0;

        globalYanmaSayaclari[dusmanId]++;

        sonYanmaZamanlari[dusmanId] = Time.time;

        HasarVer(diger, hasar, Vector2.zero);

        if (globalYanmaSayaclari[dusmanId] >= 3)
        {
            globalYanmaSayaclari[dusmanId] = 0;

            KanKorPatlamasi(diger.transform.position);
        }

        TemizlikYap();
    }

    private void TemizlikYap()
    {
        temizlikSayaci++;

        if (temizlikSayaci < 60)
            return;

        temizlikSayaci = 0;

        List<int> silinecekler = new List<int>();

        foreach (KeyValuePair<int, float> kayit in sonYanmaZamanlari)
        {
            if (Time.time - kayit.Value > 10f)
                silinecekler.Add(kayit.Key);
        }

        foreach (int id in silinecekler)
        {
            sonYanmaZamanlari.Remove(id);
            globalYanmaSayaclari.Remove(id);
        }
    }

    private void KanKorPatlamasi(Vector3 merkez)
    {
        StartCoroutine(KorParlamasiEfekti());

        Collider2D[] cevre = Physics2D.OverlapCircleAll(
            merkez,
            korPatlamaYaricapi
        );

        for (int i = 0; i < cevre.Length; i++)
        {
            Collider2D c = cevre[i];

            if (c == null ||
                !c.enabled ||
                !c.CompareTag("Enemy"))
            {
                continue;
            }

            Vector2 fark =
                (Vector2)(c.transform.position - merkez);

            Vector2 itme = fark.sqrMagnitude > 0.0001f
                ? fark.normalized * 2.4f
                : Vector2.up * 2.4f;

            HasarVer(
                c,
                hasar * korPatlamaCarpani,
                itme
            );
        }
    }

    private IEnumerator KorParlamasiEfekti()
    {
        if (sr == null)
            yield break;

        Color oncekiRenk = sr.color;

        sr.color = new Color(
            1f,
            0.55f,
            0.45f,
            oncekiRenk.a
        );

        yield return new WaitForSeconds(0.08f);

        if (sr != null)
            sr.color = oncekiRenk;
    }

    private void HasarVer(
        Collider2D hedef,
        float miktar,
        Vector2 itme)
    {
        if (hedef == null)
            return;

        IDamageable damageable =
            hedef.GetComponentInParent<IDamageable>();

        if (damageable == null)
            damageable = hedef.GetComponent<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(miktar, itme);
            return;
        }

        Enemy enemy =
            hedef.GetComponentInParent<Enemy>();

        if (enemy == null)
            enemy = hedef.GetComponent<Enemy>();

        if (enemy != null)
        {
            enemy.TakeDamage(miktar, itme);
            return;
        }

        DashEnemyAI dash =
            hedef.GetComponentInParent<DashEnemyAI>();

        if (dash == null)
            dash = hedef.GetComponent<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(miktar, itme);
            return;
        }

        OkcuAI okcu =
            hedef.GetComponentInParent<OkcuAI>();

        if (okcu == null)
            okcu = hedef.GetComponent<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(miktar);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            korPatlamaYaricapi
        );
    }
}
