using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BloodSplatter : MonoBehaviour
{
    [Header("Süre ve Silinme")]
    public float kalmaSuresi = 60f;
    public float silinmeHizi = 1.8f;
    public bool silinmedenOnceKararsin = true;

    [Header("Görsel Çeşitlilik & Doğuş Animasyonu")]
    public Vector2 olcekAraligi = new Vector2(0.80f, 1.32f);
    public bool bicimCesitliligiAktif = true;
    [Range(0f, 0.45f)] public float enBoySapmasi = 0.22f;
    public bool yansimaVaryasyonuAktif = true;
    public float dogusYayilmaSuresi = 0.09f;
    public float dogusBaslangicCarpani = 0.55f;
    public bool renkVaryasyonuAktif = true;
    [Range(0f, 0.35f)] public float tonSapmasi = 0.16f;
    public int maksAktifLeke = 220;
    public int sortingOrder = -1;

    private static readonly List<BloodSplatter> aktifLekeler = new List<BloodSplatter>();

    private SpriteRenderer sr;
    private Vector2 vurmaYonu = Vector2.zero;
    private bool yonBelirlendi = false;
    private Vector3 hedefScale;
    private Color bazRenk;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            sr.sortingOrder = sortingOrder;
            bazRenk = sr.color;
        }
    }

    void OnEnable()
    {
        if (!aktifLekeler.Contains(this))
            aktifLekeler.Add(this);

        EnEskiLekeleriTemizle();
    }

    void OnDisable()
    {
        aktifLekeler.Remove(this);
    }

    void OnDestroy()
    {
        aktifLekeler.Remove(this);
    }

    public void YonAyarla(Vector2 yon)
    {
        if (yon.sqrMagnitude > 0.001f)
        {
            vurmaYonu = yon.normalized;
            yonBelirlendi = true;
        }
    }

    void Start()
    {
        float randomScale = Random.Range(
            Mathf.Min(olcekAraligi.x, olcekAraligi.y),
            Mathf.Max(olcekAraligi.x, olcekAraligi.y)
        );

        float scaleX = randomScale;
        float scaleY = randomScale;

        if (bicimCesitliligiAktif && enBoySapmasi > 0f)
        {
            float oranSapmasi = Random.Range(-enBoySapmasi, enBoySapmasi);
            scaleX = randomScale * (1f + oranSapmasi);
            scaleY = randomScale * Mathf.Max(0.35f, 1f - (oranSapmasi * 0.75f));
        }

        if (yonBelirlendi)
        {
            float aci = Mathf.Atan2(vurmaYonu.y, vurmaYonu.x) * Mathf.Rad2Deg + Random.Range(-22f, 22f);
            transform.rotation = Quaternion.Euler(0f, 0f, aci);
            hedefScale = new Vector3(scaleX * 1.22f, scaleY * 0.86f, 1f);
        }
        else
        {
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            hedefScale = new Vector3(scaleX, scaleY, 1f);
        }

        if (sr != null)
        {
            if (yansimaVaryasyonuAktif)
            {
                if (Random.value < 0.5f) sr.flipX = !sr.flipX;
                if (Random.value < 0.5f) sr.flipY = !sr.flipY;
            }

            if (renkVaryasyonuAktif && tonSapmasi > 0f)
            {
                float parlaklikMod = Random.Range(-tonSapmasi, tonSapmasi * 0.45f);
                float kirmiziEgim = Random.Range(-tonSapmasi * 0.25f, tonSapmasi * 0.55f);

                float rMod = Mathf.Clamp01(bazRenk.r + parlaklikMod + kirmiziEgim);
                float gMod = Mathf.Clamp01(bazRenk.g + parlaklikMod * 0.7f - kirmiziEgim * 0.35f);
                float bMod = Mathf.Clamp01(bazRenk.b + parlaklikMod * 0.7f - kirmiziEgim * 0.35f);

                bazRenk = new Color(rMod, gMod, bMod, bazRenk.a);
                sr.color = bazRenk;
            }
        }

        transform.localScale = hedefScale * Mathf.Clamp(dogusBaslangicCarpani, 0.1f, 1f);

        StartCoroutine(DogusVeSilinmeAkisi());
    }

    private void EnEskiLekeleriTemizle()
    {
        int limit = Mathf.Max(10, maksAktifLeke);
        while (aktifLekeler.Count > limit)
        {
            BloodSplatter enEski = aktifLekeler[0];
            aktifLekeler.RemoveAt(0);
            if (enEski != null && enEski != this)
            {
                Destroy(enEski.gameObject);
            }
        }
    }

    IEnumerator DogusVeSilinmeAkisi()
    {
        float popSure = Mathf.Max(0.01f, dogusYayilmaSuresi);
        float popSayac = 0f;
        Vector3 baslangicScale = transform.localScale;

        while (popSayac < popSure)
        {
            if (this == null) yield break;
            popSayac += Time.deltaTime;
            float t = Mathf.Clamp01(popSayac / popSure);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            transform.localScale = Vector3.Lerp(baslangicScale, hedefScale, ease);
            yield return null;
        }
        transform.localScale = hedefScale;

        float bekleme = Mathf.Max(0f, kalmaSuresi);
        if (bekleme > 0f)
        {
            if (silinmedenOnceKararsin && sr != null)
            {
                float kararmaSayac = 0f;
                Color koyuHedef = new Color(
                    bazRenk.r * 0.72f,
                    bazRenk.g * 0.65f,
                    bazRenk.b * 0.65f,
                    bazRenk.a
                );

                while (kararmaSayac < bekleme)
                {
                    if (sr == null) yield break;
                    kararmaSayac += Time.deltaTime;
                    float oran = Mathf.Clamp01(kararmaSayac / bekleme);
                    sr.color = Color.Lerp(bazRenk, koyuHedef, oran);
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(bekleme);
            }
        }

        if (sr == null)
        {
            if (gameObject != null) Destroy(gameObject);
            yield break;
        }

        float sayac = 0f;
        float sure = Mathf.Max(0.05f, silinmeHizi);
        Color sonRenk = sr.color;
        float baslangicAlpha = sonRenk.a;

        while (sayac < sure)
        {
            if (sr == null) yield break;

            sayac += Time.deltaTime;
            float oran = Mathf.Clamp01(sayac / sure);
            float yeniAlpha = Mathf.Lerp(baslangicAlpha, 0f, oran);
            sr.color = new Color(sonRenk.r, sonRenk.g, sonRenk.b, yeniAlpha);
            yield return null;
        }

        if (gameObject != null)
            Destroy(gameObject);
    }
}