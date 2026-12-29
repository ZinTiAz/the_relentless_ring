using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class OkcuAI : MonoBehaviour, IDamageable
{
    [Header("Referanslar")]
    public Transform oyuncu;
    public GameObject okPrefab;
    public Transform atisNoktasi;

    [Header("Hareket ve Pozisyon Ayarlari")]
    public float hiz = 2.8f;
    public float durmaMesafesi = 5.5f;
    public float takipMesafesi = 6.5f;
    public float geriCekilmeMesafesi = 3.2f;
    public bool yanKaymaAktif = true;
    [Range(0f, 0.8f)] public float yanKaymaCarpani = 0.35f;
    public float yonDegistirmeAraligi = 2.4f;
    public float ayrilmaMesafesi = 1.0f;
    public float ayrilmaGucu = 1.4f;

    [Header("Saldırı ve Yelpaze Ayarlari")]
    public float atisMesafesi = 8.5f;
    public float atesHizi = 2.2f;
    public float atisHazirlikSuresi = 0.28f;
    public Color atisTelgrafRengi = new Color(1f, 0.45f, 0.2f, 1f);
    public bool nisanCizgisiAktif = true;
    public bool yelpazeAtisAktif = true;
    [Range(0f, 0.6f)] public float yelpazeAtisSansi = 0.25f;
    [Range(10f, 45f)] public float yelpazeAciGenisligi = 22f;
    public int okHasari = 10;

    private float nextFireTime;
    private bool isPreparingShot;
    private Vector2 kilitliAtisYonu = Vector2.right;

    [Header("Sesler")]
    [Range(0f, 1f)] public float yayGermeSesSeviyesi = 0.75f;
    [Range(0f, 1f)] public float okFirlatmaSesSeviyesi = 0.75f;
    [Range(0f, 1f)] public float hasarSesSeviyesi = 0.8f;
    [Range(0f, 1f)] public float olumSesSeviyesi = 0.9f;

    [Header("Can Ayarlari")]
    public float maxCan = 50f;
    private float can;
    private bool isDead;

    [Header("Görsel Tepki ve Ölüm Akışı")]
    public bool varsayilanSagaBakiyor = true;
    public bool squashStretchAktif = true;
    [Range(1f, 1.35f)] public float darbeEsnekligi = 1.12f;
    public float cesetKalmaSuresi = 1.4f;
    public bool kulEfektiIleSonme = true;
    [Range(0.5f, 1f)] public float olumKuculmeOrani = 0.84f;
    public bool kanIzindeRastgeleDondur = true;

    [Header("Ekonomi (Altın ve XP)")]
    public int minGold = 2;
    public int maxGold = 3;
    public float xpDagilmaYaricapi = 0.35f;
    [Range(0f, 1f)] public float ekstraKristalSansi = 0.20f;
    public GameObject xpKristaliPrefab;

    [Header("Efektler")]
    public GameObject vurusEfektiPrefab;
    public GameObject[] kanBirikintisiPrefablari;
    public GameObject hasarYazisiPrefab;

    private Animator anim;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Collider2D col;
    private LineRenderer nisanCizgisi;
    private Material nisanMat;

    private bool hasIsWalking;
    private bool hasAttack;
    private bool hasHit;
    private bool hasDie;

    private Vector3 temelOlcek = Vector3.one;
    private Vector3 atisNoktasiYerelPos;
    private Color orijinalRenk = Color.white;

    private float strafeYonu = 1f;
    private float sonrakiYonDegisimZamani;

    private Coroutine shotRoutine;
    private Coroutine flashRoutine;
    private Coroutine scaleRoutine;
    private Coroutine deathRoutine;


    // =========================================================
    // SES SİSTEMİ
    // =========================================================

    private void SesCal(string sesAdi, float sesSeviyesi)
    {
        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySFX(sesAdi, sesSeviyesi);
    }


    public void DalgaOlcekle(float canCarpani, float hasarCarpani, float hizCarpani)
    {
        maxCan *= Mathf.Max(0.05f, canCarpani);
        can = maxCan;

        okHasari = Mathf.Max(
            1,
            Mathf.RoundToInt(okHasari * Mathf.Max(0.05f, hasarCarpani))
        );

        hiz *= Mathf.Max(0.05f, hizCarpani);
    }


    private void Awake()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>() ?? GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();

        can = Mathf.Max(1f, maxCan);

        temelOlcek = transform.localScale;
        if (temelOlcek.sqrMagnitude < 0.0001f)
            temelOlcek = Vector3.one;

        if (atisNoktasi != null)
            atisNoktasiYerelPos = atisNoktasi.localPosition;

        if (sr != null)
            orijinalRenk = sr.color;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.mass = 5f;
        }

        CacheAnimatorParameters();
        NisanCizgisiKurulum();
    }


    private void NisanCizgisiKurulum()
    {
        nisanCizgisi = GetComponent<LineRenderer>();

        if (nisanCizgisi == null)
            nisanCizgisi = gameObject.AddComponent<LineRenderer>();

        nisanCizgisi.positionCount = 2;
        nisanCizgisi.startWidth = 0.045f;
        nisanCizgisi.endWidth = 0.015f;
        nisanCizgisi.useWorldSpace = true;
        nisanCizgisi.numCapVertices = 2;

        Shader spriteShader = Shader.Find("Sprites/Default");

        if (spriteShader != null)
        {
            nisanMat = new Material(spriteShader);
            nisanCizgisi.sharedMaterial = nisanMat;
        }

        Color c = atisTelgrafRengi;
        nisanCizgisi.startColor = new Color(c.r, c.g, c.b, 0.75f);
        nisanCizgisi.endColor = new Color(c.r, c.g, c.b, 0.05f);
        nisanCizgisi.sortingOrder = sr != null ? sr.sortingOrder + 1 : 6;
        nisanCizgisi.enabled = false;
    }


    private void GuncelleNisanCizgisi(Vector3 baslangic, Vector3 hedef)
    {
        if (nisanCizgisi == null)
            return;

        if (!nisanCizgisiAktif || !isPreparingShot || isDead)
        {
            nisanCizgisi.enabled = false;
            return;
        }

        nisanCizgisi.enabled = true;
        nisanCizgisi.SetPosition(0, baslangic);
        nisanCizgisi.SetPosition(1, hedef);
    }


    private void Start()
    {
        strafeYonu = Random.value < 0.5f ? -1f : 1f;

        sonrakiYonDegisimZamani =
            Time.time + Mathf.Max(0.5f, yonDegistirmeAraligi) * Random.Range(0.75f, 1.3f);

        OyuncuyuBul();
    }


    private void OyuncuyuBul()
    {
        if (oyuncu != null)
            return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");

        if (p != null)
            oyuncu = p.transform;
    }


    private void CacheAnimatorParameters()
    {
        hasIsWalking = false;
        hasAttack = false;
        hasHit = false;
        hasDie = false;

        if (anim == null || anim.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.name == "isWalking" && param.type == AnimatorControllerParameterType.Bool)
                hasIsWalking = true;
            else if (param.name == "attack" && param.type == AnimatorControllerParameterType.Trigger)
                hasAttack = true;
            else if (param.name == "hit" && param.type == AnimatorControllerParameterType.Trigger)
                hasHit = true;
            else if (param.name == "die" && param.type == AnimatorControllerParameterType.Trigger)
                hasDie = true;
        }
    }


    private void SetIsWalking(bool yuruyor)
    {
        if (anim != null && hasIsWalking)
            anim.SetBool("isWalking", yuruyor);
    }


    private void SetVelocity(Vector2 vel)
    {
        if (rb == null)
            return;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = vel;
#else
        rb.velocity = vel;
#endif
    }


    private Vector2 HesaplaAyrilma()
    {
        if (ayrilmaMesafesi <= 0.01f || ayrilmaGucu <= 0.01f)
            return Vector2.zero;

        Collider2D[] yakinlar = Physics2D.OverlapCircleAll(
            transform.position,
            ayrilmaMesafesi
        );

        if (yakinlar == null || yakinlar.Length <= 1)
            return Vector2.zero;

        Vector2 itme = Vector2.zero;
        int komsuSayisi = 0;

        for (int i = 0; i < yakinlar.Length; i++)
        {
            Collider2D otherCol = yakinlar[i];

            if (otherCol == null || !otherCol.enabled || otherCol.gameObject == gameObject)
                continue;

            IDamageable damageable =
                otherCol.GetComponentInParent<IDamageable>() ??
                otherCol.GetComponent<IDamageable>();

            if (damageable == null)
                continue;

            Vector2 fark = (Vector2)(transform.position - otherCol.transform.position);
            float mesafe = fark.magnitude;

            if (mesafe > 0.001f && mesafe < ayrilmaMesafesi)
            {
                itme += (fark / mesafe) * (1f - mesafe / ayrilmaMesafesi);
                komsuSayisi++;
            }
        }

        if (komsuSayisi == 0)
            return Vector2.zero;

        return (itme / komsuSayisi) * ayrilmaGucu;
    }


    private void FixedUpdate()
    {
        if (isDead || Time.timeScale == 0f)
            return;

        if (oyuncu == null)
            OyuncuyuBul();

        if (oyuncu == null)
        {
            SetVelocity(Vector2.zero);
            SetIsWalking(false);
            GuncelleNisanCizgisi(transform.position, transform.position);
            return;
        }

        Vector2 fark = (Vector2)(oyuncu.position - transform.position);
        float mesafe = fark.magnitude;
        Vector2 dir = mesafe > 0.0001f ? fark / mesafe : Vector2.right;

        HandleRotation(dir.x);

        if (yonDegistirmeAraligi > 0.2f && Time.time >= sonrakiYonDegisimZamani)
        {
            strafeYonu *= -1f;
            sonrakiYonDegisimZamani =
                Time.time + yonDegistirmeAraligi * Random.Range(0.75f, 1.35f);
        }

        if (isPreparingShot)
        {
            SetVelocity(Vector2.zero);
            SetIsWalking(false);

            Vector3 cikis = atisNoktasi != null
                ? atisNoktasi.position
                : transform.position;

            GuncelleNisanCizgisi(
                cikis,
                cikis + (Vector3)(kilitliAtisYonu * atisMesafesi)
            );

            return;
        }

        GuncelleNisanCizgisi(transform.position, transform.position);

        Vector2 dikYon = new Vector2(-dir.y, dir.x);
        Vector2 ayrilma = HesaplaAyrilma();
        Vector2 hareketVel = Vector2.zero;

        if (mesafe > takipMesafesi)
        {
            hareketVel = dir * hiz + ayrilma;
        }
        else if (mesafe < geriCekilmeMesafesi)
        {
            hareketVel =
                ((-dir * 0.85f) + (dikYon * strafeYonu * 0.45f)) * hiz + ayrilma;
        }
        else if (mesafe > durmaMesafesi && yanKaymaAktif)
        {
            hareketVel =
                ((dir * 0.55f) + (dikYon * strafeYonu * yanKaymaCarpani)) * hiz + ayrilma;
        }
        else if (yanKaymaAktif && mesafe <= atisMesafesi)
        {
            hareketVel =
                dikYon * strafeYonu * (hiz * yanKaymaCarpani) + ayrilma;
        }
        else
        {
            hareketVel = ayrilma;
        }

        SetVelocity(hareketVel);
        SetIsWalking(hareketVel.sqrMagnitude > 0.04f);

        if (mesafe <= atisMesafesi && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + Mathf.Max(0.25f, atesHizi);

            if (shotRoutine != null)
                StopCoroutine(shotRoutine);

            shotRoutine = StartCoroutine(AtisRoutini());
        }
    }


    private void OkFirlat(Vector3 cikisPos, Vector2 yon)
    {
        if (okPrefab == null)
            return;

        GameObject yeniOk = Instantiate(okPrefab, cikisPos, Quaternion.identity);
        Ok okScript = yeniOk.GetComponent<Ok>();

        if (okScript != null)
            okScript.Kurulum(yon, okHasari);
    }


    private Vector2 DondurVektor(Vector2 v, float derece)
    {
        float rad = derece * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(
            v.x * cos - v.y * sin,
            v.x * sin + v.y * cos
        ).normalized;
    }


    private IEnumerator AtisRoutini()
    {
        if (isDead)
            yield break;

        // Yay germe sesi: her atış hazırlığının başında bir kez çalar.
        SesCal("okcu_yay_germe", yayGermeSesSeviyesi);

        isPreparingShot = true;
        SetVelocity(Vector2.zero);
        SetIsWalking(false);

        OyuncuyuBul();

        Vector3 cikisBaslangic = atisNoktasi != null
            ? atisNoktasi.position
            : transform.position;

        if (oyuncu != null)
        {
            kilitliAtisYonu =
                ((Vector2)oyuncu.position - (Vector2)cikisBaslangic).normalized;
        }

        if (kilitliAtisYonu.sqrMagnitude < 0.0001f)
            kilitliAtisYonu = Vector2.right;

        HandleRotation(kilitliAtisYonu.x);

        if (sr != null && flashRoutine == null)
            sr.color = atisTelgrafRengi;

        if (atisHazirlikSuresi > 0.01f)
        {
            TetikleEsnekTepki(0.92f, 1.10f, atisHazirlikSuresi);

            float t = 0f;

            while (t < atisHazirlikSuresi)
            {
                if (isDead)
                {
                    isPreparingShot = false;
                    GuncelleNisanCizgisi(transform.position, transform.position);
                    shotRoutine = null;
                    yield break;
                }

                Vector3 cikis = atisNoktasi != null
                    ? atisNoktasi.position
                    : transform.position;

                GuncelleNisanCizgisi(
                    cikis,
                    cikis + (Vector3)(kilitliAtisYonu * atisMesafesi)
                );

                if (Time.timeScale > 0f)
                    t += Time.deltaTime;

                yield return null;
            }
        }

        if (isDead)
        {
            isPreparingShot = false;
            shotRoutine = null;
            yield break;
        }

        GuncelleNisanCizgisi(transform.position, transform.position);

        if (sr != null && flashRoutine == null)
            sr.color = orijinalRenk;

        if (anim != null && hasAttack)
        {
            anim.SetTrigger("attack");
            anim.Update(0f);
        }

        TetikleEsnekTepki(1.14f, 0.88f, 0.11f);

        if (okPrefab != null)
        {
            // Ok fırlatma sesi: yelpaze atışında da yalnızca bir kez çalar.
            SesCal("okcu_ok_firlatma", okFirlatmaSesSeviyesi);

            Vector3 cikisPos = atisNoktasi != null
                ? atisNoktasi.position
                : transform.position;

            if (yelpazeAtisAktif && Random.value < yelpazeAtisSansi)
            {
                float yarimAci = yelpazeAciGenisligi * 0.5f;

                OkFirlat(cikisPos, DondurVektor(kilitliAtisYonu, -yarimAci));
                OkFirlat(cikisPos, kilitliAtisYonu);
                OkFirlat(cikisPos, DondurVektor(kilitliAtisYonu, yarimAci));
            }
            else
            {
                OkFirlat(cikisPos, kilitliAtisYonu);
            }
        }

        isPreparingShot = false;
        shotRoutine = null;
    }


    public void TakeDamage(float miktar)
    {
        TakeDamage(miktar, Vector2.zero);
    }


    public void TakeDamage(float miktar, Vector2 knockbackDir)
    {
        if (isDead)
            return;

        miktar = Mathf.Max(0f, miktar);

        if (miktar <= 0f)
            return;

        can -= miktar;

        if (knockbackDir.sqrMagnitude > 0.0001f && !isPreparingShot)
            SetVelocity(knockbackDir.normalized * 2.5f);

        if (hasarYazisiPrefab != null)
        {
            Vector3 yaziPozisyonu = transform.position + new Vector3(0f, -1.5f, 0f);
            GameObject yaziObj = Instantiate(
                hasarYazisiPrefab,
                yaziPozisyonu,
                Quaternion.identity
            );

            FloatingText ft = yaziObj.GetComponent<FloatingText>();

            if (ft != null)
                ft.Kurulum(Mathf.RoundToInt(miktar));
        }

        if (vurusEfektiPrefab != null)
        {
            Vector3 kanPozisyonu = transform.position + new Vector3(0f, -0.4f, 0f);
            Instantiate(vurusEfektiPrefab, kanPozisyonu, Quaternion.identity);
        }

        TetikleEsnekTepki(darbeEsnekligi, 2f - darbeEsnekligi, 0.11f);

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(FlashHit());

        if (can > 0f)
        {
            // Ölümcül olmayan darbelerde hasar sesi çalar.
            SesCal("okcu_hasar", hasarSesSeviyesi);

            if (anim != null && hasHit)
            {
                anim.SetTrigger("hit");
                anim.Update(0f);
            }
        }
        else
        {
            Die();
        }
    }


    private IEnumerator FlashHit()
    {
        if (sr == null)
            yield break;

        sr.color = new Color(1f, 0.35f, 0.35f, 1f);

        yield return new WaitForSeconds(0.1f);

        if (sr != null && !isDead)
            sr.color = isPreparingShot ? atisTelgrafRengi : orijinalRenk;

        flashRoutine = null;
    }


    private void TetikleEsnekTepki(float yatayCarpan, float dikeyCarpan, float sure = 0.11f)
    {
        if (!squashStretchAktif || isDead)
            return;

        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);

        scaleRoutine = StartCoroutine(
            EsnekOlcekRoutini(yatayCarpan, dikeyCarpan, sure)
        );
    }


    private IEnumerator EsnekOlcekRoutini(float yatay, float dikey, float sure)
    {
        Vector3 hedefOlcek = new Vector3(
            temelOlcek.x * yatay,
            temelOlcek.y * dikey,
            temelOlcek.z
        );

        float yariSure = Mathf.Max(0.02f, sure * 0.45f);
        float t = 0f;

        while (t < yariSure && !isDead)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(
                temelOlcek,
                hedefOlcek,
                Mathf.Clamp01(t / yariSure)
            );

            yield return null;
        }

        t = 0f;

        while (t < yariSure && !isDead)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(
                hedefOlcek,
                temelOlcek,
                Mathf.Clamp01(t / yariSure)
            );

            yield return null;
        }

        if (!isDead)
            transform.localScale = temelOlcek;

        scaleRoutine = null;
    }


    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        // Ölüm sesi yalnızca bir kez çalar.
        SesCal("okcu_olum", olumSesSeviyesi);

        gameObject.tag = "Untagged";
        isPreparingShot = false;

        GuncelleNisanCizgisi(transform.position, transform.position);

        if (shotRoutine != null)
        {
            StopCoroutine(shotRoutine);
            shotRoutine = null;
        }

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }

        transform.localScale = temelOlcek;

        if (sr != null)
        {
            sr.color = orijinalRenk;
            sr.sortingOrder = Mathf.Max(0, sr.sortingOrder - 1);
        }

        if (KameraTakip.Instance != null)
            KameraTakip.Instance.FerahlamaTepkisi(0.15f);

        WaveManager waveManager = FindFirstObjectByType<WaveManager>();

        if (waveManager != null)
            waveManager.EnemyDied();

        if (GameManager.Instance != null)
            GameManager.Instance.AddKill();

        if (oyuncu != null)
        {
            PlayerMovement pScript =
                oyuncu.GetComponentInParent<PlayerMovement>() ??
                oyuncu.GetComponent<PlayerMovement>();

            if (pScript != null)
            {
                int verilecekAltin = Random.Range(minGold, maxGold + 1);
                pScript.AddGold(verilecekAltin);
            }
        }

        if (xpKristaliPrefab != null)
        {
            Vector2 offset2D = Random.insideUnitCircle * xpDagilmaYaricapi;

            Instantiate(
                xpKristaliPrefab,
                transform.position + new Vector3(offset2D.x, offset2D.y, 0f),
                Quaternion.identity
            );

            if (Random.value < ekstraKristalSansi)
            {
                Vector2 extraOffset = Random.insideUnitCircle * xpDagilmaYaricapi;

                Instantiate(
                    xpKristaliPrefab,
                    transform.position + new Vector3(extraOffset.x, extraOffset.y, 0f),
                    Quaternion.identity
                );
            }
        }

        SetVelocity(Vector2.zero);

        if (rb != null)
        {
            rb.simulated = false;
            rb.bodyType = RigidbodyType2D.Static;
        }

        if (col != null)
            col.enabled = false;

        SetIsWalking(false);

        if (anim != null && hasDie)
        {
            anim.SetTrigger("die");
            anim.Update(0f);
        }

        if (kanBirikintisiPrefablari != null &&
            kanBirikintisiPrefablari.Length > 0)
        {
            int randIndex = Random.Range(0, kanBirikintisiPrefablari.Length);

            if (kanBirikintisiPrefablari[randIndex] != null)
            {
                Vector3 birikintiPozisyonu =
                    transform.position + new Vector3(0f, -1.6f, 0f);

                Quaternion rot = kanIzindeRastgeleDondur
                    ? Quaternion.Euler(0f, 0f, Random.Range(0f, 360f))
                    : Quaternion.identity;

                Instantiate(
                    kanBirikintisiPrefablari[randIndex],
                    birikintiPozisyonu,
                    rot
                );
            }
        }

        deathRoutine = StartCoroutine(
            OlumVeSonmeRoutini(Mathf.Max(0.2f, cesetKalmaSuresi))
        );
    }


    private IEnumerator OlumVeSonmeRoutini(float toplamSure)
    {
        yield return new WaitForSeconds(0.45f);

        float sonmeSuresi = Mathf.Min(0.55f, toplamSure * 0.45f);
        float beklemeSuresi = Mathf.Max(
            0f,
            toplamSure - sonmeSuresi - 0.45f
        );

        if (beklemeSuresi > 0f)
            yield return new WaitForSeconds(beklemeSuresi);

        if (sr != null && sonmeSuresi > 0.01f)
        {
            float t = 0f;
            Color baslangic = sr.color;
            Vector3 hedefOlcek = temelOlcek * olumKuculmeOrani;

            Color hedefRenk = kulEfektiIleSonme
                ? new Color(0.18f, 0.18f, 0.20f, 0f)
                : new Color(baslangic.r, baslangic.g, baslangic.b, 0f);

            while (t < sonmeSuresi && sr != null)
            {
                if (Time.timeScale > 0f)
                {
                    t += Time.deltaTime;
                    float oran = Mathf.Clamp01(t / sonmeSuresi);

                    sr.color = Color.Lerp(baslangic, hedefRenk, oran);
                    transform.localScale = Vector3.Lerp(
                        temelOlcek,
                        hedefOlcek,
                        oran
                    );
                }

                yield return null;
            }
        }

        deathRoutine = null;

        if (this != null)
            Destroy(gameObject);
    }


    private void OnDestroy()
    {
        isDead = true;

        if (shotRoutine != null)
            StopCoroutine(shotRoutine);

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);

        if (deathRoutine != null)
            StopCoroutine(deathRoutine);

        if (nisanMat != null)
        {
            Destroy(nisanMat);
            nisanMat = null;
        }
    }


    private void HandleRotation(float dx)
    {
        bool solaBakiyor = false;

        if (sr != null)
        {
            if (dx > 0.05f)
                sr.flipX = !varsayilanSagaBakiyor;
            else if (dx < -0.05f)
                sr.flipX = varsayilanSagaBakiyor;

            solaBakiyor = varsayilanSagaBakiyor
                ? sr.flipX
                : !sr.flipX;
        }
        else if (oyuncu != null)
        {
            solaBakiyor = oyuncu.position.x < transform.position.x;
        }

        if (atisNoktasi != null)
        {
            float absX = Mathf.Abs(atisNoktasiYerelPos.x);

            atisNoktasi.localPosition = new Vector3(
                solaBakiyor ? -absX : absX,
                atisNoktasiYerelPos.y,
                atisNoktasiYerelPos.z
            );
        }
    }


    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.85f, 0.4f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, atisMesafesi);

        Gizmos.color = new Color(1f, 0.45f, 0.2f, 0.30f);
        Gizmos.DrawWireSphere(transform.position, geriCekilmeMesafesi);
    }
}