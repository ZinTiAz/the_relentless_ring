
using UnityEngine;

public class AshRupture : MonoBehaviour
{
    [Header("Prefab & Hýz")]
    public GameObject mermiPrefab;
    public float mermiHizi = 9.5f;

    [Header("Yetenek Ayarlarý")]
    public float temelBeklemeSuresi = 3.2f;
    public float minBeklemeSuresi = 1.1f;
    public float patlamaYaricapi = 3.2f;
    public float temelHasar = 25f;
    public float savurmaGucu = 4.2f;
    public float algilamaMenzili = 12.5f;

    [HideInInspector] public Transform oyuncu;

    private PlayerMovement playerMovement;
    private float sayac;

    private void Start()
    {
        BulOyuncu();
        sayac = 0.6f;
    }

    private void Update()
    {
        if (oyuncu == null)
        {
            BulOyuncu();

            if (oyuncu == null)
                return;
        }

        transform.position = oyuncu.position;

        sayac -= Time.deltaTime;

        if (sayac > 0f)
            return;

        Transform hedef = EnUygunHedefiBul();

        if (hedef != null)
        {
            Firlat(hedef.position);

            sayac = playerMovement != null
                ? playerMovement.HesaplaBeklemeSuresi(
                    temelBeklemeSuresi,
                    minBeklemeSuresi
                )
                : Mathf.Max(minBeklemeSuresi, temelBeklemeSuresi);
        }
        else
        {
            sayac = 0.25f;
        }
    }

    private void BulOyuncu()
    {
        GameObject p = null;

        try
        {
            p = GameObject.FindGameObjectWithTag("Player");
        }
        catch (UnityException)
        {
            Debug.LogWarning("AshRupture: Player etiketi tanýmlanmamýþ.");
            return;
        }

        if (p != null)
        {
            oyuncu = p.transform;
            playerMovement = p.GetComponent<PlayerMovement>();
        }
    }

    private Transform EnUygunHedefiBul()
    {
        GameObject[] dusmanlar;

        try
        {
            dusmanlar = GameObject.FindGameObjectsWithTag("Enemy");
        }
        catch (UnityException)
        {
            Debug.LogWarning("AshRupture: Enemy etiketi tanýmlanmamýþ.");
            return null;
        }

        if (dusmanlar == null || dusmanlar.Length == 0)
            return null;

        Transform enIyiHedef = null;
        float enYuksekSkor = -Mathf.Infinity;

        float kalabalikYaricapiSqr =
            (patlamaYaricapi * 0.85f) *
            (patlamaYaricapi * 0.85f);

        float algilamaMenziliSqr =
            algilamaMenzili * algilamaMenzili;

        Vector2 origin = transform.position;

        for (int i = 0; i < dusmanlar.Length; i++)
        {
            GameObject dusman = dusmanlar[i];

            if (dusman == null || !dusman.activeInHierarchy)
                continue;

            Collider2D col =
                dusman.GetComponentInChildren<Collider2D>();

            if (col == null || !col.enabled)
                col = dusman.GetComponent<Collider2D>();

            if (col == null || !col.enabled)
                continue;

            Vector2 dusmanPozisyonu = dusman.transform.position;

            float mesafeSqr =
                (dusmanPozisyonu - origin).sqrMagnitude;

            if (mesafeSqr > algilamaMenziliSqr)
                continue;

            int yakinKalabalik = 0;

            for (int j = 0; j < dusmanlar.Length; j++)
            {
                GameObject diger = dusmanlar[j];

                if (diger == null || !diger.activeInHierarchy)
                    continue;

                float farkSqr =
                    ((Vector2)diger.transform.position -
                     dusmanPozisyonu).sqrMagnitude;

                if (farkSqr <= kalabalikYaricapiSqr)
                    yakinKalabalik++;
            }

            float mesafe = Mathf.Sqrt(mesafeSqr);

            float skor = (yakinKalabalik * 4.5f) - mesafe;

            if (skor > enYuksekSkor)
            {
                enYuksekSkor = skor;
                enIyiHedef = dusman.transform;
            }
        }

        return enIyiHedef;
    }

    private void Firlat(Vector3 hedefPozisyonu)
    {
        if (mermiPrefab == null)
            return;

        Vector2 fark =
            (Vector2)(hedefPozisyonu - transform.position);

        Vector2 firlatmaYonu =
            fark.sqrMagnitude > 0.0001f
                ? fark.normalized
                : Vector2.right;

        float aktifHasar = playerMovement != null
            ? playerMovement.HesaplaHasar(temelHasar)
            : temelHasar;

        GameObject mermi = Instantiate(
            mermiPrefab,
            transform.position,
            Quaternion.identity
        );

        AshRuptureProjectile projectileScript =
            mermi.GetComponent<AshRuptureProjectile>();

        if (projectileScript != null)
        {
            projectileScript.Baslat(
                firlatmaYonu,
                mermiHizi,
                aktifHasar,
                patlamaYaricapi,
                savurmaGucu
            );
        }
        else
        {
            Debug.LogError(
                "AshRupture: Mermi prefabýnda " +
                "AshRuptureProjectile scripti bulunamadý.",
                mermi
            );

            Destroy(mermi);
        }
    }

    public void SeviyeGuncelle(int seviye)
    {
        BulOyuncu();

        if (seviye <= 1)
        {
            temelHasar = 25f;
            patlamaYaricapi = 3.2f;
            temelBeklemeSuresi = 3.2f;
            savurmaGucu = 4.2f;
        }
        else if (seviye == 2)
        {
            temelHasar = 42f;
            patlamaYaricapi = 3.9f;
            temelBeklemeSuresi = 2.7f;
            savurmaGucu = 5.0f;
        }
        else
        {
            temelHasar = 62f;
            patlamaYaricapi = 4.5f;
            temelBeklemeSuresi = 2.3f;
            savurmaGucu = 5.8f;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.45f, 0.15f, 0.45f);

        Gizmos.DrawWireSphere(
            transform.position,
            algilamaMenzili
        );
    }
}
