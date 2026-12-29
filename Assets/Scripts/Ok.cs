
using System.Collections;
using UnityEngine;

public class Ok : MonoBehaviour
{
    [Header("Hareket ve Yasam")]
    public float mermiHizi = 12.5f;
    public float baslangicHizCarpani = 0.55f;
    public float hizlanmaSuresi = 0.12f;
    public float yokOlmaSuresi = 3f;
    public float itmeGucu = 3.2f;

    [Header("Ok Renkleri")]
    public bool izBirakAktif = true;

    // Oyunun kan ve kül temasýna uygun renkler.
    public Color dusmanOkRengi =
        new Color32(224, 91, 75, 245);

    public Color dostOkRengi =
        new Color32(183, 199, 198, 240);

    public Color dusmanGolgesiRengi =
        new Color32(83, 18, 31, 190);

    public Color dostGolgesiRengi =
        new Color32(32, 65, 72, 175);

    [Header("Gövde Gölgesi")]
    public bool golgeAktif = true;

    [Range(1.05f, 1.6f)]
    public float golgeBoyutu = 1.22f;

    [Header("Ýz Efekti")]
    [Range(0.05f, 0.4f)]
    public float izSuresi = 0.19f;

    [Range(0.01f, 0.25f)]
    public float disIzGenisligi = 0.12f;

    [Range(0.01f, 0.12f)]
    public float icIzGenisligi = 0.045f;

    [Header("Çarpma Efekti")]
    public bool carpmaEfektiAktif = true;

    [Range(0.05f, 0.35f)]
    public float carpmaEfektiSuresi = 0.15f;

    [Range(0.1f, 0.6f)]
    public float carpmaHalkaBoyutu = 0.34f;

    [Header("Hareket Görseli")]
    public bool ufakEsnekTitresim = true;

    [Range(0f, 0.06f)]
    public float titresimMiktari = 0.025f;

    [Header("Sesler")]
    [Range(0f, 1f)]
    public float isabetSesSeviyesi = 0.7f;

    private int hasar;

    private Vector2 gidisYonu = Vector2.right;

    private bool dostOkuMu;

    private float dogusZamani;

    private Vector3 temelScale = Vector3.one;

    private Color aktifRenk = Color.white;
    private Color aktifGolgeRengi = Color.white;

    private TrailRenderer trail;
    private TrailRenderer icTrail;

    private SpriteRenderer sr;
    private SpriteRenderer glowSr;

    private GameObject glowObj;

    private Material unlitMat;

    private bool islenmis;
    private bool kuruldu;


    // =========================================================
    // BAÞLANGIÇ
    // =========================================================

    private void Awake()
    {
        sr =
            GetComponentInChildren<SpriteRenderer>() ??
            GetComponent<SpriteRenderer>();

        temelScale = transform.localScale;

        if (temelScale.sqrMagnitude < 0.0001f)
            temelScale = Vector3.one;

        Shader spriteShader = Shader.Find("Sprites/Default");

        if (spriteShader != null)
            unlitMat = new Material(spriteShader);

        if (golgeAktif)
            GolgeOlustur();

        if (izBirakAktif)
            IzleriOlustur();
    }


    private void GolgeOlustur()
    {
        if (sr == null || sr.sprite == null)
            return;

        glowObj = new GameObject("Ok_Koyu_Golge");

        glowObj.transform.SetParent(sr.transform, false);

        glowObj.transform.localPosition = Vector3.zero;
        glowObj.transform.localRotation = Quaternion.identity;
        glowObj.transform.localScale =
            Vector3.one * golgeBoyutu;

        glowSr = glowObj.AddComponent<SpriteRenderer>();

        glowSr.sprite = sr.sprite;

        glowSr.flipX = sr.flipX;
        glowSr.flipY = sr.flipY;

        glowSr.sortingLayerID = sr.sortingLayerID;
        glowSr.sortingOrder = sr.sortingOrder - 1;

        glowSr.sharedMaterial = sr.sharedMaterial;

        glowSr.color = Color.clear;
    }


    private void IzleriOlustur()
    {
        trail = GetComponent<TrailRenderer>();

        if (trail == null)
            trail = gameObject.AddComponent<TrailRenderer>();

        TrailAyarlari(
            trail,
            izSuresi,
            disIzGenisligi,
            sr != null ? sr.sortingOrder - 2 : 3
        );

        // Ýç parlak iz için ikinci bir TrailRenderer.
        GameObject icIzObj = new GameObject("Ok_Ic_Parlak_Iz");

        icIzObj.transform.SetParent(transform, false);

        icTrail = icIzObj.AddComponent<TrailRenderer>();

        TrailAyarlari(
            icTrail,
            izSuresi * 0.72f,
            icIzGenisligi,
            sr != null ? sr.sortingOrder - 1 : 4
        );
    }


    private void TrailAyarlari(
        TrailRenderer hedef,
        float sure,
        float genislik,
        int sortingOrder)
    {
        if (hedef == null)
            return;

        hedef.time = sure;

        hedef.startWidth = genislik;
        hedef.endWidth = 0.002f;

        hedef.widthMultiplier = 1f;

        hedef.minVertexDistance = 0.025f;

        hedef.numCornerVertices = 3;
        hedef.numCapVertices = 3;

        hedef.alignment = LineAlignment.View;
        hedef.textureMode = LineTextureMode.Stretch;

        hedef.sortingOrder = sortingOrder;

        if (sr != null)
            hedef.sortingLayerID = sr.sortingLayerID;

        if (unlitMat != null)
            hedef.sharedMaterial = unlitMat;

        hedef.emitting = true;
        hedef.Clear();
    }


    // =========================================================
    // OK KURULUMU
    // =========================================================

    public void Kurulum(
        Vector2 yon,
        int gelenHasar,
        bool dostOku = false)
    {
        gidisYonu = yon.sqrMagnitude > 0.0001f
            ? yon.normalized
            : Vector2.right;

        hasar = Mathf.Max(1, gelenHasar);

        dostOkuMu = dostOku;

        dogusZamani = Time.time;

        kuruldu = true;

        float aci =
            Mathf.Atan2(gidisYonu.y, gidisYonu.x) *
            Mathf.Rad2Deg;

        transform.rotation =
            Quaternion.Euler(0f, 0f, aci);

        RenkleriUygula();

        Destroy(
            gameObject,
            Mathf.Max(0.1f, yokOlmaSuresi)
        );
    }


    private void RenkleriUygula()
    {
        aktifRenk = dostOkuMu
            ? dostOkRengi
            : dusmanOkRengi;

        aktifGolgeRengi = dostOkuMu
            ? dostGolgesiRengi
            : dusmanGolgesiRengi;


        if (sr != null)
        {
            Color renk = aktifRenk;

            renk.a *= sr.color.a;

            sr.color = renk;
        }


        if (glowSr != null)
        {
            glowSr.sprite = sr.sprite;

            glowSr.flipX = sr.flipX;
            glowSr.flipY = sr.flipY;

            glowSr.color = aktifGolgeRengi;
        }


        if (trail != null)
        {
            trail.colorGradient =
                DisIzGradyaniOlustur();
        }


        if (icTrail != null)
        {
            icTrail.colorGradient =
                IcIzGradyaniOlustur();
        }
    }


    private Gradient DisIzGradyaniOlustur()
    {
        Color ortaRenk = Color.Lerp(
            aktifRenk,
            aktifGolgeRengi,
            0.35f
        );

        Color sonRenk = Color.Lerp(
            aktifRenk,
            new Color(0.10f, 0.025f, 0.045f, 1f),
            0.6f
        );

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(aktifRenk, 0f),
                new GradientColorKey(ortaRenk, 0.48f),
                new GradientColorKey(sonRenk, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(aktifRenk.a, 0f),
                new GradientAlphaKey(0.65f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        return gradient;
    }


    private Gradient IcIzGradyaniOlustur()
    {
        Color parlakRenk = Color.Lerp(
            aktifRenk,
            Color.white,
            0.35f
        );

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(parlakRenk, 0f),
                new GradientColorKey(aktifRenk, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.8f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        return gradient;
    }


    // =========================================================
    // HAREKET
    // =========================================================

    private void Update()
    {
        if (Time.timeScale == 0f || islenmis || !kuruldu)
            return;

        float gecen = Time.time - dogusZamani;

        float ivmeOran = hizlanmaSuresi > 0.001f
            ? Mathf.Clamp01(gecen / hizlanmaSuresi)
            : 1f;

        float hizCarpani = Mathf.Lerp(
            Mathf.Clamp(baslangicHizCarpani, 0.1f, 1f),
            1f,
            ivmeOran
        );

        transform.Translate(
            gidisYonu *
            (mermiHizi * hizCarpani) *
            Time.deltaTime,
            Space.World
        );


        if (ufakEsnekTitresim)
        {
            float nabiz =
                Mathf.Sin(Time.time * 22f) *
                titresimMiktari;

            transform.localScale = new Vector3(
                temelScale.x * (1f + nabiz),
                temelScale.y * (1f - nabiz * 0.6f),
                temelScale.z
            );
        }
    }


    // =========================================================
    // ÇARPIÞMA KONTROLLERÝ
    // =========================================================

    private bool OyuncuMu(Collider2D temas)
    {
        if (temas == null)
            return false;

        if (temas.CompareTag("Player"))
            return true;

        Transform root = temas.transform.root;

        return root != null && root.CompareTag("Player");
    }


    private bool DusmanMi(Collider2D temas)
    {
        if (temas == null)
            return false;

        if (temas.CompareTag("Enemy"))
            return true;

        Transform root = temas.transform.root;

        return root != null && root.CompareTag("Enemy");
    }


    private IDamageable HasarAlabilenBul(Collider2D temas)
    {
        if (temas == null)
            return null;

        IDamageable dmg =
            temas.GetComponent<IDamageable>();

        if (dmg == null)
            dmg = temas.GetComponentInParent<IDamageable>();

        return dmg;
    }


    // =========================================================
    // TRIGGER ÇARPIÞMASI
    // =========================================================

    private void OnTriggerEnter2D(Collider2D temas)
    {
        if (
            temas == null ||
            !temas.enabled ||
            islenmis
        )
            return;


        if (dostOkuMu)
        {
            if (DusmanMi(temas))
            {
                IDamageable dmg =
                    HasarAlabilenBul(temas);

                if (dmg != null)
                    dmg.TakeDamage(
                        hasar,
                        gidisYonu * itmeGucu
                    );

                CarpmaVeYokOl(
                    temas.ClosestPoint(transform.position),
                    dostOkRengi
                );
            }

            return;
        }


        if (OyuncuMu(temas))
        {
            IDamageable oyuncuDmg =
                HasarAlabilenBul(temas);

            if (oyuncuDmg != null)
                oyuncuDmg.TakeDamage(
                    hasar,
                    gidisYonu * itmeGucu
                );

            CarpmaVeYokOl(
                temas.ClosestPoint(transform.position),
                dusmanOkRengi
            );
        }
        else if (!DusmanMi(temas) && !temas.isTrigger)
        {
            CarpmaVeYokOl(
                temas.ClosestPoint(transform.position),
                dusmanOkRengi
            );
        }
    }


    // =========================================================
    // NORMAL ÇARPIÞMA
    // =========================================================

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (
            collision == null ||
            collision.gameObject == null ||
            islenmis
        )
            return;

        Vector2 temasNoktasi =
            collision.contactCount > 0
            ? collision.GetContact(0).point
            : (Vector2)transform.position;

        Collider2D temas = collision.collider;


        if (dostOkuMu)
        {
            if (DusmanMi(temas))
            {
                IDamageable dmg =
                    HasarAlabilenBul(temas);

                if (dmg != null)
                    dmg.TakeDamage(
                        hasar,
                        gidisYonu * itmeGucu
                    );
            }
            else if (OyuncuMu(temas))
            {
                return;
            }

            CarpmaVeYokOl(
                temasNoktasi,
                dostOkRengi
            );

            return;
        }


        if (OyuncuMu(temas))
        {
            IDamageable oyuncuDmg =
                HasarAlabilenBul(temas);

            if (oyuncuDmg != null)
                oyuncuDmg.TakeDamage(
                    hasar,
                    gidisYonu * itmeGucu
                );

            CarpmaVeYokOl(
                temasNoktasi,
                dusmanOkRengi
            );
        }
        else if (!DusmanMi(temas))
        {
            CarpmaVeYokOl(
                temasNoktasi,
                dusmanOkRengi
            );
        }
    }


    // =========================================================
    // ÇARPMA VE YOK OLMA
    // =========================================================

    private void CarpmaVeYokOl(Vector2 nokta, Color renk)
    {
        if (islenmis)
            return;

        islenmis = true;


        // Ok çarpma sesi.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                "okcu_ok_isabet",
                isabetSesSeviyesi
            );
        }


        if (carpmaEfektiAktif)
        {
            Shader spriteShader =
                Shader.Find("Sprites/Default");

            Material efektMat =
                spriteShader != null
                ? new Material(spriteShader)
                : null;

            CarpmaEfektiOlustur(
                nokta,
                -gidisYonu,
                renk,
                efektMat
            );
        }


        Collider2D[] colliders =
            GetComponentsInChildren<Collider2D>();

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
                colliders[i].enabled = false;
        }


        if (sr != null)
            sr.enabled = false;

        if (glowSr != null)
            glowSr.enabled = false;


        if (trail != null)
            trail.emitting = false;

        if (icTrail != null)
            icTrail.emitting = false;


        float bekleme = 0.05f;

        if (trail != null)
            bekleme = Mathf.Max(bekleme, trail.time);

        if (icTrail != null)
            bekleme = Mathf.Max(bekleme, icTrail.time);


        if (trail != null || icTrail != null)
        {
            Destroy(gameObject, bekleme);
        }
        else
        {
            Destroy(gameObject);
        }
    }


    // =========================================================
    // ÇARPMA EFEKTÝ
    // =========================================================

    private void CarpmaEfektiOlustur(
        Vector2 nokta,
        Vector2 geriYon,
        Color renk,
        Material mat)
    {
        GameObject efektObj =
            new GameObject("Ok_CarpmaEfekti");

        efektObj.transform.position = nokta;

        CarpmaEfektiOynatici oynatici =
            efektObj.AddComponent<CarpmaEfektiOynatici>();

        oynatici.Baslat(
            nokta,
            geriYon,
            renk,
            mat,
            sr != null ? sr.sortingOrder + 1 : 5,
            carpmaEfektiSuresi,
            carpmaHalkaBoyutu
        );
    }


    private class CarpmaEfektiOynatici : MonoBehaviour
    {
        private Material kullanilanMat;


        public void Baslat(
            Vector2 merkez,
            Vector2 geriYon,
            Color renk,
            Material mat,
            int sortingOrder,
            float sure,
            float halkaBoyutu)
        {
            kullanilanMat = mat;

            StartCoroutine(
                Oynat(
                    merkez,
                    geriYon,
                    renk,
                    mat,
                    sortingOrder,
                    sure,
                    halkaBoyutu
                )
            );
        }


        private IEnumerator Oynat(
            Vector2 merkez,
            Vector2 geriYon,
            Color renk,
            Material mat,
            int sortingOrder,
            float sure,
            float halkaBoyutu)
        {
            // Beþ küçük kývýlcým.
            int cizgiSayisi = 5;

            LineRenderer[] cizgiler =
                new LineRenderer[cizgiSayisi];

            Vector2[] yonler =
                new Vector2[cizgiSayisi];

            float[] acilar =
            {
                -65f, -32f, 0f, 32f, 65f
            };

            float tabanAci =
                Mathf.Atan2(geriYon.y, geriYon.x) *
                Mathf.Rad2Deg;


            for (int i = 0; i < cizgiSayisi; i++)
            {
                GameObject cObj =
                    new GameObject($"Ok_Kivilcim_{i}");

                cObj.transform.SetParent(transform, true);

                LineRenderer lr =
                    cObj.AddComponent<LineRenderer>();

                lr.useWorldSpace = true;
                lr.positionCount = 2;

                lr.sortingOrder = sortingOrder;

                lr.numCapVertices = 2;

                if (mat != null)
                    lr.sharedMaterial = mat;

                float rad =
                    (tabanAci + acilar[i]) *
                    Mathf.Deg2Rad;

                yonler[i] = new Vector2(
                    Mathf.Cos(rad),
                    Mathf.Sin(rad)
                ).normalized;

                cizgiler[i] = lr;
            }


            // Çarpma anýndaki küçük halka.
            GameObject halkaObj =
                new GameObject("Ok_Carpma_Halkasi");

            halkaObj.transform.SetParent(transform, true);

            LineRenderer halka =
                halkaObj.AddComponent<LineRenderer>();

            halka.useWorldSpace = true;
            halka.positionCount = 17;
            halka.loop = true;

            halka.sortingOrder = sortingOrder;

            if (mat != null)
                halka.sharedMaterial = mat;


            float t = 0f;

            sure = Mathf.Max(0.05f, sure);


            while (t < sure)
            {
                if (Time.timeScale > 0f)
                {
                    t += Time.deltaTime;

                    float oran =
                        Mathf.Clamp01(t / sure);

                    float genislik =
                        Mathf.Lerp(0.075f, 0.004f, oran);

                    float uzunluk =
                        Mathf.Lerp(0.12f, 0.42f, oran);

                    float kayma = oran * 0.22f;

                    Color aktifRenk = new Color(
                        renk.r,
                        renk.g,
                        renk.b,
                        Mathf.Lerp(0.95f, 0f, oran)
                    );


                    // Kývýlcýmlar.
                    for (int i = 0; i < cizgiSayisi; i++)
                    {
                        LineRenderer lr = cizgiler[i];

                        if (lr == null)
                            continue;

                        lr.startWidth = genislik;
                        lr.endWidth = genislik * 0.25f;

                        lr.startColor = aktifRenk;
                        lr.endColor = aktifRenk;

                        Vector2 bas =
                            merkez + yonler[i] * kayma;

                        Vector2 son =
                            bas + yonler[i] * uzunluk;

                        lr.SetPosition(
                            0,
                            new Vector3(bas.x, bas.y, 0f)
                        );

                        lr.SetPosition(
                            1,
                            new Vector3(son.x, son.y, 0f)
                        );
                    }


                    // Geniþleyen halka.
                    float yaricap =
                        Mathf.Lerp(
                            0.035f,
                            halkaBoyutu,
                            oran
                        );

                    halka.startWidth =
                        Mathf.Lerp(0.045f, 0.006f, oran);

                    halka.endWidth =
                        halka.startWidth;

                    halka.startColor = aktifRenk;
                    halka.endColor = aktifRenk;


                    for (int i = 0; i < 17; i++)
                    {
                        float aci =
                            (i / 16f) *
                            Mathf.PI * 2f;

                        Vector3 konum = new Vector3(
                            merkez.x + Mathf.Cos(aci) * yaricap,
                            merkez.y + Mathf.Sin(aci) * yaricap,
                            0f
                        );

                        halka.SetPosition(i, konum);
                    }
                }

                yield return null;
            }


            if (kullanilanMat != null)
            {
                Destroy(kullanilanMat);
                kullanilanMat = null;
            }

            Destroy(gameObject);
        }


        private void OnDestroy()
        {
            if (kullanilanMat != null)
            {
                Destroy(kullanilanMat);
                kullanilanMat = null;
            }
        }
    }


    // =========================================================
    // TEMÝZLÝK
    // =========================================================

    private void OnDestroy()
    {
        if (unlitMat != null)
        {
            Destroy(unlitMat);
            unlitMat = null;
        }
    }
}
