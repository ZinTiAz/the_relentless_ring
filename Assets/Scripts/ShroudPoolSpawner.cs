
using System.Collections.Generic;
using UnityEngine;

public class ShroudPoolSpawner : MonoBehaviour
{
    public GameObject poolPrefab;
    public float temelBeklemeSuresi = 5.2f;
    public float minBeklemeSuresi = 1.8f;
    public float olusmaMenzili = 7.5f;
    public int guncelSeviye = 1;

    private PlayerMovement playerMovement;
    private float sayac = 0.5f;

    private class HedefAdayi
    {
        public Transform hedef;
        public int kalabalikSkoru;

        public HedefAdayi(Transform hedef, int skor)
        {
            this.hedef = hedef;
            kalabalikSkoru = skor;
        }
    }

    void Start()
    {
        playerMovement =
            GetComponentInParent<PlayerMovement>() ??
            GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (Time.timeScale == 0f || poolPrefab == null)
            return;

        sayac -= Time.deltaTime;

        if (sayac <= 0f)
        {
            int havuzSayisi = guncelSeviye >= 3 ? 2 : 1;

            HavuzlariOlustur(havuzSayisi);

            sayac = playerMovement != null
                ? playerMovement.HesaplaBeklemeSuresi(
                    temelBeklemeSuresi,
                    minBeklemeSuresi)
                : Mathf.Max(minBeklemeSuresi, temelBeklemeSuresi);
        }
    }

    void HavuzlariOlustur(int adet)
    {
        GameObject[] dusmanlar =
            GameObject.FindGameObjectsWithTag("Enemy");

        List<Transform> adaylar = new List<Transform>();
        List<HedefAdayi> puanliAdaylar = new List<HedefAdayi>();

        Vector2 origin = transform.position;

        if (dusmanlar != null)
        {
            for (int i = 0; i < dusmanlar.Length; i++)
            {
                GameObject dusman = dusmanlar[i];

                if (dusman == null || !dusman.activeInHierarchy)
                    continue;

                Collider2D[] colliders =
                    dusman.GetComponentsInChildren<Collider2D>();

                bool aktifColliderVar = false;

                for (int j = 0; j < colliders.Length; j++)
                {
                    if (colliders[j] != null &&
                        colliders[j].enabled &&
                        colliders[j].gameObject.activeInHierarchy)
                    {
                        aktifColliderVar = true;
                        break;
                    }
                }

                if (!aktifColliderVar)
                    continue;

                if (Vector2.Distance(origin, dusman.transform.position) > olusmaMenzili)
                    continue;

                adaylar.Add(dusman.transform);
            }
        }

        // Önce bütün adaylarýn kalabalýk skorlarý hesaplanýr.
        // Böylece Sort sýrasýnda liste tekrar okunmaz.
        for (int i = 0; i < adaylar.Count; i++)
        {
            int skor = YakindakiDusmanSayisi(
                adaylar[i].position,
                adaylar,
                2.5f);

            puanliAdaylar.Add(
                new HedefAdayi(adaylar[i], skor));
        }

        puanliAdaylar.Sort((a, b) =>
        {
            return b.kalabalikSkoru.CompareTo(a.kalabalikSkoru);
        });

        for (int i = 0; i < adet; i++)
        {
            Vector3 spawnPos;

            if (i < puanliAdaylar.Count &&
                puanliAdaylar[i].hedef != null)
            {
                Vector2 inceKayma =
                    Random.insideUnitCircle * 0.4f;

                Vector3 hedefPozisyon =
                    puanliAdaylar[i].hedef.position;

                spawnPos = new Vector3(
                    hedefPozisyon.x + inceKayma.x,
                    hedefPozisyon.y + inceKayma.y,
                    0f);
            }
            else
            {
                Vector2 rastgeleNokta =
                    Random.insideUnitCircle * 3.5f;

                spawnPos = new Vector3(
                    origin.x + rastgeleNokta.x,
                    origin.y + rastgeleNokta.y,
                    0f);
            }

            GameObject yeniHavuz =
                Instantiate(poolPrefab, spawnPos, Quaternion.identity);

            ShroudPool sp = yeniHavuz.GetComponent<ShroudPool>();

            if (sp != null)
                sp.SeviyeGuncelle(guncelSeviye, playerMovement);
        }
    }

    int YakindakiDusmanSayisi(
        Vector3 merkez,
        List<Transform> liste,
        float cap)
    {
        int sayac = 0;
        float capSqr = cap * cap;

        for (int i = 0; i < liste.Count; i++)
        {
            Transform t = liste[i];

            if (t != null &&
                ((Vector2)t.position - (Vector2)merkez).sqrMagnitude <= capSqr)
            {
                sayac++;
            }
        }

        return sayac;
    }

    public void SeviyeGuncelle(int seviye)
    {
        guncelSeviye = Mathf.Max(1, seviye);

        if (guncelSeviye == 1)
            temelBeklemeSuresi = 5.2f;
        else if (guncelSeviye == 2)
            temelBeklemeSuresi = 4.8f;
        else
            temelBeklemeSuresi = 5.0f;
    }
}
