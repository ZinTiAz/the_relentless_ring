
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EchoOfMistakes : MonoBehaviour
{
    [Header("Temel Hasar ve Menzil")]
    public float temelHasar = 18f;
    public float firlatmaHizi = 14f;
    public float donusBaslangicHizi = 8f;
    public float donusMaksHizi = 20f;
    public float maksimumMesafe = 6.5f;

    [Header("Zaman Kýrýlmasý (Tepe Noktasý)")]
    public float tepeBeklemeSuresi = 0.20f;
    public float tepePatlamaYaricapi = 1.6f;

    [HideInInspector] public Transform oyuncu;
    [HideInInspector] public PlayerMovement playerMovement;
    [HideInInspector] public Vector2 firlatmaYonu;
    [HideInInspector] public int seviye = 1;

    private enum Durum { Gidis, TepeBekleme, Donus }
    private Durum aktifDurum = Durum.Gidis;

    private Vector2 baslangicNoktasi;
    private Vector3 temelScale = Vector3.one;
    private float mevcutDonusHizi;
    private float kavisYonu = 1f;
    private bool yokEdiliyor;

    // Her düþman, gidiþ ve dönüþ aþamasýnda ayrý ayrý bir kez vurulur.
    private readonly HashSet<int> vurulanGidis = new HashSet<int>();
    private readonly HashSet<int> vurulanDonus = new HashSet<int>();

    private SpriteRenderer sr;
    private Animator anim;
    private TrailRenderer trail;
    private Coroutine vurusNabziCoroutine;

    private static Material ortakKuyrukMat;

    private readonly Color gidisRengi = new Color(0.85f, 0.75f, 1f, 1f);
    private readonly Color donusRengi = new Color(1f, 0.85f, 0.45f, 1f);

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
        baslangicNoktasi = transform.position;

        if (firlatmaYonu.sqrMagnitude < 0.0001f)
            firlatmaYonu = Vector2.right;
        else
            firlatmaYonu.Normalize();

        if (oyuncu != null && playerMovement == null)
            playerMovement = oyuncu.GetComponent<PlayerMovement>();

        kavisYonu = Random.value > 0.5f ? 1f : -1f;

        if (sr != null)
        {
            sr.color = gidisRengi;
            sr.sortingOrder = 9;
        }

        if (anim != null)
            anim.speed = 1.1f;
    }

    void TrailKurulum()
    {
        trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        trail.time = 0.24f;
        trail.startWidth = 0.55f;
        trail.endWidth = 0.05f;
        trail.numCapVertices = 2;
        trail.numCornerVertices = 2;
        trail.sortingOrder = 8;

        if (ortakKuyrukMat != null)
            trail.material = ortakKuyrukMat;

        TrailRengiAyarla(
            new Color(0.55f, 0.25f, 0.95f, 0.75f),
            new Color(0.25f, 0.1f, 0.5f, 0f)
        );
    }

    void TrailRengiAyarla(Color baslangic, Color bitis)
    {
        if (trail == null)
            return;

        Gradient grad = new Gradient();

        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(baslangic, 0f),
                new GradientColorKey(bitis, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(baslangic.a, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        trail.colorGradient = grad;
    }

    float AktifHasar(float carpan = 1f)
    {
        float ham = temelHasar * carpan;

        return playerMovement != null
            ? playerMovement.HesaplaHasar(ham)
            : ham;
    }

    void Update()
    {
        if (yokEdiliyor || Time.timeScale == 0f)
            return;

        if (aktifDurum == Durum.Gidis)
        {
            float gidilenMesafe = Vector2.Distance(
                baslangicNoktasi,
                transform.position
            );

            float oran = Mathf.Clamp01(
                gidilenMesafe / Mathf.Max(0.1f, maksimumMesafe)
            );

            float anlikHiz = Mathf.Lerp(
                firlatmaHizi,
                firlatmaHizi * 0.32f,
                oran * oran
            );

            transform.position +=
                (Vector3)(firlatmaYonu * anlikHiz * Time.deltaTime);

            if (gidilenMesafe >= Mathf.Max(0.1f, maksimumMesafe))
                StartCoroutine(TepeNoktasiSekansi());
        }
        else if (aktifDurum == Durum.Donus)
        {
            if (oyuncu == null || !oyuncu.gameObject.activeInHierarchy)
            {
                YokEt();
                return;
            }

            Vector2 hedefeVektor =
                (Vector2)oyuncu.position - (Vector2)transform.position;

            float kalanMesafe = hedefeVektor.magnitude;

            if (kalanMesafe <= 0.55f)
            {
                YokEt();
                return;
            }

            mevcutDonusHizi = Mathf.MoveTowards(
                mevcutDonusHizi,
                donusMaksHizi,
                26f * Time.deltaTime
            );

            Vector2 anaYon = hedefeVektor.normalized;
            Vector2 dikYon = Vector2.Perpendicular(anaYon) * kavisYonu;

            float kavisGucu =
                Mathf.Clamp01(kalanMesafe / Mathf.Max(0.1f, maksimumMesafe))
                * 0.35f;

            Vector2 hareketYonu =
                (anaYon + dikYon * kavisGucu).normalized;

            transform.position +=
                (Vector3)(hareketYonu * mevcutDonusHizi * Time.deltaTime);
        }
    }

    void YokEt()
    {
        if (yokEdiliyor)
            return;

        yokEdiliyor = true;

        if (trail != null)
        {
            trail.emitting = false;

            // Trail ayný GameObject üzerinde olduðu için
            // parent baðlantýsýný koparmýyoruz.
            Destroy(gameObject, Mathf.Max(0.05f, trail.time));
        }
        else
        {
            Destroy(gameObject);
        }
    }

    IEnumerator TepeNoktasiSekansi()
    {
        if (aktifDurum != Durum.Gidis || yokEdiliyor)
            yield break;

        aktifDurum = Durum.TepeBekleme;
        mevcutDonusHizi = donusBaslangicHizi;

        if (sr != null)
            sr.color = Color.white;

        transform.localScale = temelScale * 1.28f;

        float aktifTepeYaricapi =
            tepePatlamaYaricapi +
            (Mathf.Max(1, seviye) - 1) * 0.35f;

        float tepeHasari = AktifHasar(0.80f);

        Collider2D[] cevre = Physics2D.OverlapCircleAll(
            transform.position,
            aktifTepeYaricapi
        );

        HashSet<int> vurulanDusmanlar = new HashSet<int>();

        for (int i = 0; i < cevre.Length; i++)
        {
            Collider2D col = cevre[i];

            if (!GecerliDusmanCollideri(col))
                continue;

            Transform kok = col.transform.root;
            int dusmanId = kok.gameObject.GetInstanceID();

            if (!vurulanDusmanlar.Add(dusmanId))
                continue;

            HasarUygula(col, tepeHasari, 3.2f);
        }

        yield return new WaitForSeconds(
            Mathf.Max(0f, tepeBeklemeSuresi)
        );

        if (this == null || yokEdiliyor)
            yield break;

        aktifDurum = Durum.Donus;
        transform.localScale = temelScale * 1.08f;

        if (sr != null)
            sr.color = donusRengi;

        if (anim != null)
            anim.speed = 2.1f;

        TrailRengiAyarla(
            new Color(1f, 0.72f, 0.25f, 0.85f),
            new Color(0.85f, 0.15f, 0.25f, 0f)
        );
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (yokEdiliyor || !GecerliDusmanCollideri(col))
            return;

        Transform kok = col.transform.root;
        int dusmanId = kok.gameObject.GetInstanceID();

        if (aktifDurum == Durum.Gidis ||
            aktifDurum == Durum.TepeBekleme)
        {
            if (!vurulanGidis.Add(dusmanId))
                return;

            HasarUygula(col, AktifHasar(1f), 2f);
            VurusNabziBaslat();
        }
        else if (aktifDurum == Durum.Donus)
        {
            if (!vurulanDonus.Add(dusmanId))
                return;

            float yankiCarpani =
                1.25f +
                (vurulanGidis.Count * 0.15f) +
                (seviye >= 3 ? 0.20f : 0f);

            HasarUygula(
                col,
                AktifHasar(yankiCarpani),
                2.8f
            );

            VurusNabziBaslat();
        }
    }

    bool GecerliDusmanCollideri(Collider2D col)
    {
        if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
            return false;

        Transform kok = col.transform.root;

        return col.CompareTag("Enemy") || kok.CompareTag("Enemy");
    }

    void VurusNabziBaslat()
    {
        if (vurusNabziCoroutine != null)
            StopCoroutine(vurusNabziCoroutine);

        vurusNabziCoroutine = StartCoroutine(VurusNabzi());
    }

    IEnumerator VurusNabzi()
    {
        Vector3 baz = aktifDurum == Durum.Donus
            ? temelScale * 1.08f
            : temelScale;

        transform.localScale = baz * 1.18f;

        yield return new WaitForSeconds(0.06f);

        if (this != null && !yokEdiliyor)
        {
            baz = aktifDurum == Durum.Donus
                ? temelScale * 1.08f
                : temelScale;

            transform.localScale = baz;
        }

        vurusNabziCoroutine = null;
    }

    void HasarUygula(Collider2D col, float miktar, float itmeGucu)
    {
        if (col == null)
            return;

        Vector2 fark =
            (Vector2)(col.transform.position - transform.position);

        Vector2 vurusYonu = fark.sqrMagnitude > 0.0001f
            ? fark.normalized
            : Vector2.right;

        IDamageable damageable =
            col.GetComponentInParent<IDamageable>() ??
            col.GetComponent<IDamageable>();

        if (damageable != null)
        {
            damageable.TakeDamage(miktar, vurusYonu * itmeGucu);
            return;
        }

        DashEnemyAI dash =
            col.GetComponentInParent<DashEnemyAI>() ??
            col.GetComponent<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(miktar, vurusYonu * itmeGucu);
            return;
        }

        Enemy yarasa =
            col.GetComponentInParent<Enemy>() ??
            col.GetComponent<Enemy>();

        if (yarasa != null)
        {
            yarasa.TakeDamage(miktar, vurusYonu * itmeGucu);
            return;
        }

        OkcuAI okcu =
            col.GetComponentInParent<OkcuAI>() ??
            col.GetComponent<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(miktar);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        float yaricap =
            tepePatlamaYaricapi +
            (Mathf.Max(1, seviye) - 1) * 0.35f;

        Gizmos.DrawWireSphere(transform.position, yaricap);
    }
}
