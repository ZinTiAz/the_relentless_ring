
using UnityEngine;

public class HystericCleaveSpawner : MonoBehaviour
{
    [Header("Portal Yetenek Ayarlarý")]
    public GameObject cleavePrefab;
    public float temelBeklemeSuresi = 5.5f;
    public float minBeklemeSuresi = 2.0f;
    public float vurusHasari = 24f;
    public float portalOmru = 2.6f;
    public int aktifSeviye = 1;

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
        if (Time.timeScale == 0f || cleavePrefab == null)
            return;

        sayac -= Time.deltaTime;

        if (sayac <= 0f)
        {
            PortallariAc();

            sayac = playerMovement != null
                ? playerMovement.HesaplaBeklemeSuresi(
                    temelBeklemeSuresi,
                    minBeklemeSuresi)
                : Mathf.Max(minBeklemeSuresi, temelBeklemeSuresi);
        }
    }

    void PortallariAc()
    {
        float bakisYonu =
            oyuncuSr != null && oyuncuSr.flipX ? -1f : 1f;

        TekPortalOlustur(bakisYonu, false);

        if (aktifSeviye >= 3)
            TekPortalOlustur(-bakisYonu, true);
    }

    void TekPortalOlustur(float yon, bool tersYonMu)
    {
        Vector3 spawnPos = transform.position +
            new Vector3(yon * 1.55f, -0.15f, 0f);

        GameObject cleave = Instantiate(
            cleavePrefab,
            spawnPos,
            Quaternion.identity);

        if (aktifSeviye >= 2)
            cleave.transform.localScale *= 1.15f;

        HystericCleave hc =
            cleave.GetComponent<HystericCleave>();

        if (hc == null)
        {
            Destroy(cleave);
            return;
        }

        hc.toplamOmur = portalOmru;

        if (aktifSeviye >= 2)
        {
            hc.vurmaMenzili *= 1.15f;
            hc.alanYuksekligi *= 1.12f;
        }

        hc.Kurulum(
            transform,
            yon,
            vurusHasari,
            tersYonMu,
            playerMovement);
    }

    public void SeviyeGuncelle(int seviye)
    {
        aktifSeviye = Mathf.Max(1, seviye);

        if (aktifSeviye == 1)
        {
            vurusHasari = 24f;
            portalOmru = 2.6f;
            temelBeklemeSuresi = 5.5f;
        }
        else if (aktifSeviye == 2)
        {
            vurusHasari = 38f;
            portalOmru = 2.9f;
            temelBeklemeSuresi = 5.0f;
        }
        else
        {
            vurusHasari = 54f;
            portalOmru = 3.2f;
            temelBeklemeSuresi = 4.8f;
        }
    }
}
