
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class MinikEnemy1_Projectile : MonoBehaviour
{
    [Header("Hasar ve Hareket")]
    public int hasar = 7;
    public float varsayilanHiz = 6.2f;
    public float yasamSuresi = 3.5f;
    public float itmeGucu = 2.8f;
    public LayerMask engelKatmanlari;


    [Header("Uçuþ Mekanikleri")]
    public float dalgaGenisligi = 0f;
    public float dalgaHizi = 8f;
    public float hedefeYonelmeGucu = 0f;


    [Header("Sprite Sheet Animasyonu")]
    public Sprite[] animasyonKareleri;
    public float kareHizi = 15f;
    public bool donguluOynat = true;


    [Header("Görünürlük, Slime Dönüþ ve Ýz")]
    public float donmeHizi = 280f;
    public float nabizGenisligi = 0.12f;
    public float nabizHizi = 14f;
    public bool dogusBuyumesiAktif = true;

    public bool izBiraksin = true;
    public float izAraligi = 0.09f;
    public int maxAktifIzDamla = 8;

    public bool kuyrukIziAktif = true;

    public Color sumukRengi =
        new Color(0.55f, 1f, 0.45f, 0.85f);


    [Header("Çarpýþma Efekti")]
    public bool koddanCarpmaHalkasi = true;
    public GameObject carpmaEfektiPrefab;


    [Header("Çarpýþma Sesi")]
    [Range(0f, 1f)]
    public float carpmaSesSeviyesi = 0.7f;


    private Rigidbody2D rb;
    private SpriteRenderer sr;

    private Transform gorselTransform;
    private Transform oyuncuTransform;

    private TrailRenderer trail;
    private Material unlitMat;


    private readonly List<GameObject> aktifDamlaNesneleri =
        new List<GameObject>();


    private Vector2 anaYon = Vector2.right;
    private Vector2 dikYon = Vector2.up;


    private Vector3 temelGorselScale = Vector3.one;

    private Color temelSpriteRengi = Color.white;


    private float gecenYasamSuresi;
    private float aktifHiz;

    private float sonrakiIzZamani;

    private int aktifKareIndex;

    private float kareSayaci;

    private bool vurulduMu;


    // =========================================================
    // BAÞLANGIÇ
    // =========================================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        rb.collisionDetectionMode =
            CollisionDetectionMode2D.Continuous;

        rb.interpolation =
            RigidbodyInterpolation2D.Interpolate;


        sr = GetComponentInChildren<SpriteRenderer>();


        // Görsel dönüþünü fizik gövdesinden ayýr.
        if (sr != null && sr.transform == transform)
        {
            SpriteRenderer eskiSprite = sr;


            GameObject visualChild =
                new GameObject("ProjectileVisual");

            visualChild.transform.SetParent(transform, false);

            visualChild.transform.localPosition = Vector3.zero;
            visualChild.transform.localRotation = Quaternion.identity;
            visualChild.transform.localScale = Vector3.one;


            SpriteRenderer childSr =
                visualChild.AddComponent<SpriteRenderer>();


            childSr.sprite = eskiSprite.sprite;
            childSr.color = eskiSprite.color;

            childSr.flipX = eskiSprite.flipX;
            childSr.flipY = eskiSprite.flipY;

            childSr.enabled = eskiSprite.enabled;

            childSr.sharedMaterial =
                eskiSprite.sharedMaterial;

            childSr.sortingLayerID =
                eskiSprite.sortingLayerID;

            childSr.sortingOrder =
                eskiSprite.sortingOrder;

            childSr.drawMode =
                eskiSprite.drawMode;

            childSr.maskInteraction =
                eskiSprite.maskInteraction;


            Destroy(eskiSprite);

            sr = childSr;
        }


        gorselTransform =
            sr != null ? sr.transform : transform;


        if (gorselTransform != null)
        {
            temelGorselScale =
                gorselTransform.localScale;

            if (
                Mathf.Approximately(temelGorselScale.x, 0f) ||
                Mathf.Approximately(temelGorselScale.y, 0f)
            )
            {
                temelGorselScale = Vector3.one;
            }
        }


        if (sr != null)
        {
            temelSpriteRengi = sr.color;
        }


        // Trail için hafif ve uygun bir materyal.
        if (kuyrukIziAktif)
        {
            Shader spriteShader =
                Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

            if (spriteShader == null)
                spriteShader = Shader.Find("Sprites/Default");


            if (spriteShader != null)
                unlitMat = new Material(spriteShader);


            trail = GetComponent<TrailRenderer>();

            if (trail == null)
                trail = gameObject.AddComponent<TrailRenderer>();


            trail.time = 0.16f;

            trail.startWidth = 0.16f;
            trail.endWidth = 0.01f;

            trail.minVertexDistance = 0.03f;

            trail.numCapVertices = 2;
            trail.numCornerVertices = 2;

            trail.alignment = LineAlignment.View;


            if (unlitMat != null)
                trail.sharedMaterial = unlitMat;


            if (sr != null)
            {
                trail.sortingLayerID =
                    sr.sortingLayerID;

                trail.sortingOrder =
                    Mathf.Max(0, sr.sortingOrder - 1);
            }


            Gradient grad = new Gradient();

            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(sumukRengi, 0f),
                    new GradientColorKey(sumukRengi, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(sumukRengi.a, 0f),
                    new GradientAlphaKey(0f, 1f)
                }
            );


            trail.colorGradient = grad;
        }


        OyuncuBul();
    }


    private void OnEnable()
    {
        vurulduMu = false;

        gecenYasamSuresi = 0f;

        aktifHiz =
            Mathf.Max(0.1f, varsayilanHiz);

        sonrakiIzZamani =
            Time.time + Mathf.Max(0.06f, izAraligi);


        aktifKareIndex = 0;
        kareSayaci = 0f;


        // Prefab hangi yöne döndürülerek oluþturulduysa
        // ilk hareket yönü de o olur.
        anaYon =
            ((Vector2)transform.right).sqrMagnitude > 0.0001f
            ? ((Vector2)transform.right).normalized
            : Vector2.right;

        dikYon =
            new Vector2(-anaYon.y, anaYon.x);


        if (oyuncuTransform == null)
            OyuncuBul();


        if (sr != null)
        {
            sr.color = temelSpriteRengi;

            if (
                animasyonKareleri != null &&
                animasyonKareleri.Length > 0 &&
                animasyonKareleri[0] != null
            )
            {
                sr.sprite = animasyonKareleri[0];
            }
        }


        if (trail != null)
        {
            trail.Clear();
            trail.emitting = true;
        }


        SetVelocity(anaYon * aktifHiz);


        if (gorselTransform != null)
        {
            gorselTransform.localScale =
                dogusBuyumesiAktif
                ? temelGorselScale * 0.45f
                : temelGorselScale;

            gorselTransform.localRotation =
                Quaternion.identity;
        }
    }


    private void OnDisable()
    {
        if (trail != null)
        {
            trail.emitting = false;
            trail.Clear();
        }
    }


    private void OnDestroy()
    {
        if (unlitMat != null)
        {
            Destroy(unlitMat);
            unlitMat = null;
        }
    }


    // =========================================================
    // OYUNCU
    // =========================================================

    private void OyuncuBul()
    {
        if (
            GameManager.Instance != null &&
            GameManager.Instance.player != null
        )
        {
            oyuncuTransform =
                GameManager.Instance.player.transform;

            return;
        }


        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");


        oyuncuTransform =
            playerObj != null
            ? playerObj.transform
            : null;
    }


    // =========================================================
    // GÜNCELLEME
    // =========================================================

    private void Update()
    {
        if (Time.timeScale == 0f || vurulduMu)
            return;


        gecenYasamSuresi += Time.deltaTime;


        if (
            gecenYasamSuresi >=
            Mathf.Max(0.1f, yasamSuresi)
        )
        {
            Destroy(gameObject);
            return;
        }


        SpriteKareleriniGuncelle();

        GorselEfektleriGuncelle(gecenYasamSuresi);


        if (
            izBiraksin &&
            Time.time >= sonrakiIzZamani
        )
        {
            sonrakiIzZamani =
                Time.time + Mathf.Max(0.06f, izAraligi);

            SumukDamlasiBirak();
        }
    }


    private void FixedUpdate()
    {
        if (
            vurulduMu ||
            rb == null ||
            !rb.simulated ||
            Time.timeScale == 0f
        )
            return;


        // Ýsteðe baðlý hedefe yönelme.
        if (hedefeYonelmeGucu > 0.01f)
        {
            if (oyuncuTransform == null)
                OyuncuBul();


            if (oyuncuTransform != null)
            {
                Vector2 hedefeYon =
                    (Vector2)oyuncuTransform.position -
                    rb.position;


                if (hedefeYon.sqrMagnitude > 0.001f)
                {
                    hedefeYon.Normalize();


                    float mevcutAci =
                        Mathf.Atan2(
                            anaYon.y,
                            anaYon.x
                        ) * Mathf.Rad2Deg;


                    float hedefAci =
                        Mathf.Atan2(
                            hedefeYon.y,
                            hedefeYon.x
                        ) * Mathf.Rad2Deg;


                    float yeniAci =
                        Mathf.MoveTowardsAngle(
                            mevcutAci,
                            hedefAci,
                            hedefeYonelmeGucu *
                            45f *
                            Time.fixedDeltaTime
                        );


                    float rad =
                        yeniAci * Mathf.Deg2Rad;


                    anaYon =
                        new Vector2(
                            Mathf.Cos(rad),
                            Mathf.Sin(rad)
                        ).normalized;


                    dikYon =
                        new Vector2(
                            -anaYon.y,
                            anaYon.x
                        );


                    transform.rotation =
                        Quaternion.Euler(
                            0f,
                            0f,
                            yeniAci
                        );
                }
            }
        }


        // Dalgalý uçuþ.
        Vector2 dalgaKatkisi = Vector2.zero;


        if (dalgaGenisligi > 0.01f)
        {
            float dalga =
                Mathf.Sin(
                    gecenYasamSuresi * dalgaHizi
                ) * dalgaGenisligi;

            dalgaKatkisi = dikYon * dalga;
        }


        SetVelocity(
            anaYon * aktifHiz +
            dalgaKatkisi
        );
    }


    // =========================================================
    // SPRITE ANÝMASYONU
    // =========================================================

    private void SpriteKareleriniGuncelle()
    {
        if (
            sr == null ||
            animasyonKareleri == null ||
            animasyonKareleri.Length == 0
        )
            return;


        float fps = Mathf.Max(1f, kareHizi);

        kareSayaci += Time.deltaTime * fps;


        if (kareSayaci < 1f)
            return;


        int gecenKare =
            Mathf.FloorToInt(kareSayaci);

        kareSayaci -= gecenKare;


        if (donguluOynat)
        {
            aktifKareIndex =
                (
                    aktifKareIndex + gecenKare
                ) % animasyonKareleri.Length;
        }
        else
        {
            aktifKareIndex =
                Mathf.Min(
                    animasyonKareleri.Length - 1,
                    aktifKareIndex + gecenKare
                );
        }


        if (animasyonKareleri[aktifKareIndex] != null)
        {
            sr.sprite =
                animasyonKareleri[aktifKareIndex];
        }
    }


    // =========================================================
    // GÖRSEL EFEKTLER
    // =========================================================

    private void GorselEfektleriGuncelle(float gecenSure)
    {
        if (gorselTransform == null)
            return;


        if (!Mathf.Approximately(donmeHizi, 0f))
        {
            gorselTransform.Rotate(
                0f,
                0f,
                donmeHizi * Time.deltaTime
            );
        }


        float girisCarpani = dogusBuyumesiAktif
            ? Mathf.Lerp(
                0.45f,
                1f,
                Mathf.Clamp01(gecenSure / 0.10f)
            )
            : 1f;


        float nabiz =
            1f +
            Mathf.Sin(gecenSure * nabizHizi) *
            nabizGenisligi;


        float carpan =
            girisCarpani * nabiz;


        gorselTransform.localScale =
            new Vector3(
                temelGorselScale.x * carpan,
                temelGorselScale.y * carpan,
                temelGorselScale.z
            );
    }


    // =========================================================
    // SLIME DAMLALARI
    // =========================================================

    private void SumukDamlasiBirak()
    {
        if (
            sr == null ||
            sr.sprite == null ||
            gorselTransform == null
        )
            return;


        // Eski damla referanslarýný temizle.
        for (
            int i = aktifDamlaNesneleri.Count - 1;
            i >= 0;
            i--
        )
        {
            if (aktifDamlaNesneleri[i] == null)
                aktifDamlaNesneleri.RemoveAt(i);
        }


        // Ayný merminin arkasýnda sýnýrsýz nesne birikmesini önle.
        int maksimum = Mathf.Max(1, maxAktifIzDamla);


        while (aktifDamlaNesneleri.Count >= maksimum)
        {
            GameObject eskiDamla =
                aktifDamlaNesneleri[0];

            aktifDamlaNesneleri.RemoveAt(0);


            if (eskiDamla != null)
                Destroy(eskiDamla);
        }


        GameObject damla =
            new GameObject("Slime_IzDamlasý");


        damla.transform.position =
            transform.position -
            (Vector3)(anaYon * 0.14f);


        damla.transform.rotation =
            gorselTransform.rotation;


        float damlaOlcek = Mathf.Max(
            0.28f,
            (
                gorselTransform.localScale.x +
                gorselTransform.localScale.y
            ) * 0.28f
        );


        damla.transform.localScale =
            Vector3.one * damlaOlcek;


        SpriteRenderer damlaSr =
            damla.AddComponent<SpriteRenderer>();


        damlaSr.sprite = sr.sprite;

        damlaSr.flipX = sr.flipX;
        damlaSr.flipY = sr.flipY;

        damlaSr.sharedMaterial = sr.sharedMaterial;

        damlaSr.maskInteraction =
            sr.maskInteraction;

        damlaSr.sortingLayerID =
            sr.sortingLayerID;

        damlaSr.sortingOrder =
            Mathf.Max(0, sr.sortingOrder - 1);


        Color renk = new Color(
            Mathf.Clamp01(
                temelSpriteRengi.r * sumukRengi.r
            ),
            Mathf.Clamp01(
                temelSpriteRengi.g * sumukRengi.g
            ),
            Mathf.Clamp01(
                temelSpriteRengi.b * sumukRengi.b
            ),
            Mathf.Clamp01(sumukRengi.a * 0.72f)
        );


        damlaSr.color = renk;


        // Mermi yok olsa bile damla kendi baþýna solmaya devam eder.
        damla.AddComponent<MinikEnemy1_SlimeDropFade>();

        aktifDamlaNesneleri.Add(damla);
    }


    // =========================================================
    // FÝZÝK VE HIZ
    // =========================================================

    private void SetVelocity(Vector2 vel)
    {
        if (
            rb == null ||
            !rb.simulated ||
            rb.bodyType == RigidbodyType2D.Static
        )
            return;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = vel;
#else
        rb.velocity = vel;
#endif
    }


    // =========================================================
    // DIÞARIDAN HASAR VE YÖN AYARLAMA
    // =========================================================

    public void HasarAyarla(int yeniHasar)
    {
        hasar = Mathf.Max(1, yeniHasar);
    }


    public void YonAyarla(Vector2 yeniYon)
    {
        if (yeniYon.sqrMagnitude < 0.0001f)
            return;


        anaYon = yeniYon.normalized;

        dikYon =
            new Vector2(-anaYon.y, anaYon.x);


        aktifHiz =
            Mathf.Max(0.1f, varsayilanHiz);


        SetVelocity(anaYon * aktifHiz);


        float aci =
            Mathf.Atan2(
                anaYon.y,
                anaYon.x
            ) * Mathf.Rad2Deg;


        transform.rotation =
            Quaternion.Euler(0f, 0f, aci);
    }


    // =========================================================
    // ÇARPIÞMA VE HASAR
    // =========================================================

    private bool HiyerarsideEtiketVar(
        Transform hedef,
        string etiket
    )
    {
        Transform t = hedef;

        while (t != null)
        {
            if (t.CompareTag(etiket))
                return true;

            t = t.parent;
        }

        return false;
    }


    private bool DusmanMi(Collider2D other)
    {
        if (other == null)
            return false;


        if (
            HiyerarsideEtiketVar(
                other.transform,
                "Enemy"
            )
        )
            return true;


        if (
            other.GetComponentInParent<Enemy>() != null ||
            other.GetComponentInParent<MinikEnemy1>() != null
        )
            return true;


        return false;
    }


    private bool OyuncuMu(Collider2D other)
    {
        if (other == null)
            return false;


        if (
            other.GetComponentInParent<PlayerMovement>() != null
        )
            return true;


        if (
            HiyerarsideEtiketVar(
                other.transform,
                "Player"
            )
        )
            return true;


        if (oyuncuTransform != null)
        {
            if (
                other.transform == oyuncuTransform ||
                other.transform.IsChildOf(oyuncuTransform)
            )
                return true;
        }


        return false;
    }


    private bool EngelMi(Collider2D other)
    {
        if (other == null)
            return false;


        int katmanBit = 1 << other.gameObject.layer;

        if ((katmanBit & engelKatmanlari.value) != 0)
            return true;


        Rigidbody2D digerRb =
            other.attachedRigidbody;

        if (digerRb != null)
        {
            int rbKatmanBit =
                1 << digerRb.gameObject.layer;

            if (
                (rbKatmanBit & engelKatmanlari.value) != 0
            )
                return true;
        }


        return false;
    }


    private void TemasIsle(Collider2D other)
    {
        if (
            vurulduMu ||
            other == null
        )
            return;


        // Düþmanlarýn birbirlerinin mermilerini yok etmesini engelle.
        if (DusmanMi(other))
            return;


        if (OyuncuMu(other))
        {
            vurulduMu = true;


            IDamageable dmg =
                other.GetComponentInParent<IDamageable>() ??
                other.GetComponent<IDamageable>();


            if (dmg != null)
            {
                dmg.TakeDamage(
                    hasar,
                    anaYon * itmeGucu
                );
            }
            else
            {
                PlayerMovement pScript =
                    other.GetComponentInParent<PlayerMovement>() ??
                    other.GetComponent<PlayerMovement>();


                if (pScript != null)
                {
                    pScript.TakeDamage(
                        hasar,
                        anaYon * itmeGucu
                    );
                }
                else
                {
                    other.gameObject.SendMessage(
                        "HasarAl",
                        hasar,
                        SendMessageOptions.DontRequireReceiver
                    );
                }
            }


            CarpmaEfektiVeYokEt();

            return;
        }


        // Engel katmanýna çarparsa hasar vermeden yok olur.
        if (EngelMi(other))
        {
            vurulduMu = true;

            CarpmaEfektiVeYokEt();
        }
    }


    // =========================================================
    // ÇARPIÞMA SESÝ VE EFEKTÝ
    // =========================================================

    private void CarpmaEfektiVeYokEt()
    {
        // Ses burada çalýyor; oyuncu ve engel çarpýþmalarý
        // ayný metottan geçtiði için tek sefer tetiklenir.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                "balcik_carpma",
                carpmaSesSeviyesi
            );
        }


        if (carpmaEfektiPrefab != null)
        {
            Instantiate(
                carpmaEfektiPrefab,
                transform.position,
                Quaternion.identity
            );
        }


        if (koddanCarpmaHalkasi)
        {
            CarpmaHalkasiOlustur(
                transform.position,
                sumukRengi,
                sr != null ? sr.sortingOrder + 1 : 5,
                sr != null ? sr.sortingLayerID : 0
            );
        }


        Destroy(gameObject);
    }


    private void CarpmaHalkasiOlustur(
        Vector3 merkez,
        Color renk,
        int order,
        int sortingLayerID
    )
    {
        Shader spriteShader =
            Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        if (spriteShader == null)
            spriteShader = Shader.Find("Sprites/Default");

        if (spriteShader == null)
            return;


        GameObject halkaObj =
            new GameObject("Slime_CarpmaHalkasi");


        halkaObj.transform.position = merkez;


        Material halkaMat =
            new Material(spriteShader);


        MinikEnemy1_HitRing oynatici =
            halkaObj.AddComponent<MinikEnemy1_HitRing>();


        oynatici.Baslat(
            merkez,
            renk,
            halkaMat,
            sortingLayerID,
            order
        );
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        TemasIsle(other);
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null)
            TemasIsle(collision.collider);
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        if (engelKatmanlari.value != 0)
        {
            // Engel maskesi Inspector üzerinden kontrol edilir.
        }

        Gizmos.color =
            new Color(0.55f, 1f, 0.45f, 0.3f);

        Gizmos.DrawWireSphere(
            transform.position,
            0.35f
        );
    }
}


// =============================================================
// SLIME DAMLASININ BAÐIMSIZ SOLMASI
// =============================================================

[DisallowMultipleComponent]
public class MinikEnemy1_SlimeDropFade : MonoBehaviour
{
    private SpriteRenderer sr;

    private float sure = 0.28f;
    private float gecenSure;

    private Color baslangicRenk;

    private Vector3 baslangicOlcek;


    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();


        if (sr != null)
            baslangicRenk = sr.color;


        baslangicOlcek =
            transform.localScale;
    }


    private void Update()
    {
        if (sr == null)
        {
            Destroy(gameObject);
            return;
        }


        if (Time.timeScale == 0f)
            return;


        gecenSure += Time.deltaTime;


        float oran =
            Mathf.Clamp01(gecenSure / sure);


        sr.color = new Color(
            baslangicRenk.r,
            baslangicRenk.g,
            baslangicRenk.b,
            Mathf.Lerp(
                baslangicRenk.a,
                0f,
                oran
            )
        );


        transform.localScale =
            Vector3.Lerp(
                baslangicOlcek,
                baslangicOlcek * 0.25f,
                oran
            );


        if (gecenSure >= sure)
            Destroy(gameObject);
    }
}


// =============================================================
// MERMÝ ÇARPIÞMA HALKASI
// =============================================================

[DisallowMultipleComponent]
public class MinikEnemy1_HitRing : MonoBehaviour
{
    private LineRenderer lr;

    private Material kullanilanMat;

    private const int SEGMENT = 20;


    public void Baslat(
        Vector3 merkez,
        Color renk,
        Material mat,
        int sortingLayerID,
        int order)
    {
        kullanilanMat = mat;


        lr = gameObject.AddComponent<LineRenderer>();


        lr.useWorldSpace = true;

        lr.loop = true;

        lr.positionCount = SEGMENT;

        lr.alignment = LineAlignment.View;

        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;


        lr.sortingLayerID = sortingLayerID;
        lr.sortingOrder = order;


        if (kullanilanMat != null)
            lr.sharedMaterial = kullanilanMat;


        lr.startWidth = 0.10f;
        lr.endWidth = 0.10f;


        StartCoroutine(
            Oynat(merkez, renk)
        );
    }


    private IEnumerator Oynat(
        Vector3 merkez,
        Color renk)
    {
        float sure = 0.16f;

        float t = 0f;


        while (t < sure)
        {
            if (Time.timeScale > 0f)
            {
                t += Time.deltaTime;


                float oran =
                    Mathf.Clamp01(t / sure);


                float yumusakOran =
                    Mathf.SmoothStep(0f, 1f, oran);


                float yaricap =
                    Mathf.Lerp(
                        0.08f,
                        0.48f,
                        yumusakOran
                    );


                float kalinlik =
                    Mathf.Lerp(
                        0.10f,
                        0.008f,
                        oran
                    );


                lr.startWidth = kalinlik;
                lr.endWidth = kalinlik;


                Color c = renk;

                c.a =
                    Mathf.Lerp(
                        renk.a,
                        0f,
                        oran
                    );


                lr.startColor = c;
                lr.endColor = c;


                for (int i = 0; i < SEGMENT; i++)
                {
                    float a =
                        i / (float)SEGMENT *
                        Mathf.PI * 2f;


                    // Kusursuz geometrik halka yerine çok hafif
                    // düzensizlik.
                    float duzensizlik =
                        1f +
                        Mathf.Sin(a * 3f + 0.7f) * 0.025f;


                    float r =
                        yaricap * duzensizlik;


                    lr.SetPosition(
                        i,
                        new Vector3(
                            merkez.x + Mathf.Cos(a) * r,
                            merkez.y + Mathf.Sin(a) * r,
                            merkez.z
                        )
                    );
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
