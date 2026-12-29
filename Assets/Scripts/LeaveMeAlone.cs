
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LeaveMeAlone : MonoBehaviour
{
    [HideInInspector] public Transform oyuncu;

    [Header("Aura Ayarlarý")]
    public float temelBeklemeSuresi = 4.8f;
    public float minBeklemeSuresi = 1.6f;
    public float etkiYaricapi = 3.6f;

    [Header("1. Faz: Þarj & Geri Ýtme (Charge)")]
    public float chargeSuresi = 0.7f;
    public float chargeGeriItmeHizi = 1.6f;

    [Header("2. Faz: Patlama & Çarpýþma Hasarlarý")]
    public float burstSavurmaGucu = 18.0f;
    public float burstKapanmaSuresi = 0.45f;
    public float tabanPatlamaHasari = 8.0f;
    public float duvaraCarpmaHasari = 16.0f;
    public float dominoCarpmaHasari = 11.0f;
    public float carpismaKontrolMesafesi = 1.8f;

    [Header("Katmanlar (Boþ Býrakýlýrsa Tüm Katmanlarý Tarar)")]
    public LayerMask engelLayerMask;

    private PlayerMovement playerMovement;
    private float sayac;

    private Animator anim;
    private SpriteRenderer sr;

    private Vector3 bazScale = Vector3.one;

    private bool aktifDongude;

    private Coroutine akisCoroutine;

    private readonly HashSet<int> geriItmeHedefleri = new HashSet<int>();

    private void Awake()
    {
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();

        bazScale = transform.localScale;

        if (Mathf.Approximately(bazScale.x, 0f) ||
            Mathf.Approximately(bazScale.y, 0f))
        {
            bazScale = Vector3.one;
        }

        if (Mathf.Approximately(bazScale.z, 0f))
            bazScale.z = 1f;

        if (sr != null)
        {
            sr.enabled = false;
            sr.sortingOrder = 4;
        }
    }

    private void Start()
    {
        OyuncuyuBul();
        sayac = 0.8f;
    }

    private void OyuncuyuBul()
    {
        if (oyuncu != null && playerMovement != null)
            return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");

        if (p != null)
        {
            if (oyuncu == null)
                oyuncu = p.transform;

            playerMovement = p.GetComponent<PlayerMovement>();
        }
        else if (oyuncu == null)
        {
            oyuncu = transform;

            playerMovement = GetComponentInParent<PlayerMovement>()
                ?? GetComponent<PlayerMovement>();
        }
    }

    private float AktifHasar(float hamHasar)
    {
        return playerMovement != null
            ? playerMovement.HesaplaHasar(hamHasar)
            : hamHasar;
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (oyuncu == null || playerMovement == null)
            OyuncuyuBul();

        if (oyuncu != null && transform != oyuncu)
            transform.position = oyuncu.position;

        if (aktifDongude)
            return;

        sayac -= Time.deltaTime;

        if (sayac <= 0f)
        {
            akisCoroutine = StartCoroutine(AkisiYonet());

            sayac = playerMovement != null
                ? playerMovement.HesaplaBeklemeSuresi(
                    temelBeklemeSuresi,
                    minBeklemeSuresi
                )
                : Mathf.Max(minBeklemeSuresi, temelBeklemeSuresi);
        }
    }

    private IEnumerator AkisiYonet()
    {
        aktifDongude = true;

        float olcekOrani = (etkiYaricapi / 3.44f) * 2.0f;

        Vector3 hedefScale = new Vector3(
            olcekOrani,
            olcekOrani,
            1f
        );

        if (sr != null)
        {
            sr.enabled = true;
            sr.color = new Color(0.92f, 0.92f, 0.96f, 0.52f);
        }

        if (anim != null)
        {
            anim.speed = 1f;
            anim.Play(0, -1, 0f);
        }

        geriItmeHedefleri.Clear();

        float gecenZaman = 0f;

        while (gecenZaman < chargeSuresi)
        {
            gecenZaman += Time.deltaTime;

            float oran = Mathf.Clamp01(
                gecenZaman / Mathf.Max(0.01f, chargeSuresi)
            );

            float titresim = 1f +
                Mathf.Sin(gecenZaman * 65f) * (0.04f * oran);

            transform.localScale = hedefScale * titresim;

            YavascaUzaklastir();

            yield return null;
        }

        transform.localScale = hedefScale * 1.14f;

        if (sr != null)
            sr.color = new Color(1f, 0.78f, 0.78f, 0.72f);

        SertPatlatVeHasarVer();

        float kapanisGecen = 0f;

        while (kapanisGecen < burstKapanmaSuresi)
        {
            kapanisGecen += Time.deltaTime;

            float t = Mathf.Clamp01(
                kapanisGecen / Mathf.Max(0.01f, burstKapanmaSuresi)
            );

            transform.localScale = Vector3.Lerp(
                hedefScale * 1.14f,
                hedefScale * 1.02f,
                t
            );

            if (sr != null)
            {
                float alfa = Mathf.Lerp(0.72f, 0f, t * t);

                float renk = Mathf.Lerp(0.78f, 1f, t);

                sr.color = new Color(1f, renk, renk, alfa);
            }

            yield return null;
        }

        if (sr != null)
        {
            sr.enabled = false;
            sr.color = Color.white;
        }

        transform.localScale = bazScale;

        aktifDongude = false;
        akisCoroutine = null;
    }

    private void YavascaUzaklastir()
    {
        Vector3 merkez = oyuncu != null
            ? oyuncu.position
            : transform.position;

        Collider2D[] hedefler = Physics2D.OverlapCircleAll(
            merkez,
            etkiYaricapi
        );

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col);

            if (dusman == null)
                continue;

            int id = dusman.GetInstanceID();

            // Ayný düþmanýn birden fazla collider'ý varsa
            // ayný þarj sýrasýnda tekrar iþlem yapýlmaz.
            if (!geriItmeHedefleri.Add(id))
                continue;

            Vector2 fark = (Vector2)dusman.position - (Vector2)merkez;

            Vector2 uzaklasmaYonu = fark.sqrMagnitude > 0.0001f
                ? fark.normalized
                : Vector2.right;

            Rigidbody2D rb = dusman.GetComponent<Rigidbody2D>();

            if (rb == null)
                rb = dusman.GetComponentInChildren<Rigidbody2D>();

            if (rb != null)
            {
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = uzaklasmaYonu * chargeGeriItmeHizi;
#else
                rb.velocity = uzaklasmaYonu * chargeGeriItmeHizi;
#endif
            }
            else
            {
                dusman.position +=
                    (Vector3)(uzaklasmaYonu * chargeGeriItmeHizi * Time.deltaTime);
            }
        }
    }

    private void SertPatlatVeHasarVer()
    {
        Vector3 merkez = oyuncu != null
            ? oyuncu.position
            : transform.position;

        Collider2D[] hedefler = Physics2D.OverlapCircleAll(
            merkez,
            etkiYaricapi
        );

        int taramaMaskesi = engelLayerMask.value == 0
            ? Physics2D.AllLayers
            : engelLayerMask.value;

        // Ana patlama ve domino hasarý için ayrý tekilleþtirme.
        HashSet<int> patlamaVurulanlar = new HashSet<int>();
        HashSet<int> dominoVurulanlar = new HashSet<int>();

        for (int i = 0; i < hedefler.Length; i++)
        {
            Collider2D col = hedefler[i];

            if (col == null || !col.enabled)
                continue;

            Transform dusman = DusmanKokunuBul(col);

            if (dusman == null)
                continue;

            int dusmanID = dusman.GetInstanceID();

            if (!patlamaVurulanlar.Add(dusmanID))
                continue;

            Vector2 fark = (Vector2)dusman.position - (Vector2)merkez;

            float mesafe = fark.magnitude;

            Vector2 savurmaYonu = mesafe > 0.01f
                ? fark / mesafe
                : Vector2.right;

            float yakinlikCarpani = mesafe <= etkiYaricapi * 0.45f
                ? 1.5f
                : 1.0f;

            float toplamHasar = tabanPatlamaHasari * yakinlikCarpani;

            Vector2 baslangicNoktasi =
                (Vector2)dusman.position + savurmaYonu * 0.45f;

            RaycastHit2D[] carpismalar = Physics2D.CircleCastAll(
                baslangicNoktasi,
                0.32f,
                savurmaYonu,
                carpismaKontrolMesafesi,
                taramaMaskesi
            );

            bool duvaraCarpti = false;

            float guvenliItmeMesafesi = 1.25f;

            for (int j = 0; j < carpismalar.Length; j++)
            {
                RaycastHit2D hit = carpismalar[j];

                if (hit.collider == null)
                    continue;

                Transform carpisanKok = DusmanKokunuBul(hit.collider);

                // Kendi collider'ýný veya kendi düþmanýnýn
                // diðer collider'larýný dikkate alma.
                if (carpisanKok == dusman)
                    continue;

                if (hit.collider.CompareTag("Wall") ||
                    hit.collider.name.Contains("Duvar") ||
                    hit.collider.name.Contains("Sinir"))
                {
                    toplamHasar += duvaraCarpmaHasari;

                    duvaraCarpti = true;

                    guvenliItmeMesafesi = Mathf.Max(
                        0f,
                        hit.distance - 0.15f
                    );

                    break;
                }

                if (carpisanKok != null &&
                    carpisanKok != dusman &&
                    !duvaraCarpti)
                {
                    int carpisanID = carpisanKok.GetInstanceID();

                    toplamHasar += dominoCarpmaHasari;

                    guvenliItmeMesafesi = Mathf.Max(
                        0f,
                        hit.distance - 0.1f
                    );

                    if (dominoVurulanlar.Add(carpisanID))
                    {
                        HasarVer(
                            carpisanKok,
                            AktifHasar(dominoCarpmaHasari),
                            savurmaYonu * (burstSavurmaGucu * 0.6f)
                        );
                    }

                    break;
                }
            }

            if (guvenliItmeMesafesi > 0.05f)
            {
                dusman.position +=
                    (Vector3)(savurmaYonu * guvenliItmeMesafesi);
            }

            float finalSavurma = duvaraCarpti
                ? burstSavurmaGucu * 0.25f
                : burstSavurmaGucu * yakinlikCarpani;

            HasarVer(
                dusman,
                AktifHasar(toplamHasar),
                savurmaYonu * finalSavurma
            );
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

    private void HasarVer(
        Transform hedef,
        float hasarMiktari,
        Vector2 itmeKuvveti)
    {
        if (hedef == null)
            return;

        IDamageable damageable = hedef.GetComponentInParent<IDamageable>();

        if (damageable == null)
            damageable = hedef.GetComponent<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(hasarMiktari, itmeKuvveti);
            return;
        }

        DashEnemyAI dash = hedef.GetComponentInParent<DashEnemyAI>();

        if (dash == null)
            dash = hedef.GetComponent<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(hasarMiktari, itmeKuvveti);
            return;
        }

        Enemy enemy = hedef.GetComponentInParent<Enemy>();

        if (enemy == null)
            enemy = hedef.GetComponent<Enemy>();

        if (enemy != null)
        {
            enemy.TakeDamage(hasarMiktari, itmeKuvveti);
            return;
        }

        OkcuAI okcu = hedef.GetComponentInParent<OkcuAI>();

        if (okcu == null)
            okcu = hedef.GetComponent<OkcuAI>();

        if (okcu != null)
        {
            okcu.TakeDamage(hasarMiktari);
            return;
        }

        Rigidbody2D rb = hedef.GetComponent<Rigidbody2D>();

        if (rb == null)
            rb = hedef.GetComponentInChildren<Rigidbody2D>();

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = itmeKuvveti;
#else
            rb.velocity = itmeKuvveti;
#endif
        }
    }

    public void SeviyeGuncelle(int seviye)
    {
        if (seviye <= 1)
        {
            temelBeklemeSuresi = 4.8f;
            etkiYaricapi = 3.6f;
            burstSavurmaGucu = 18.0f;
            tabanPatlamaHasari = 8f;
            duvaraCarpmaHasari = 16f;
            dominoCarpmaHasari = 11f;
        }
        else if (seviye == 2)
        {
            temelBeklemeSuresi = 4.1f;
            etkiYaricapi = 4.3f;
            burstSavurmaGucu = 21.0f;
            tabanPatlamaHasari = 13f;
            duvaraCarpmaHasari = 24f;
            dominoCarpmaHasari = 16f;
        }
        else
        {
            temelBeklemeSuresi = 3.5f;
            etkiYaricapi = 5.0f;
            burstSavurmaGucu = 24.0f;
            tabanPatlamaHasari = 18f;
            duvaraCarpmaHasari = 35f;
            dominoCarpmaHasari = 22f;
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 merkez = oyuncu != null
            ? oyuncu.position
            : transform.position;

        Gizmos.color = Color.magenta;

        Gizmos.DrawWireSphere(merkez, etkiYaricapi);
    }
}
