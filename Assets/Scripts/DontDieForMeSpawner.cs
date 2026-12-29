
using System.Collections.Generic;
using UnityEngine;

public class DontDieForMeSpawner : MonoBehaviour
{
    public GameObject soulPrefab;
    public float temelCagirmaAraligi = 7.0f;
    public float minCagirmaAraligi = 2.5f;
    public float temelHasar = 16f;
    public float temelPatlamaHasari = 25f;
    public float omur = 5.5f;
    public int guncelSeviye = 1;

    private PlayerMovement playerMovement;
    private float sayac = 0.6f;

    void Start()
    {
        playerMovement =
            GetComponentInParent<PlayerMovement>() ??
            GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (Time.timeScale == 0f || soulPrefab == null)
            return;

        sayac -= Time.deltaTime;

        if (sayac <= 0f)
        {
            int klonSayisi = guncelSeviye >= 3 ? 2 : 1;

            RuhCagir(klonSayisi);

            sayac = playerMovement != null
                ? playerMovement.HesaplaBeklemeSuresi(
                    temelCagirmaAraligi,
                    minCagirmaAraligi
                )
                : Mathf.Max(minCagirmaAraligi, temelCagirmaAraligi);
        }
    }

    void RuhCagir(int adet)
    {
        if (adet <= 0 || soulPrefab == null)
            return;

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        if (enemies == null || enemies.Length == 0)
            return;

        List<Transform> yakinDusmanlar = new List<Transform>();

        Vector2 origin = transform.position;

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

            float mesafe = Vector2.Distance(origin, e.transform.position);

            if (mesafe <= 11f)
                yakinDusmanlar.Add(e.transform);
        }

        if (yakinDusmanlar.Count == 0)
            return;

        yakinDusmanlar.Sort(
            (a, b) =>
                DusmanOnceligi(b.gameObject).CompareTo(
                    DusmanOnceligi(a.gameObject)
                )
        );

        for (int i = 0; i < adet; i++)
        {
            Transform secilenDusman =
                yakinDusmanlar[i % yakinDusmanlar.Count];

            if (secilenDusman == null ||
                !secilenDusman.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector3 kayma = i > 0
                ? new Vector3(0.4f, -0.3f, 0f)
                : Vector3.zero;

            GameObject ruh = Instantiate(
                soulPrefab,
                secilenDusman.position + kayma,
                Quaternion.identity
            );

            DontDieForMe soulScript = ruh.GetComponent<DontDieForMe>();

            if (soulScript == null)
                continue;

            soulScript.seviye = guncelSeviye;
            soulScript.temelHasar = temelHasar;
            soulScript.temelPatlamaHasari = temelPatlamaHasari;
            soulScript.omur = omur;

            soulScript.DusmaniKopyala(secilenDusman.gameObject);
        }
    }

    int DusmanOnceligi(GameObject dusman)
    {
        if (dusman == null)
            return 0;

        if (dusman.GetComponent<TankEnemyAI>() != null)
            return 4;

        if (dusman.GetComponent<OkcuAI>() != null)
            return 3;

        if (dusman.GetComponent<DashEnemyAI>() != null)
            return 2;

        return 1;
    }

    public void SeviyeGuncelle(int seviye)
    {
        guncelSeviye = Mathf.Max(1, seviye);

        if (guncelSeviye == 1)
        {
            temelCagirmaAraligi = 7.0f;
            temelHasar = 16f;
            temelPatlamaHasari = 25f;
            omur = 5.5f;
        }
        else if (guncelSeviye == 2)
        {
            temelCagirmaAraligi = 6.0f;
            temelHasar = 24f;
            temelPatlamaHasari = 40f;
            omur = 6.0f;
        }
        else
        {
            temelCagirmaAraligi = 6.5f;
            temelHasar = 34f;
            temelPatlamaHasari = 58f;
            omur = 6.2f;
        }
    }
}
