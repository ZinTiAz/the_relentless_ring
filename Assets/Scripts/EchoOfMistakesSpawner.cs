
using UnityEngine;

public class EchoOfMistakesSpawner : MonoBehaviour
{
    public GameObject mistakePrefab;
    public float temelBeklemeSuresi = 3.2f;
    public float minBeklemeSuresi = 1.1f;
    public float temelHasar = 18f;
    public float mesafe = 6.5f;
    public float algilamaMenzili = 9.5f;
    public int guncelSeviye = 1;

    private float sayac = 0.5f;
    private SpriteRenderer oyuncuSr;
    private PlayerMovement playerMovement;

    void Awake()
    {
        oyuncuSr =
            GetComponentInChildren<SpriteRenderer>() ??
            GetComponent<SpriteRenderer>();

        playerMovement =
            GetComponentInParent<PlayerMovement>() ??
            GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (Time.timeScale == 0f || mistakePrefab == null)
            return;

        sayac -= Time.deltaTime;

        if (sayac <= 0f)
        {
            HataFirlat();

            sayac = playerMovement != null
                ? playerMovement.HesaplaBeklemeSuresi(
                    temelBeklemeSuresi,
                    minBeklemeSuresi
                )
                : Mathf.Max(minBeklemeSuresi, temelBeklemeSuresi);
        }
    }

    void HataFirlat()
    {
        Vector2 atisYonu =
            oyuncuSr != null && oyuncuSr.flipX
                ? Vector2.left
                : Vector2.right;

        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        float enKisaMesafe = Mathf.Infinity;
        Transform enYakinDusman = null;

        Vector2 origin = transform.position;

        if (enemies != null)
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                GameObject e = enemies[i];

                if (e == null || !e.activeInHierarchy)
                    continue;

                Collider2D col =
                    e.GetComponentInChildren<Collider2D>() ??
                    e.GetComponent<Collider2D>();

                if (col == null || !col.enabled)
                    continue;

                float d = Vector2.Distance(origin, e.transform.position);

                if (d < enKisaMesafe && d <= algilamaMenzili)
                {
                    enKisaMesafe = d;
                    enYakinDusman = e.transform;
                }
            }
        }

        if (enYakinDusman != null)
        {
            Vector2 fark =
                (Vector2)enYakinDusman.position - origin;

            if (fark.sqrMagnitude > 0.0001f)
                atisYonu = fark.normalized;
        }

        GameObject mermi = Instantiate(
            mistakePrefab,
            transform.position,
            Quaternion.identity
        );

        EchoOfMistakes script =
            mermi.GetComponent<EchoOfMistakes>();

        if (script != null)
        {
            script.oyuncu = transform;
            script.playerMovement = playerMovement;
            script.firlatmaYonu = atisYonu;
            script.temelHasar = temelHasar;
            script.maksimumMesafe = mesafe;
            script.seviye = guncelSeviye;
        }
    }

    public void SeviyeGuncelle(int seviye)
    {
        guncelSeviye = Mathf.Max(1, seviye);

        if (guncelSeviye == 1)
        {
            temelBeklemeSuresi = 3.2f;
            temelHasar = 18f;
            mesafe = 6.5f;
        }
        else if (guncelSeviye == 2)
        {
            temelBeklemeSuresi = 2.7f;
            temelHasar = 28f;
            mesafe = 7.2f;
        }
        else
        {
            temelBeklemeSuresi = 2.3f;
            temelHasar = 38f;
            mesafe = 8.0f;
        }
    }
}
