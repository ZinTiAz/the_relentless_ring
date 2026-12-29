
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HystericCleave : MonoBehaviour
{
    [Header("Temel Ayarlar")]
    public float temelHasar = 24f;
    public float itmeGucu = 4.2f;
    public float saldiriAraligi = 0.24f;
    public float toplamOmur = 2.8f;

    [Header("Öne Doðru Vuruþ Alaný")]
    public float vurmaMenzili = 3.5f;
    public float alanYuksekligi = 2.45f;
    public float ondenBaslamaMesafesi = 0.1f;

    [Header("Eðlence & Histeri Mekaniði")]
    public float vakumGucu = 3.8f;
    public int maksHisteriYuku = 15;
    public float patlamaYaricapi = 3.2f;

    [HideInInspector] public bool arkaPortalMi = false;
    [HideInInspector] public PlayerMovement playerMovement;

    private Transform sahip;
    private SpriteRenderer sahipSr;
    private SpriteRenderer sr;

    private float yonX = 1f;
    private float gecenSure;
    private Vector3 temelScale = Vector3.one;
    private Vector3 yerelMesafe = new Vector3(1.55f, -0.15f, 0f);

    private bool sonDarbeYapildi;
    private bool vakumAktif;
    private bool kuruldu;

    private int histeriYuku;

    private Coroutine parlamaCoroutine;

    private readonly HashSet<int> etkilenenDusmanlar =
        new HashSet<int>();

    void Awake()
    {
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

    float HisteriOrani()
    {
        if (maksHisteriYuku <= 0)
            return 0f;

        return Mathf.Clamp01((float)histeriYuku / maksHisteriYuku);
    }

    float AktifHasar(float carpan = 1f)
    {
        float ham = temelHasar * carpan;

        return playerMovement != null
            ? playerMovement.HesaplaHasar(ham)
            : ham;
    }

    public void Kurulum(
        Transform karakter,
        float baslangicYonu,
        float vurusHasari,
        bool tersYonMu = false,
        PlayerMovement pm = null)
    {
        if (kuruldu)
            return;

        kuruldu = true;

        sahip = karakter;
        temelHasar = vurusHasari;
        arkaPortalMi = tersYonMu;

        playerMovement = pm != null
            ? pm
            : (sahip != null
                ? sahip.GetComponent<PlayerMovement>()
                : null);

        if (sahip != null)
        {
            sahipSr =
                sahip.GetComponentInChildren<SpriteRenderer>() ??
                sahip.GetComponent<SpriteRenderer>();
        }

        if (sr != null)
            sr.sortingOrder = 9;

        // Spawner'ýn Instantiate sonrasýnda uyguladýðý ölçeði korur.
        temelScale = transform.localScale;

        if (Mathf.Approximately(temelScale.x, 0f))
            temelScale.x = 1f;

        if (Mathf.Approximately(temelScale.y, 0f))
            temelScale.y = 1f;

        if (Mathf.Approximately(temelScale.z, 0f))
            temelScale.z = 1f;

        YonuGuncelle(baslangicYonu);

        StartCoroutine(AkisiYonet());
    }

    void LateUpdate()
    {
        if (sahip == null || Time.timeScale == 0f)
            return;

        if (sahipSr != null)
        {
            float karakterYonu = sahipSr.flipX ? -1f : 1f;

            float hedefYon = arkaPortalMi
                ? -karakterYonu
                : karakterYonu;

            YonuGuncelle(hedefYon);
        }

        gecenSure += Time.deltaTime;

        float yukOrani = HisteriOrani();

        float titresimSiddeti = gecenSure > 0.8f
            ? 0.03f + yukOrani * 0.06f
            : 0f;

        float histeriTitresimi =
            Mathf.Sin(gecenSure * (50f + yukOrani * 35f)) *
            titresimSiddeti;

        transform.position = sahip.position +
            new Vector3(
                yonX * yerelMesafe.x,
                yerelMesafe.y + histeriTitresimi,
                0f);

        if (vakumAktif)
            VakumCekimiUygula();

        GorselOlcekGuncelle(yukOrani);
    }

    Transform DusmanKokunuBul(Transform hedef)
    {
        Transform mevcut = hedef;

        while (mevcut != null)
        {
            if (mevcut.CompareTag("Enemy"))
                return mevcut;

            mevcut = mevcut.parent;
        }

        return null;
    }

    bool DusmanAktifMi(Transform dusman)
    {
        return dusman != null &&
               dusman.gameObject.activeInHierarchy;
    }

    void VakumCekimiUygula()
    {
        float merkezX = transform.position.x +
            (yonX * (ondenBaslamaMesafesi + vurmaMenzili * 0.6f));

        Vector2 merkez = new Vector2(merkezX, transform.position.y);

        Vector2 boyut = new Vector2(
            vurmaMenzili * 1.25f,
            alanYuksekligi * 1.2f);

        Vector2 portalAgzi = new Vector2(
            transform.position.x + yonX * 0.75f,
            transform.position.y);

        Collider2D[] hedefler =
            Physics2D.OverlapBoxAll(merkez, boyut, 0f);

        HashSet<int> cekilenler = new HashSet<int>();

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col.transform);

            if (!DusmanAktifMi(dusman))
                continue;

            int id = dusman.gameObject.GetInstanceID();

            if (!cekilenler.Add(id))
                continue;

            dusman.position = Vector2.MoveTowards(
                dusman.position,
                portalAgzi,
                vakumGucu * Time.deltaTime);
        }
    }

    void GorselOlcekGuncelle(float yukOrani)
    {
        float kalanSure = toplamOmur - gecenSure;

        float histeriBuyumesi = 1f + yukOrani * 0.25f;

        float carpanX = histeriBuyumesi;
        float carpanY = histeriBuyumesi;

        if (gecenSure < 0.20f)
        {
            float t = gecenSure / 0.20f;

            carpanX *= Mathf.Lerp(0.15f, 1f, t);
            carpanY *= Mathf.Lerp(0.4f, 1f, t);
        }
        else if (kalanSure <= 0.28f && kalanSure > 0f)
        {
            float t = kalanSure / 0.28f;

            carpanX *= Mathf.Lerp(0.05f, 1f, t);
            carpanY *= Mathf.Lerp(1.25f, 1f, t);
        }
        else if (gecenSure >= 0.8f)
        {
            float nabiz =
                1f +
                Mathf.Sin(gecenSure * (22f + yukOrani * 18f)) *
                (0.05f + yukOrani * 0.05f);

            carpanX *= nabiz;
            carpanY *= nabiz;
        }

        transform.localScale = new Vector3(
            Mathf.Abs(temelScale.x) * yonX * carpanX,
            temelScale.y * carpanY,
            temelScale.z);
    }

    void YonuGuncelle(float yeniYon)
    {
        yonX = yeniYon >= 0f ? 1f : -1f;
    }

    IEnumerator AkisiYonet()
    {
        vakumAktif = true;

        yield return new WaitForSeconds(0.20f);

        float dokunacSuresi = 0.70f;
        float dokunacSayac = 0f;

        while (dokunacSayac < dokunacSuresi)
        {
            HasarUygula(AktifHasar(0.45f), 0.2f);

            dokunacSayac += 0.23f;

            yield return new WaitForSeconds(0.23f);
        }

        vakumAktif = false;

        while (gecenSure < toplamOmur - 0.28f)
        {
            float yukOrani = HisteriOrani();

            float guncelHasar =
                AktifHasar(1f + yukOrani * 0.45f);

            float guncelAralik = Mathf.Max(
                0.11f,
                saldiriAraligi * (1f - yukOrani * 0.45f));

            HasarUygula(guncelHasar, itmeGucu);

            BicmeParlamasiniBaslat(yukOrani);

            yield return new WaitForSeconds(guncelAralik);
        }

        if (!sonDarbeYapildi)
        {
            sonDarbeYapildi = true;
            KapanisPatlamasiYap();
        }

        yield return new WaitForSeconds(0.28f);

        Destroy(gameObject);
    }

    void KapanisPatlamasiYap()
    {
        if (KameraTakip.Instance != null)
            KameraTakip.Instance.Sars(0.10f, 0.14f);

        float yukOrani = HisteriOrani();

        float patlamaHasari =
            AktifHasar(1.6f + yukOrani * 1.4f);

        float guncelYaricap =
            patlamaYaricapi * (1f + yukOrani * 0.35f);

        Vector2 patlamaMerkezi = new Vector2(
            transform.position.x + yonX * 1.2f,
            transform.position.y);

        Collider2D[] hedefler =
            Physics2D.OverlapCircleAll(
                patlamaMerkezi,
                guncelYaricap);

        HashSet<int> patlamaHedefleri = new HashSet<int>();

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col.transform);

            if (!DusmanAktifMi(dusman))
                continue;

            int id = dusman.gameObject.GetInstanceID();

            if (!patlamaHedefleri.Add(id))
                continue;

            Vector2 fark =
                (Vector2)dusman.position - patlamaMerkezi;

            Vector2 savurmaYonu =
                fark.sqrMagnitude > 0.0001f
                    ? fark.normalized
                    : new Vector2(yonX, 0.2f).normalized;

            Vector2 kuvvet = savurmaYonu * (itmeGucu * 1.8f);

            DusmanaHasarVer(dusman, patlamaHasari, kuvvet);
        }
    }

    void BicmeParlamasiniBaslat(float yukOrani)
    {
        if (sr == null)
            return;

        if (parlamaCoroutine != null)
            StopCoroutine(parlamaCoroutine);

        parlamaCoroutine = StartCoroutine(
            BicmeParlamasi(yukOrani));
    }

    IEnumerator BicmeParlamasi(float yukOrani)
    {
        if (sr == null)
            yield break;

        Color parlamaRengi = Color.Lerp(
            new Color(1f, 0.72f, 0.88f, 1f),
            new Color(1f, 0.2f, 0.35f, 1f),
            yukOrani);

        Color bitisRengi = Color.Lerp(
            Color.white,
            new Color(1f, 0.65f, 0.75f, 1f),
            yukOrani);

        sr.color = parlamaRengi;

        yield return new WaitForSeconds(0.06f);

        if (sr != null)
            sr.color = bitisRengi;

        parlamaCoroutine = null;
    }

    void HasarUygula(float verilecekHasar, float anlikItme)
    {
        float yukOrani = HisteriOrani();

        float anlikMenzil =
            vurmaMenzili * (1f + yukOrani * 0.2f);

        float merkezX = transform.position.x +
            yonX * (ondenBaslamaMesafesi + anlikMenzil * 0.5f);

        Vector2 merkez =
            new Vector2(merkezX, transform.position.y);

        Vector2 boyut =
            new Vector2(anlikMenzil, alanYuksekligi);

        Collider2D[] hedefler =
            Physics2D.OverlapBoxAll(merkez, boyut, 0f);

        Vector2 farkKuvvet = new Vector2(yonX, 0.08f);

        Vector2 uygulananKuvvet =
            farkKuvvet.sqrMagnitude > 0.0001f
                ? farkKuvvet.normalized * anlikItme
                : Vector2.right * anlikItme;

        etkilenenDusmanlar.Clear();

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col.transform);

            if (!DusmanAktifMi(dusman))
                continue;

            float xFarki =
                (dusman.position.x - transform.position.x) * yonX;

            if (xFarki < -0.15f)
                continue;

            int id = dusman.gameObject.GetInstanceID();

            if (!etkilenenDusmanlar.Add(id))
                continue;

            if (histeriYuku < maksHisteriYuku)
                histeriYuku++;

            DusmanaHasarVer(
                dusman,
                verilecekHasar,
                uygulananKuvvet);
        }
    }

    void DusmanaHasarVer(
        Transform dusman,
        float verilecekHasar,
        Vector2 kuvvet)
    {
        if (!DusmanAktifMi(dusman))
            return;

        IDamageable damageable =
            dusman.GetComponentInParent<IDamageable>() ??
            dusman.GetComponent<IDamageable>() ??
            dusman.GetComponentInChildren<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(verilecekHasar, kuvvet);
            return;
        }

        DashEnemyAI dash =
            dusman.GetComponentInParent<DashEnemyAI>() ??
            dusman.GetComponent<DashEnemyAI>() ??
            dusman.GetComponentInChildren<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(verilecekHasar, kuvvet);
            return;
        }

        Enemy yarasa =
            dusman.GetComponentInParent<Enemy>() ??
            dusman.GetComponent<Enemy>() ??
            dusman.GetComponentInChildren<Enemy>();

        if (yarasa != null)
        {
            yarasa.TakeDamage(verilecekHasar, kuvvet);
            return;
        }

        OkcuAI okcu =
            dusman.GetComponentInParent<OkcuAI>() ??
            dusman.GetComponent<OkcuAI>() ??
            dusman.GetComponentInChildren<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(verilecekHasar);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        float yon = transform.localScale.x >= 0f ? 1f : -1f;

        float merkezX = transform.position.x +
            yon * (ondenBaslamaMesafesi + vurmaMenzili * 0.5f);

        Vector2 merkez =
            new Vector2(merkezX, transform.position.y);

        Vector2 boyut =
            new Vector2(vurmaMenzili, alanYuksekligi);

        Gizmos.DrawWireCube(merkez, boyut);

        Gizmos.color = Color.magenta;

        Gizmos.DrawWireSphere(
            new Vector2(
                transform.position.x + yon * 1.2f,
                transform.position.y),
            patlamaYaricapi);
    }

    private void OnDestroy()
    {
        if (parlamaCoroutine != null)
        {
            StopCoroutine(parlamaCoroutine);
            parlamaCoroutine = null;
        }
    }
}
