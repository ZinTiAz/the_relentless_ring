using UnityEngine;

public class XpKristali : MonoBehaviour
{
    [Header("Ayarlar")]
    public int xpDegeri = 24;
    public float cekimMesafesi = 3f;
    public float baslangicCekimHizi = 4.5f;
    public float maksimumCekimHizi = 16f;
    public float cekimIvmesi = 24f;

    [Header("Görsel İyileştirme")]
    public bool yerSuzulmesiAktif = true;
    public float suzulmeGenlik = 0.06f;
    public float suzulmeHizi = 3.2f;
    public bool cekilirkenKuyrukEkle = true;
    public float kuyrukSuresi = 0.11f;
    public float kuyrukKalinligi = 0.08f;
    public bool yuksekXpTonlamasi = true;
    public int yuksekXpEsigi = 45;
    public Color yuksekXpRengi = new Color(0.35f, 1f, 0.78f, 1f);

    private static Transform cachedPlayerTransform;
    private static PlayerMovement cachedPlayerScript;
    private static Material cachedTrailMat;

    private Transform player;
    private PlayerMovement playerScript;

    private SpriteRenderer sr;
    private TrailRenderer trail;

    private Vector3 temelScale = Vector3.one;
    private Color temelRenk = Color.white;

    private float fazKaymasi;
    private float anlikCekimHizi;

    private bool cekiliyorMu;
    private bool toplandiMi;
    private bool yuksekXpAktif;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();

        if (sr == null)
            sr = GetComponent<SpriteRenderer>();

        temelScale = transform.localScale;

        if (Mathf.Approximately(temelScale.x, 0f) ||
            Mathf.Approximately(temelScale.y, 0f))
        {
            temelScale = Vector3.one;
        }

        if (Mathf.Approximately(temelScale.z, 0f))
            temelScale.z = 1f;

        fazKaymasi = Random.Range(0f, Mathf.PI * 2f);

        TrailMateryaliniHazirla();
    }

    private void Start()
    {
        xpDegeri = Mathf.Max(1, xpDegeri);
        anlikCekimHizi = Mathf.Max(0f, baslangicCekimHizi);

        OyuncuReferansiniAl();
        GorselBaslangiciAyarla();
    }

    private static void TrailMateryaliniHazirla()
    {
        if (cachedTrailMat != null)
            return;

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader != null)
        {
            cachedTrailMat = new Material(shader);
            cachedTrailMat.name = "XP_Trail_Material";
        }
    }

    private void GorselBaslangiciAyarla()
    {
        if (sr != null)
            temelRenk = sr.color;

        YuksekXpGorseliniGuncelle();

        if (!cekilirkenKuyrukEkle)
            return;

        GameObject trailObj = new GameObject("XP_Kuyruk");

        trailObj.transform.SetParent(transform, false);
        trailObj.transform.localPosition = Vector3.zero;
        trailObj.transform.localScale = Vector3.one;

        trail = trailObj.AddComponent<TrailRenderer>();

        trail.time = Mathf.Max(0.01f, kuyrukSuresi);
        trail.minVertexDistance = 0.03f;
        trail.startWidth = Mathf.Max(0.001f, kuyrukKalinligi);
        trail.endWidth = 0.005f;
        trail.numCapVertices = 2;
        trail.emitting = false;

        if (sr != null)
        {
            trail.sortingLayerID = sr.sortingLayerID;
            trail.sortingOrder = sr.sortingOrder - 1;
        }

        if (cachedTrailMat != null)
            trail.sharedMaterial = cachedTrailMat;

        Color kRenk = sr != null ? sr.color : Color.yellow;

        trail.startColor = new Color(kRenk.r, kRenk.g, kRenk.b, 0.55f);
        trail.endColor = new Color(kRenk.r, kRenk.g, kRenk.b, 0f);
    }

    private void YuksekXpGorseliniGuncelle()
    {
        yuksekXpAktif = yuksekXpTonlamasi && xpDegeri >= yuksekXpEsigi;

        if (yuksekXpAktif)
        {
            temelScale = transform.localScale * 1.22f;

            if (sr != null)
            {
                temelRenk = yuksekXpRengi;
                sr.color = temelRenk;
            }
        }
        else
        {
            if (sr != null)
            {
                sr.color = temelRenk;
            }
        }

        transform.localScale = temelScale;
    }

    private void OyuncuReferansiniAl()
    {
        if (cachedPlayerTransform == null || cachedPlayerScript == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null)
            {
                PlayerMovement bulunanOyuncu = p.GetComponent<PlayerMovement>();

                if (bulunanOyuncu == null)
                    bulunanOyuncu = p.GetComponentInParent<PlayerMovement>();

                if (bulunanOyuncu != null)
                {
                    cachedPlayerScript = bulunanOyuncu;
                    cachedPlayerTransform = bulunanOyuncu.transform;
                }
            }
        }

        player = cachedPlayerTransform;
        playerScript = cachedPlayerScript;
    }

    public void SetXP(int yeniDeger)
    {
        xpDegeri = Mathf.Max(1, yeniDeger);
        YuksekXpGorseliniGuncelle();
    }

    private void Update()
    {
        if (toplandiMi || Time.timeScale == 0f)
            return;

        if (player == null || playerScript == null)
        {
            OyuncuReferansiniAl();

            if (player == null)
                return;
        }

        float aktifMenzil = playerScript != null
            ? playerScript.HesaplaToplamaMenzili(Mathf.Max(0f, cekimMesafesi))
            : Mathf.Max(0f, cekimMesafesi);

        float mesafe = Vector2.Distance(transform.position, player.position);

        if (mesafe <= aktifMenzil && !cekiliyorMu)
        {
            cekiliyorMu = true;

            if (trail != null)
                trail.emitting = true;
        }

        if (cekiliyorMu)
        {
            CekimGuncelle();
        }
        else if (yerSuzulmesiAktif)
        {
            SuzulmeGuncelle();
        }
    }

    private void CekimGuncelle()
    {
        float delta = Time.deltaTime;

        anlikCekimHizi = Mathf.MoveTowards(
            anlikCekimHizi,
            Mathf.Max(baslangicCekimHizi, maksimumCekimHizi),
            Mathf.Max(0f, cekimIvmesi) * delta
        );

        transform.position = Vector2.MoveTowards(
            transform.position,
            player.position,
            anlikCekimHizi * delta
        );

        float hizOrani = Mathf.InverseLerp(
            baslangicCekimHizi,
            Mathf.Max(baslangicCekimHizi, maksimumCekimHizi),
            anlikCekimHizi
        );

        float gerilme = Mathf.Lerp(1f, 0.84f, hizOrani);

        transform.localScale = new Vector3(
            temelScale.x * (2f - gerilme),
            temelScale.y * gerilme,
            temelScale.z
        );
    }

    private void SuzulmeGuncelle()
    {
        float dalga = Mathf.Sin(
            (Time.time + fazKaymasi) * suzulmeHizi
        );

        transform.position += Vector3.up *
            (dalga * suzulmeGenlik * Time.deltaTime);

        float nabiz = 1f + dalga * 0.06f;

        transform.localScale = new Vector3(
            temelScale.x * nabiz,
            temelScale.y * nabiz,
            temelScale.z
        );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (toplandiMi || other == null)
            return;

        PlayerMovement hedefOyuncu =
            other.GetComponentInParent<PlayerMovement>();

        if (hedefOyuncu == null)
            hedefOyuncu = other.GetComponent<PlayerMovement>();

        if (hedefOyuncu == null && other.CompareTag("Player"))
            hedefOyuncu = playerScript;

        if (hedefOyuncu != null)
            XPTopla(hedefOyuncu);
    }

    private void XPTopla(PlayerMovement hedefOyuncu)
    {
        if (toplandiMi)
            return;

        toplandiMi = true;

        hedefOyuncu.PuanEkle(xpDegeri);

        if (trail != null)
        {
            trail.emitting = false;
            trail.transform.SetParent(null);
            trail.transform.localScale = Vector3.one;

            Destroy(
                trail.gameObject,
                Mathf.Max(0.05f, trail.time)
            );
        }

        Destroy(gameObject);
    }
}