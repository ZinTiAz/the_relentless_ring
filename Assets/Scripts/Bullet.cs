
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Bullet : MonoBehaviour
{
    public float damage = 10f;
    public float omur = 3.0f;

    [Header("Tema - Kül ve Kan Renkleri")]
    public bool otomatikKuyrukEkle = true;

    public Color cekirdekRengi =
        new Color32(224, 91, 75, 255);

    public Color kuyrukRengi =
        new Color32(105, 22, 38, 190);

    public float kuyrukSuresi = 0.16f;
    public float kuyrukKalinligi = 0.15f;
    public bool carpmaEfektiOlustur = true;

    [Header("Ses Ayarlarý")]
    [SerializeField, Range(0f, 1f)]
    private float enemyHitSoundVolume = 0.7f;

    private float dogumZamani;
    private bool carpti;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private TrailRenderer trail;
    private PlayerMovement ownerPlayer;

    private static Material ortakMermiMat;

    private void Start()
    {
        dogumZamani = Time.time;
        ownerPlayer = FindFirstObjectByType<PlayerMovement>();

        TryGetComponent(out rb);

        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr == null)
            TryGetComponent(out sr);

        if (ortakMermiMat == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s != null)
                ortakMermiMat = new Material(s);
        }

        if (sr != null)
            sr.color = cekirdekRengi;

        if (otomatikKuyrukEkle)
        {
            if (!TryGetComponent(out trail))
                trail = gameObject.AddComponent<TrailRenderer>();

            trail.time = Mathf.Max(0.01f, kuyrukSuresi);
            trail.minVertexDistance = 0.03f;

            trail.startWidth = kuyrukKalinligi;
            trail.endWidth = 0.01f;

            trail.numCapVertices = 3;
            trail.numCornerVertices = 3;

            trail.startColor = kuyrukRengi;

            trail.endColor = new Color(
                kuyrukRengi.r,
                kuyrukRengi.g,
                kuyrukRengi.b,
                0f
            );

            if (ortakMermiMat != null)
                trail.material = ortakMermiMat;
        }

        Destroy(gameObject, Mathf.Max(0.05f, omur));
    }

    private void Update()
    {
        if (carpti || rb == null)
            return;

#if UNITY_6000_0_OR_NEWER
        Vector2 hiz = rb.linearVelocity;
#else
        Vector2 hiz = rb.velocity;
#endif

        if (hiz.sqrMagnitude > 0.01f)
        {
            float aci = Mathf.Atan2(hiz.y, hiz.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, aci);
        }
    }

    private static bool IsEnemyCollider(Collider2D other)
    {
        if (other == null)
            return false;

        Transform current = other.transform;

        while (current != null)
        {
            if (current.CompareTag("Enemy"))
                return true;

            current = current.parent;
        }

        return false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (carpti || other == null || !other.enabled)
            return;

        if (IsEnemyCollider(other))
        {
            IDamageable damageable =
                other.GetComponentInParent<IDamageable>();

            if (damageable == null)
                other.TryGetComponent(out damageable);

            carpti = true;

            Vector2 knockbackDir = Vector2.zero;

            if (rb != null)
            {
#if UNITY_6000_0_OR_NEWER
                knockbackDir = rb.linearVelocity.normalized;
#else
                knockbackDir = rb.velocity.normalized;
#endif
            }

            if (damageable != null)
            {
                damageable.TakeDamage(damage, knockbackDir);

                if (ownerPlayer != null)
                    ownerPlayer.CanCalmaUygula(damage);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(
                    "ates_isabet",
                    enemyHitSoundVolume
                );
            }

            CarpmaEfektiVeYokEt(transform.position, true);
        }
        else if (other.CompareTag("Wall") || other.CompareTag("Ground"))
        {
            if (Time.time - dogumZamani < 0.08f)
                return;

            carpti = true;
            CarpmaEfektiVeYokEt(transform.position, false);
        }
    }

    private void CarpmaEfektiVeYokEt(
        Vector3 nokta,
        bool dusmanaCarpti)
    {
        if (carpmaEfektiOlustur)
        {
            GameObject flashObj = new("MermiCarpmaEfekti");
            flashObj.transform.position = nokta;

            MermiCarpmaHalkasi halka =
                flashObj.AddComponent<MermiCarpmaHalkasi>();

            halka.renk = dusmanaCarpti
                ? new Color32(218, 48, 66, 230)
                : new Color32(126, 83, 77, 180);

            halka.maksBoyut = dusmanaCarpti ? 0.55f : 0.38f;
            halka.sure = 0.16f;
        }

        if (trail != null)
        {
            trail.emitting = false;
            trail.transform.SetParent(null);
            Destroy(trail.gameObject, Mathf.Max(0.05f, trail.time));
            trail = null;
        }

        Destroy(gameObject);
    }
}

public class MermiCarpmaHalkasi : MonoBehaviour
{
    public Color renk =
        new Color32(218, 48, 66, 230);

    public float maksBoyut = 0.5f;
    public float sure = 0.16f;

    private float gecen;
    private LineRenderer lr;

    private static Material ortakHalkaMat;

    private void Awake()
    {
        lr = gameObject.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;

        const int segment = 20;

        lr.positionCount = segment;
        lr.startWidth = 0.06f;
        lr.endWidth = 0.02f;

        if (ortakHalkaMat == null)
        {
            Shader s = Shader.Find("Sprites/Default");

            if (s != null)
                ortakHalkaMat = new Material(s);
        }

        if (ortakHalkaMat != null)
            lr.material = ortakHalkaMat;

        for (int i = 0; i < segment; i++)
        {
            float rad = (i / (float)segment) * Mathf.PI * 2f;

            lr.SetPosition(i, new Vector3(
                Mathf.Cos(rad),
                Mathf.Sin(rad),
                0f
            ));
        }

        transform.localScale = new Vector3(0.06f, 0.06f, 1f);
    }

    private void Update()
    {
        gecen += Time.deltaTime;

        float t = Mathf.Clamp01(
            gecen / Mathf.Max(0.01f, sure)
        );

        float yaricap = Mathf.Lerp(
            0.06f,
            maksBoyut,
            1f - Mathf.Pow(1f - t, 2f)
        );

        transform.localScale = new Vector3(
            yaricap,
            yaricap,
            1f
        );

        Color anlik = renk;
        anlik.a = Mathf.Lerp(renk.a, 0f, t);

        if (lr != null)
        {
            lr.startColor = anlik;
            lr.endColor = anlik;
        }

        if (gecen >= sure)
            Destroy(gameObject);
    }
}
