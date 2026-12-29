
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GallowsSpikeSpawner : MonoBehaviour
{
    [Header("Yetenek Ayarlarý")]
    public GameObject spikePrefab;
    public float temelBeklemeSuresi = 2.8f;
    public float minBeklemeSuresi = 1.0f;
    public float menzil = 9.5f;
    public float temelHasar = 45f;
    public int kazikSayisi = 1;

    [HideInInspector] public Transform oyuncu;

    private PlayerMovement playerMovement;
    private float sayac;

    private void Start()
    {
        OyuncuyuBul();
        sayac = 0.5f;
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
    }

    private void Update()
    {
        if (Time.timeScale == 0f || spikePrefab == null)
            return;

        if (oyuncu == null)
        {
            OyuncuyuBul();

            if (oyuncu == null)
                return;
        }

        transform.position = oyuncu.position;

        sayac -= Time.deltaTime;

        if (sayac <= 0f)
        {
            List<Transform> hedefler = HedefleriSec(kazikSayisi);

            if (hedefler.Count > 0)
            {
                StartCoroutine(KaziklariIndir(hedefler));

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
    }

    private List<Transform> HedefleriSec(int adet)
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        List<Transform> gecerliDusmanlar = new List<Transform>();

        if (enemies != null)
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                GameObject enemy = enemies[i];

                if (enemy == null || !enemy.activeInHierarchy)
                    continue;

                Collider2D col = enemy.GetComponentInChildren<Collider2D>()
                    ?? enemy.GetComponent<Collider2D>();

                if (col == null || !col.enabled)
                    continue;

                float dist = Vector2.Distance(
                    oyuncu.position,
                    enemy.transform.position
                );

                if (dist <= menzil)
                    gecerliDusmanlar.Add(enemy.transform);
            }
        }

        gecerliDusmanlar.Sort((a, b) =>
        {
            float skorA =
                HedefOncelikSkoru(a.gameObject) +
                Vector2.Distance(oyuncu.position, a.position) * 0.5f;

            float skorB =
                HedefOncelikSkoru(b.gameObject) +
                Vector2.Distance(oyuncu.position, b.position) * 0.5f;

            return skorB.CompareTo(skorA);
        });

        List<Transform> secilenler = new List<Transform>();

        int secilecekAdet = Mathf.Min(
            Mathf.Max(0, adet),
            gecerliDusmanlar.Count
        );

        for (int i = 0; i < secilecekAdet; i++)
            secilenler.Add(gecerliDusmanlar[i]);

        return secilenler;
    }

    private float HedefOncelikSkoru(GameObject dusman)
    {
        if (dusman == null)
            return 0f;

        if (dusman.GetComponent<FinalBossAI>() != null ||
            dusman.GetComponent<MiniBossAI>() != null)
        {
            return 10f;
        }

        if (dusman.GetComponent<TankEnemyAI>() != null)
            return 6f;

        if (dusman.GetComponent<OkcuAI>() != null)
            return 4f;

        return 1f;
    }

    private IEnumerator KaziklariIndir(List<Transform> hedefler)
    {
        if (spikePrefab == null)
            yield break;

        for (int i = 0; i < hedefler.Count; i++)
        {
            Transform hedef = hedefler[i];

            if (hedef != null)
            {
                Vector3 hedefPos = hedef.position;
                Vector3 dogusPos = hedefPos + Vector3.up * 5.2f;

                GameObject spike = Instantiate(
                    spikePrefab,
                    dogusPos,
                    Quaternion.identity
                );

                GallowsSpike gs = spike.GetComponent<GallowsSpike>();

                if (gs != null)
                {
                    gs.Baslat(hedefPos, temelHasar, playerMovement);
                }
                else
                {
                    Debug.LogError(
                        "GallowsSpike prefabýnda GallowsSpike scripti bulunamadý!",
                        spike
                    );

                    Destroy(spike);
                }
            }

            if (i < hedefler.Count - 1)
                yield return new WaitForSeconds(0.18f);
        }
    }

    public void SeviyeGuncelle(int seviye)
    {
        if (seviye <= 1)
        {
            temelHasar = 45f;
            temelBeklemeSuresi = 2.8f;
            kazikSayisi = 1;
        }
        else if (seviye == 2)
        {
            temelHasar = 68f;
            temelBeklemeSuresi = 2.5f;
            kazikSayisi = 2;
        }
        else
        {
            temelHasar = 95f;
            temelBeklemeSuresi = 2.4f;
            kazikSayisi = 3;
        }
    }
}
