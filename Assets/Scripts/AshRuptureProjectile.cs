
using System.Collections;
using UnityEngine;

public class AshRuptureProjectile : MonoBehaviour
{
    [Header("Patlama Süresi ve Yanık Ayarları")]
    public float patlamaGorselSuresi = 0.85f;
    public float kozYanigiHasarOrani = 0.25f;
    public float maksUcusSuresi = 2.5f;

    private float hasar;
    private float patlamaYaricapi;
    private float savurmaGucu;

    private Vector2 hedefYonu;
    private float ucusHizi;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private TrailRenderer trail;
    private Collider2D projCol;

    private bool patladi = false;
    private float ucusSuresi = 0f;

    private Vector3 baslangicScale = Vector3.one;

    private static Material ortakKuyrukMat;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        projCol = GetComponent<Collider2D>();

        baslangicScale = transform.localScale;

        if (Mathf.Approximately(baslangicScale.x, 0f) ||
            Mathf.Approximately(baslangicScale.y, 0f))
        {
            baslangicScale = Vector3.one;
        }

        if (Mathf.Approximately(baslangicScale.z, 0f))
            baslangicScale.z = 1f;

        if (ortakKuyrukMat == null)
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
                ortakKuyrukMat = new Material(shader);
        }

        TrailKurulum();
    }

    private void TrailKurulum()
    {
        trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        trail.time = 0.25f;
        trail.startWidth = 0.45f;
        trail.endWidth = 0.05f;
        trail.numCapVertices = 2;
        trail.numCornerVertices = 2;
        trail.sortingOrder = 9;

        if (ortakKuyrukMat != null)
            trail.sharedMaterial = ortakKuyrukMat;

        Gradient grad = new Gradient();

        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(
                    new Color(0.95f, 0.35f, 0.12f), 0f
                ),
                new GradientColorKey(
                    new Color(0.22f, 0.20f, 0.22f), 1f
                )
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.75f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        trail.colorGradient = grad;
    }

    public void Baslat(
        Vector2 yon,
        float hiz,
        float hsr,
        float yaricap,
        float savurma)
    {
        hedefYonu = yon.sqrMagnitude > 0.0001f
            ? yon.normalized
            : Vector2.right;

        ucusHizi = Mathf.Max(0f, hiz);
        hasar = Mathf.Max(0f, hsr);
        patlamaYaricapi = Mathf.Max(0.1f, yaricap);
        savurmaGucu = Mathf.Max(0f, savurma);

        baslangicScale = transform.localScale;

        if (sr != null)
            sr.sortingOrder = 10;

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = hedefYonu * ucusHizi;
#else
            rb.velocity = hedefYonu * ucusHizi;
#endif
        }

        Invoke(
            nameof(Patlat),
            Mathf.Max(0.1f, maksUcusSuresi)
        );
    }

    private void Update()
    {
        if (patladi)
            return;

        ucusSuresi += Time.deltaTime;

        float nabiz =
            1f + Mathf.Sin(ucusSuresi * 18f) * 0.08f;

        transform.localScale = baslangicScale * nabiz;

        transform.Rotate(
            0f,
            0f,
            180f * Time.deltaTime
        );
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (patladi || collision == null)
            return;

        if (!collision.enabled)
            return;

        if (collision.CompareTag("Enemy"))
        {
            Patlat();
        }
        else if (collision.CompareTag("Wall") &&
                 ucusSuresi > 0.06f)
        {
            Patlat();
        }
    }

    private void Patlat()
    {
        if (patladi)
            return;

        patladi = true;

        CancelInvoke(nameof(Patlat));

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector2.zero;
#else
            rb.velocity = Vector2.zero;
#endif
            rb.simulated = false;
        }

        if (projCol != null)
            projCol.enabled = false;

        // Kuyruk emisyonunu kapat.
        // TrailRenderer aynı nesnede kalır ve kendi süresince silinir.
        if (trail != null)
            trail.emitting = false;

        transform.rotation = Quaternion.identity;

        float hedefScale = patlamaYaricapi * 2.1f;

        if (sr != null && sr.sprite != null)
        {
            float spriteBirimGenisligi =
                sr.sprite.rect.width / sr.sprite.pixelsPerUnit;

            if (spriteBirimGenisligi > 0.01f)
            {
                hedefScale =
                    (patlamaYaricapi * 2f) /
                    spriteBirimGenisligi;
            }

            sr.sortingOrder = 11;
        }

        if (anim != null)
        {
            anim.enabled = true;
            anim.SetTrigger("Explode");
        }

        AlanHasariUygula(hasar, savurmaGucu);

        StartCoroutine(
            PatlamaVeKozYanigi(hedefScale)
        );
    }

    private IEnumerator PatlamaVeKozYanigi(float hedefScale)
    {
        Vector3 baslangic = transform.localScale;

        Vector3 bitis = new Vector3(
            hedefScale,
            hedefScale,
            baslangicScale.z
        );

        float gecen = 0f;

        bool ilkKozVurdu = false;
        bool ikinciKozVurdu = false;

        float sure = Mathf.Max(0.05f, patlamaGorselSuresi);

        while (gecen < sure)
        {
            gecen += Time.deltaTime;

            float oran = Mathf.Clamp01(gecen / sure);

            float genislemeEgrisi = oran < 0.25f
                ? Mathf.Lerp(0.4f, 0.92f, oran / 0.25f)
                : Mathf.Lerp(
                    0.92f,
                    1.08f,
                    (oran - 0.25f) / 0.75f
                );

            transform.localScale = Vector3.Lerp(
                baslangic,
                bitis,
                genislemeEgrisi
            );

            if (sr != null)
            {
                float alfa = oran < 0.6f
                    ? 0.88f
                    : Mathf.Lerp(
                        0.88f,
                        0f,
                        (oran - 0.6f) / 0.4f
                    );

                sr.color = new Color(1f, 1f, 1f, alfa);
            }

            if (!ilkKozVurdu && oran >= 0.42f)
            {
                ilkKozVurdu = true;

                AlanHasariUygula(
                    hasar * kozYanigiHasarOrani,
                    0.5f
                );
            }

            if (!ikinciKozVurdu && oran >= 0.75f)
            {
                ikinciKozVurdu = true;

                AlanHasariUygula(
                    hasar * kozYanigiHasarOrani,
                    0.5f
                );
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private void AlanHasariUygula(
        float miktar,
        float itmeGucu)
    {
        Collider2D[] vurulanlar =
            Physics2D.OverlapCircleAll(
                transform.position,
                patlamaYaricapi
            );

        for (int i = 0; i < vurulanlar.Length; i++)
        {
            Collider2D col = vurulanlar[i];

            if (col == null ||
                !col.enabled ||
                !col.CompareTag("Enemy"))
            {
                continue;
            }

            Vector2 fark =
                (Vector2)(col.transform.position -
                          transform.position);

            Vector2 savurmaYonu =
                fark.sqrMagnitude > 0.0001f
                    ? fark.normalized
                    : Vector2.up;

            Vector2 savurmaKuvveti =
                savurmaYonu * itmeGucu;

            IDamageable damageable =
                col.GetComponentInParent<IDamageable>();

            if (damageable == null)
                damageable = col.GetComponent<IDamageable>();

            if (damageable != null)
            {
                damageable.TakeDamage(
                    miktar,
                    savurmaKuvveti
                );

                continue;
            }

            Enemy enemy =
                col.GetComponentInParent<Enemy>();

            if (enemy == null)
                enemy = col.GetComponent<Enemy>();

            if (enemy != null)
            {
                enemy.TakeDamage(
                    miktar,
                    savurmaKuvveti
                );

                continue;
            }

            DashEnemyAI dash =
                col.GetComponentInParent<DashEnemyAI>();

            if (dash == null)
                dash = col.GetComponent<DashEnemyAI>();

            if (dash != null)
            {
                dash.TakeDamage(
                    miktar,
                    savurmaKuvveti
                );

                continue;
            }

            OkcuAI okcu =
                col.GetComponentInParent<OkcuAI>();

            if (okcu == null)
                okcu = col.GetComponent<OkcuAI>();

            if (okcu != null)
                okcu.TakeDamage(miktar);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            patlamaYaricapi
        );
    }
}
