
using System.Collections.Generic;
using UnityEngine;

public class EndOfTheRoadSpawner : MonoBehaviour
{
    public GameObject projectilePrefab;

    public float temelAtisAraligi = 4.2f;
    public float minAtisAraligi = 1.4f;
    public float temelHasar = 30f;
    public float menzil = 12f;

    public int guncelSeviye = 1;

    private float sayac = 0.5f;

    private SpriteRenderer oyuncuSr;
    private PlayerMovement playerMovement;

    private void Awake()
    {
        oyuncuSr = GetComponentInChildren<SpriteRenderer>()
            ?? GetComponent<SpriteRenderer>();

        playerMovement = GetComponentInParent<PlayerMovement>()
            ?? GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || projectilePrefab == null)
            return;

        sayac -= Time.deltaTime;

        if (sayac <= 0f)
        {
            YoluTemizle();

            sayac = playerMovement != null
                ? playerMovement.HesaplaBeklemeSuresi(
                    temelAtisAraligi,
                    minAtisAraligi
                )
                : Mathf.Max(minAtisAraligi, temelAtisAraligi);
        }
    }

    private void YoluTemizle()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        List<Transform> canlilar = new List<Transform>();

        Vector2 origin = transform.position;

        if (enemies != null)
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                GameObject e = enemies[i];

                if (e == null || !e.activeInHierarchy)
                    continue;

                Collider2D c = e.GetComponentInChildren<Collider2D>()
                    ?? e.GetComponent<Collider2D>();

                if (c != null &&
                    c.enabled &&
                    Vector2.Distance(origin, e.transform.position) <= menzil)
                {
                    canlilar.Add(e.transform);
                }
            }
        }

        Vector2 anaYon;

        if (canlilar.Count > 0)
        {
            Transform enIyiHedef = canlilar[0];

            float enYuksekSkor = -Mathf.Infinity;

            for (int i = 0; i < canlilar.Count; i++)
            {
                Transform aday = canlilar[i];

                Vector2 farkAday = (Vector2)aday.position - origin;

                if (farkAday.sqrMagnitude < 0.0001f)
                    continue;

                Vector2 hatYonu = farkAday.normalized;

                int hatUzerindekiDusman = 0;

                for (int j = 0; j < canlilar.Count; j++)
                {
                    Vector2 fark = (Vector2)canlilar[j].position - origin;

                    float ileriMesafe = Vector2.Dot(fark, hatYonu);

                    if (ileriMesafe > 0f && ileriMesafe <= menzil)
                    {
                        float dikMesafe = Mathf.Abs(
                            fark.x * hatYonu.y - fark.y * hatYonu.x
                        );

                        if (dikMesafe <= 1.2f)
                            hatUzerindekiDusman++;
                    }
                }

                float mesafe = farkAday.magnitude;

                float skor =
                    (hatUzerindekiDusman * 3.5f) - (mesafe * 0.4f);

                if (skor > enYuksekSkor)
                {
                    enYuksekSkor = skor;
                    enIyiHedef = aday;
                }
            }

            Vector2 sonFark =
                (Vector2)enIyiHedef.position - origin;

            anaYon = sonFark.sqrMagnitude > 0.0001f
                ? sonFark.normalized
                : Vector2.right;
        }
        else
        {
            anaYon = oyuncuSr != null && oyuncuSr.flipX
                ? Vector2.left
                : Vector2.right;
        }

        float aktifHasar = playerMovement != null
            ? playerMovement.HesaplaHasar(temelHasar)
            : temelHasar;

        if (guncelSeviye >= 3)
        {
            TekIsinFirlat(
                Quaternion.Euler(0f, 0f, -6f) * anaYon,
                1.12f,
                aktifHasar
            );

            TekIsinFirlat(
                Quaternion.Euler(0f, 0f, 6f) * anaYon,
                1.12f,
                aktifHasar
            );
        }
        else if (guncelSeviye == 2)
        {
            TekIsinFirlat(anaYon, 1.12f, aktifHasar);
        }
        else
        {
            TekIsinFirlat(anaYon, 1.0f, aktifHasar);
        }
    }

    private void TekIsinFirlat(
        Vector2 yon,
        float olcekCarpani,
        float mermiHasari)
    {
        GameObject mermi = Instantiate(
            projectilePrefab,
            transform.position,
            Quaternion.identity
        );

        mermi.transform.localScale *= olcekCarpani;

        EndOfTheRoadProjectile projScript =
            mermi.GetComponent<EndOfTheRoadProjectile>();

        if (projScript != null)
        {
            projScript.Firlat(yon, mermiHasari);
        }
        else
        {
            Debug.LogError(
                "EndOfTheRoadProjectile prefabýnda EndOfTheRoadProjectile scripti bulunamadý!",
                mermi
            );

            Destroy(mermi);
        }
    }

    public void SeviyeGuncelle(int seviye)
    {
        guncelSeviye = Mathf.Max(1, seviye);

        if (guncelSeviye == 1)
        {
            temelAtisAraligi = 4.2f;
            temelHasar = 30f;
        }
        else if (guncelSeviye == 2)
        {
            temelAtisAraligi = 3.6f;
            temelHasar = 44f;
        }
        else
        {
            temelAtisAraligi = 3.2f;
            temelHasar = 58f;
        }
    }
}
