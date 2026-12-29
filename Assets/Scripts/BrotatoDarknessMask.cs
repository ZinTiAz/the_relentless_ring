using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyuncuyu merkez alan, gerçek dairesel ve renk katmanlý karanlýk maskesi.
/// Kamera görüntüsünün üzerine çizilir; karakterin konumunu ekran koordinatýnda takip eder.
/// </summary>
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class BrotatoDarknessMask : MonoBehaviour
{
    private const int MaxSources = 12;

    [Header("Baðlantýlar")]
    public Transform hedef;
    public Shader darknessShader;
    public KameraTakip mevcutKameraTakip;

    [Tooltip("Iþýk merkezini karakterin ayaklarýna yaklaþtýrmak için dünya koordinatýnda ofset.")]
    public Vector2 hedefKonumOfseti = Vector2.zero;

    [Header("Dairesel Alan ve 3 Karanlýk Halka")]
    [Tooltip("Yarýçaplar ekran yüksekliðine oranlýdýr. 0.34 yarýçap = ekran yüksekliðinin %68'i çap.")]
    public Vector4 halkaYaricaplari = new Vector4(0.30f, 0.46f, 0.68f, 1.05f);

    [Tooltip("Merkez, iç halka, orta halka ve dýþ halka opaklýklarý. Daha yüksek deðer daha koyu görünür.")]
    public Vector4 icBolgeAlphalari = new Vector4(0.015f, 0.075f, 0.19f, 0.34f);

    [Tooltip("Son halkanýn dýþýndaki alanýn opaklýðý. Düþük tutulursa zemin ve düþman silüetleri belli belirsiz görünür.")]
    [Range(0f, 0.9f)] public float disBolgeAlfa = 0.52f;

    [Range(0.001f, 0.04f)]
    [Tooltip("Halka sýnýrlarýnýn hafif yumuþatýlmasý. Çok yükseltme; katmanlý görünüm kaybolur.")]
    public float gecisYumusakligi = 0.008f;

    [Range(0.75f, 1.25f)]
    [Tooltip("1 = gerçek daire. Ekran oraný ayrýca otomatik düzeltilir.")]
    public float ovalOrani = 1f;

    [Range(0f, 0.35f)]
    public float merkezEkKararma = 0f;

    [Header("Doðal Yeþil / Zeytin Renk Katmanlarý")]
    public Color merkezRengi = new Color(0.43f, 0.46f, 0.52f, 1f);
    public Color icHalkaRengi = new Color(0.32f, 0.35f, 0.42f, 1f);
    public Color ortaHalkaRengi = new Color(0.22f, 0.24f, 0.30f, 1f);
    public Color disHalkaRengi = new Color(0.13f, 0.15f, 0.20f, 1f);
    public Color enDisBolgeRengi = new Color(0.075f, 0.085f, 0.12f, 1f);

    [Header("Düþman ve Obje Çevresi Organik Iþýklar")]
    [Tooltip("Açýkken BrotatoDarknessSource bileþeni taþýyan düþmanlarýn çevresinde asimetrik, çok parçalý ýþýk kümeleri oluþturulur.")]
    public bool ekKaynaklariKullan = true;

    [Range(1, MaxSources)]
    public int maksimumEkKaynak = 8;

    [Range(0.03f, 0.25f)]
    public float kaynakGuncellemeAraligi = 0.06f;

    [Header("Çizim Sýralamasý")]
    [Tooltip("Bu Sorting Layer karakter ve düþmanlarýn üstünde, üstte kalmasý istenen efektlerin altýnda olmalý.")]
    public string karanlikSortingLayer = "Default";

    [Range(90, 125)]
    public int karanlikSortingOrder = 110;

    [Range(0.1f, 5f)]
    public float kameraOnuMesafesi = 1.5f;

    [Tooltip("Açýkken KameraTakip içindeki eski kenar kararmasý ve URP Vignette kapatýlýr.")]
    public bool eskiKameraKararmasiniOtomatikKapat = true;

    private Camera cam;
    private Transform overlayTransform;
    private SpriteRenderer overlayRenderer;
    private Sprite overlaySprite;
    private Texture2D overlayTexture;
    private Material overlayMaterial;

    private float sourceRefreshTimer;
    private float nextTargetSearchTime;
    private float lastWidth;
    private float lastHeight;

    private readonly Vector4[] sourceData = new Vector4[MaxSources];
    private readonly Vector4[] sourceShapeData = new Vector4[MaxSources];
    private readonly Vector4[] sourceColorData = new Vector4[MaxSources];
    private readonly float[] sourceDistances = new float[MaxSources];

    private static readonly int PlayerUVId = Shader.PropertyToID("_PlayerUV");
    private static readonly int AspectId = Shader.PropertyToID("_Aspect");
    private static readonly int OvalId = Shader.PropertyToID("_OvalFactor");
    private static readonly int RadiiId = Shader.PropertyToID("_BandRadii");
    private static readonly int AlphasId = Shader.PropertyToID("_BandAlpha");
    private static readonly int OuterAlphaId = Shader.PropertyToID("_OuterAlpha");
    private static readonly int WidthId = Shader.PropertyToID("_BandWidth");
    private static readonly int SourceCountId = Shader.PropertyToID("_SourceCount");
    private static readonly int SourcesId = Shader.PropertyToID("_Sources");
    private static readonly int SourceShapeId = Shader.PropertyToID("_SourceShape");
    private static readonly int SourceColorId = Shader.PropertyToID("_SourceColor");
    private static readonly int CenterDarkeningId = Shader.PropertyToID("_CenterDarkening");
    private static readonly int CenterColorId = Shader.PropertyToID("_CenterColor");
    private static readonly int InnerColorId = Shader.PropertyToID("_InnerColor");
    private static readonly int MiddleColorId = Shader.PropertyToID("_MiddleColor");
    private static readonly int OuterRingColorId = Shader.PropertyToID("_OuterRingColor");
    private static readonly int OutsideColorId = Shader.PropertyToID("_OutsideColor");

    private void Awake()
    {
        cam = GetComponent<Camera>();

        if (cam == null || !cam.orthographic)
        {
            Debug.LogError("BrotatoDarknessMask: Bu sistem Orthographic kamera gerektirir.", this);
            enabled = false;
            return;
        }

        if (mevcutKameraTakip == null)
            mevcutKameraTakip = GetComponent<KameraTakip>();

        if (hedef == null && mevcutKameraTakip != null)
            hedef = mevcutKameraTakip.hedef;

        if (hedef == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                hedef = player.transform;
        }

        if (darknessShader == null)
            darknessShader = Shader.Find("Hidden/RelentlessRing/BrotatoDarknessMask");

        if (darknessShader == null)
        {
            Debug.LogError("BrotatoDarknessMask shader bulunamadý. Shader dosyasýnýn adýný ve konumunu kontrol et.", this);
            enabled = false;
            return;
        }

        CreateOverlay();
        ApplyMaterialValues();
        RefreshSources();

        if (eskiKameraKararmasiniOtomatikKapat && mevcutKameraTakip != null)
            mevcutKameraTakip.HariciKaranlikMaskesiniEtkinlestir(karanlikSortingOrder, karanlikSortingLayer);
    }

    private void OnEnable()
    {
        if (overlayRenderer != null)
            overlayRenderer.enabled = true;
    }

    private void OnDisable()
    {
        if (overlayRenderer != null)
            overlayRenderer.enabled = false;

        if (eskiKameraKararmasiniOtomatikKapat && mevcutKameraTakip != null)
            mevcutKameraTakip.HariciKaranlikMaskesiniDevreDisiBirak();
    }

    private void CreateOverlay()
    {
        GameObject overlay = new GameObject("Brotato_DarknessMask");
        overlayTransform = overlay.transform;
        overlayTransform.SetParent(transform, false);
        overlayTransform.localPosition = new Vector3(0f, 0f, kameraOnuMesafesi);
        overlayTransform.localRotation = Quaternion.identity;

        overlayRenderer = overlay.AddComponent<SpriteRenderer>();

        overlayTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        overlayTexture.name = "Brotato_Darkness_WhitePixel";
        overlayTexture.wrapMode = TextureWrapMode.Clamp;
        overlayTexture.filterMode = FilterMode.Point;
        overlayTexture.SetPixel(0, 0, Color.white);
        overlayTexture.Apply(false, true);

        overlaySprite = Sprite.Create(
            overlayTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f
        );
        overlaySprite.name = "Brotato_Darkness_UnitSprite";

        overlayRenderer.sprite = overlaySprite;
        overlayRenderer.color = Color.white;
        ApplySortingSettings();

        overlayMaterial = new Material(darknessShader);
        overlayMaterial.name = "Brotato_Darkness_RuntimeMaterial";
        overlayRenderer.sharedMaterial = overlayMaterial;

        UpdateOverlaySize(true);
    }

    private void ApplySortingSettings()
    {
        if (overlayRenderer == null)
            return;

        if (SortingLayerExists(karanlikSortingLayer))
        {
            overlayRenderer.sortingLayerName = karanlikSortingLayer;
        }
        else
        {
            Debug.LogWarning("BrotatoDarknessMask: Sorting Layer bulunamadý: " + karanlikSortingLayer + ". Default kullanýlacak.", this);
            overlayRenderer.sortingLayerName = "Default";
        }

        overlayRenderer.sortingOrder = karanlikSortingOrder;
    }

    private static bool SortingLayerExists(string layerName)
    {
        if (string.IsNullOrWhiteSpace(layerName))
            return false;

        SortingLayer[] layers = SortingLayer.layers;
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].name == layerName)
                return true;
        }

        return false;
    }

    private Vector4 GetSafeRadii()
    {
        float x = Mathf.Clamp(halkaYaricaplari.x, 0.02f, 1.5f);
        float y = Mathf.Clamp(Mathf.Max(halkaYaricaplari.y, x + 0.01f), 0.03f, 1.7f);
        float z = Mathf.Clamp(Mathf.Max(halkaYaricaplari.z, y + 0.01f), 0.04f, 1.9f);
        float w = Mathf.Clamp(Mathf.Max(halkaYaricaplari.w, z + 0.01f), 0.05f, 2.2f);
        return new Vector4(x, y, z, w);
    }

    private Vector4 GetSafeAlphas()
    {
        return new Vector4(
            Mathf.Clamp01(icBolgeAlphalari.x),
            Mathf.Clamp01(icBolgeAlphalari.y),
            Mathf.Clamp01(icBolgeAlphalari.z),
            Mathf.Clamp01(icBolgeAlphalari.w)
        );
    }

    private void ApplyMaterialValues()
    {
        if (overlayMaterial == null)
            return;

        overlayMaterial.SetVector(RadiiId, GetSafeRadii());
        overlayMaterial.SetVector(AlphasId, GetSafeAlphas());
        overlayMaterial.SetFloat(OuterAlphaId, Mathf.Clamp01(disBolgeAlfa));
        overlayMaterial.SetFloat(WidthId, Mathf.Clamp(gecisYumusakligi, 0.001f, 0.04f));
        overlayMaterial.SetFloat(OvalId, Mathf.Clamp(ovalOrani, 0.75f, 1.25f));
        overlayMaterial.SetFloat(CenterDarkeningId, Mathf.Clamp(merkezEkKararma, 0f, 0.35f));
        overlayMaterial.SetColor(CenterColorId, merkezRengi);
        overlayMaterial.SetColor(InnerColorId, icHalkaRengi);
        overlayMaterial.SetColor(MiddleColorId, ortaHalkaRengi);
        overlayMaterial.SetColor(OuterRingColorId, disHalkaRengi);
        overlayMaterial.SetColor(OutsideColorId, enDisBolgeRengi);
    }

    private void LateUpdate()
    {
        if (cam == null || overlayMaterial == null || overlayTransform == null)
            return;

        if (hedef == null && Time.unscaledTime >= nextTargetSearchTime)
        {
            nextTargetSearchTime = Time.unscaledTime + 1f;

            if (mevcutKameraTakip != null && mevcutKameraTakip.hedef != null)
                hedef = mevcutKameraTakip.hedef;
            else
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    hedef = player.transform;
            }
        }

        UpdateOverlaySize(false);
        ApplySortingSettings();
        overlayTransform.localPosition = new Vector3(0f, 0f, kameraOnuMesafesi);

        Vector3 targetPosition = hedef != null
            ? hedef.position + (Vector3)hedefKonumOfseti
            : transform.position + transform.forward * 10f;

        Vector3 viewport = cam.WorldToViewportPoint(targetPosition);
        overlayMaterial.SetVector(PlayerUVId, new Vector4(viewport.x, viewport.y, 0f, 0f));
        overlayMaterial.SetFloat(AspectId, cam.aspect);
        ApplyMaterialValues();

        sourceRefreshTimer -= Time.unscaledDeltaTime;
        if (sourceRefreshTimer <= 0f)
        {
            sourceRefreshTimer = Mathf.Max(0.05f, kaynakGuncellemeAraligi);
            RefreshSources();
        }
    }

    private void UpdateOverlaySize(bool force)
    {
        if (cam == null || overlayTransform == null)
            return;

        float width = cam.orthographicSize * 2f * cam.aspect;
        float height = cam.orthographicSize * 2f;

        if (!force && Mathf.Approximately(width, lastWidth) && Mathf.Approximately(height, lastHeight))
            return;

        lastWidth = width;
        lastHeight = height;
        overlayTransform.localScale = new Vector3(width, height, 1f);
    }

    private void RefreshSources()
    {
        for (int i = 0; i < MaxSources; i++)
        {
            sourceData[i] = Vector4.zero;
            sourceShapeData[i] = Vector4.zero;
            sourceColorData[i] = Vector4.zero;
            sourceDistances[i] = float.MaxValue;
        }

        if (overlayMaterial == null)
            return;

        if (!ekKaynaklariKullan || hedef == null)
        {
            overlayMaterial.SetFloat(SourceCountId, 0f);
            overlayMaterial.SetVectorArray(SourcesId, sourceData);
            overlayMaterial.SetVectorArray(SourceShapeId, sourceShapeData);
            overlayMaterial.SetVectorArray(SourceColorId, sourceColorData);
            return;
        }

        Vector2 playerPosition = hedef.position;
        int count = 0;
        List<BrotatoDarknessSource> registered = BrotatoDarknessSource.ActiveSources;

        for (int i = registered.Count - 1; i >= 0; i--)
        {
            BrotatoDarknessSource source = registered[i];
            if (source == null || !source.isActiveAndEnabled || source.transform == hedef)
                continue;

            Vector3 sourceViewport = cam.WorldToViewportPoint(source.transform.position);
            if (sourceViewport.z <= 0f || sourceViewport.x < -0.12f || sourceViewport.x > 1.12f ||
                sourceViewport.y < -0.12f || sourceViewport.y > 1.12f)
                continue;

            float distance = ((Vector2)source.transform.position - playerPosition).sqrMagnitude;
            float normalizedRadius = source.yaricap / Mathf.Max(0.01f, cam.orthographicSize * 2f);
            Vector4 data = new Vector4(
                sourceViewport.x,
                sourceViewport.y,
                normalizedRadius,
                source.guc
            );

            // x=tohum, y=kenar düzensizliði, z=parçalarýn yayýlmasý, w=parça gücü.
            Vector4 shape = new Vector4(
                source.SekilTohumu,
                source.organiklik,
                source.yayilma,
                source.parcaGucu
            );

            Color tint = source.isikRengi;
            Vector4 color = new Vector4(tint.r, tint.g, tint.b, tint.a);

            InsertNearest(data, shape, color, distance, ref count);
        }

        overlayMaterial.SetFloat(SourceCountId, count);
        overlayMaterial.SetVectorArray(SourcesId, sourceData);
        overlayMaterial.SetVectorArray(SourceShapeId, sourceShapeData);
        overlayMaterial.SetVectorArray(SourceColorId, sourceColorData);
    }

    private void InsertNearest(Vector4 data, Vector4 shape, Vector4 color, float distance, ref int count)
    {
        int limit = Mathf.Clamp(maksimumEkKaynak, 1, MaxSources);
        int insertAt = count;

        if (count < limit)
            count++;
        else
        {
            if (distance >= sourceDistances[count - 1])
                return;
            insertAt = count - 1;
        }

        while (insertAt > 0 && distance < sourceDistances[insertAt - 1])
        {
            sourceDistances[insertAt] = sourceDistances[insertAt - 1];
            sourceData[insertAt] = sourceData[insertAt - 1];
            sourceShapeData[insertAt] = sourceShapeData[insertAt - 1];
            sourceColorData[insertAt] = sourceColorData[insertAt - 1];
            insertAt--;
        }

        sourceDistances[insertAt] = distance;
        sourceData[insertAt] = data;
        sourceShapeData[insertAt] = shape;
        sourceColorData[insertAt] = color;
    }

    private void OnDestroy()
    {
        if (overlayTransform != null)
            Destroy(overlayTransform.gameObject);
        if (overlayMaterial != null)
            Destroy(overlayMaterial);
        if (overlaySprite != null)
            Destroy(overlaySprite);
        if (overlayTexture != null)
            Destroy(overlayTexture);
    }
}
