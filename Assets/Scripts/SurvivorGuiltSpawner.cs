
using System.Collections.Generic;
using UnityEngine;

public class SurvivorGuiltSpawner : MonoBehaviour
{
    [Header("Görsel & Animasyon")]
    public Material zincirMateryali;
    public Sprite[] zincirKareleri;

    [Header("Oynanýþ Ayarlarý")]
    public float temelBeklemeSuresi = 3.8f;
    public float minBeklemeSuresi = 1.3f;
    public float temelHasar = 22f;
    public int sicramaSayisi = 3;
    public float sicramaMenzili = 5.5f;

    [Header("Yýlan Hýzý ve Bað Süresi")]
    public float hedefBasinaSicramaSuresi = 0.18f;
    public float bagKalmaSuresi = 1.1f;

    private PlayerMovement playerMovement;
    private float sayac = 0.5f;

    void Start()
    {
        playerMovement =
            GetComponentInParent<PlayerMovement>() ??
            GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        sayac -= Time.deltaTime;

        if (sayac <= 0f)
        {
            ZincirTetikle();

            sayac = playerMovement != null
                ? playerMovement.HesaplaBeklemeSuresi(
                    temelBeklemeSuresi,
                    minBeklemeSuresi)
                : Mathf.Max(minBeklemeSuresi, temelBeklemeSuresi);
        }
    }

    Transform DusmanKokunuBul(Transform baslangic)
    {
        Transform mevcut = baslangic;

        while (mevcut != null)
        {
            if (mevcut.CompareTag("Enemy"))
                return mevcut;

            mevcut = mevcut.parent;
        }

        return null;
    }

    bool AktifColliderVarMi(Transform dusman)
    {
        if (dusman == null)
            return false;

        Collider2D[] colliders =
            dusman.GetComponentsInChildren<Collider2D>();

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null &&
                colliders[i].enabled &&
                colliders[i].gameObject.activeInHierarchy)
            {
                return true;
            }
        }

        return false;
    }

    void ZincirTetikle()
    {
        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        List<Transform> canlilar = new List<Transform>();

        HashSet<int> eklenenler = new HashSet<int>();

        Vector2 origin = transform.position;

        if (enemies != null)
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                GameObject e = enemies[i];

                if (e == null || !e.activeInHierarchy)
                    continue;

                Transform dusman = DusmanKokunuBul(e.transform);

                if (dusman == null || !AktifColliderVarMi(dusman))
                    continue;

                int id = dusman.gameObject.GetInstanceID();

                if (eklenenler.Add(id))
                    canlilar.Add(dusman);
            }
        }

        if (canlilar.Count == 0)
            return;

        Transform ilkHedef = null;
        float enKisaMesafe = Mathf.Infinity;

        for (int i = 0; i < canlilar.Count; i++)
        {
            Transform t = canlilar[i];

            if (t == null)
                continue;

            float d = Vector2.Distance(origin, t.position);

            if (d < enKisaMesafe && d <= 8.5f)
            {
                enKisaMesafe = d;
                ilkHedef = t;
            }
        }

        if (ilkHedef == null)
            return;

        List<Transform> vurulanlar = new List<Transform>
        {
            ilkHedef
        };

        HashSet<int> secilenler = new HashSet<int>
        {
            ilkHedef.gameObject.GetInstanceID()
        };

        Transform sonHedef = ilkHedef;

        int hedefSayisi = Mathf.Max(1, sicramaSayisi);

        for (int i = 1; i < hedefSayisi; i++)
        {
            Transform siradaki = null;
            float yakinlik = Mathf.Infinity;

            for (int j = 0; j < canlilar.Count; j++)
            {
                Transform t = canlilar[j];

                if (t == null)
                    continue;

                int id = t.gameObject.GetInstanceID();

                if (secilenler.Contains(id))
                    continue;

                float mesafe =
                    Vector2.Distance(sonHedef.position, t.position);

                if (mesafe < yakinlik && mesafe <= sicramaMenzili)
                {
                    yakinlik = mesafe;
                    siradaki = t;
                }
            }

            if (siradaki != null)
            {
                vurulanlar.Add(siradaki);
                secilenler.Add(siradaki.gameObject.GetInstanceID());

                sonHedef = siradaki;
            }
            else
            {
                break;
            }
        }

        GameObject go =
            new GameObject("SurvivorGuilt_Effect");

        SurvivorGuilt sg =
            go.AddComponent<SurvivorGuilt>();

        sg.Kurulum(zincirMateryali);

        sg.YilanBaginiBaslat(
            transform,
            vurulanlar,
            zincirKareleri,
            temelHasar,
            hedefBasinaSicramaSuresi,
            bagKalmaSuresi,
            playerMovement);
    }

    public void SeviyeGuncelle(int seviye)
    {
        if (seviye <= 1)
        {
            temelBeklemeSuresi = 3.8f;
            temelHasar = 22f;
            sicramaSayisi = 3;
            sicramaMenzili = 5.5f;
            hedefBasinaSicramaSuresi = 0.18f;
            bagKalmaSuresi = 1.1f;
        }
        else if (seviye == 2)
        {
            temelBeklemeSuresi = 3.4f;
            temelHasar = 32f;
            sicramaSayisi = 4;
            sicramaMenzili = 6.5f;
            hedefBasinaSicramaSuresi = 0.16f;
            bagKalmaSuresi = 1.25f;
        }
        else
        {
            temelBeklemeSuresi = 3.0f;
            temelHasar = 44f;
            sicramaSayisi = 6;
            sicramaMenzili = 7.5f;
            hedefBasinaSicramaSuresi = 0.14f;
            bagKalmaSuresi = 1.4f;
        }
    }
}
