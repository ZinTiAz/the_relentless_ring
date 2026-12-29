using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveManager : MonoBehaviour
{
    public enum DalgaModu
    {
        Normal,
        ZorluMucadele,
        FarmDalgasi,
        MiniBoss,
        FinalBoss,
        ElitDalgasi,
        SuruDalgasi
    }

    private enum DalgaDurumu
    {
        Hazirlaniyor,
        Aktif,
        Magaza,
        Zafer
    }

    private sealed class WavePlan
    {
        public string baslik;
        public float spawnInterval;
        public int spawnBudget;
        public int aliveBonus;
        public float healthMultiplier = 1f;
        public float damageMultiplier = 1f;
        public float speedMultiplier = 1f;
        public float[] weights;
        public int[] caps;
        public int eliteEnemyIndex = -1;
        public float eliteHealthMultiplier = 2f;
        public float eliteDamageMultiplier = 1.4f;
        public float eliteSpeedMultiplier = 1.12f;
    }

    // =========================================================
    // INSPECTOR - DUSMAN HAVUZU
    // =========================================================

    [Header("Düþman Havuzu")]
    [Tooltip("0: Yarasa, 1: Okçu, 2: Dash Tazý, 3: Tank, 4: MinikEnemy1, 5: BalikEnemy, 6: MinikEnemy2, 7: DibineGirincePatlayanBitki, 8: SabitDuranHavaTopuMisali. Eski ilk beþ sýrayý deðiþtirme.")]
    public GameObject[] enemyPrefabs = new GameObject[9];

    [Header("Boss Ayarlarý")]
    public GameObject miniBossPrefab;
    public GameObject finalBossPrefab;

    [Header("Test Ayarý")]
    [Range(0, 30)]
    public int testBaslangicDalgasi = 0;

    [Header("Boss UI")]
    public GameObject bossBarPanel;
    public Image bossHealthFill;
    public TMP_Text bossNameText;

    // =========================================================
    // INSPECTOR - ARENA / OYUNCU
    // =========================================================

    [Header("Oyuncu ve Arena")]
    public Transform player;
    [Tooltip("Normal düþmanlarýn oyuncunun mevcut konumuna minimum doðum uzaklýðý. Bu mesafe hiçbir durumda altýna düþürülmez.")]
    public float spawnRadius = 7.5f;

    public int maxWave = 30;
    public int firstMiniBossWave = 10;
    public int secondMiniBossWave = 20;

    [Header("Dalga Süreleri")]
    public float dalga1Suresi = 20f;
    public float tabanDalgaSuresi = 25f;
    public float dalgaBasinaEkSure = 0.55f;
    public float maxNormalDalgaSuresi = 38f;
    public float zorluBlokEkSure = 4f;
    public float farmDalgasiSuresi = 28f;
    public float bossDalgasiSuresi = 55f;

    [Tooltip("Süre bittiðinde hayatta kalan düþmanlar temizlensin mi?")]
    public bool sureBitinceKalanDusmanlariTemizle = true;

    [Header("Özel Dalga Aralýklarý")]
    public int zorluBlokBaslangic = 4;
    public int zorluBlokBitis = 6;
    public int[] farmDalgalari = { 8, 14, 22, 27 };
    public int[] elitDalgalari = { 15, 25 };
    public int[] suruDalgalari = { 18, 28 };

    [Header("Doðum Uyarýsý")]
    [Tooltip("Doðum iþaretinin ekranda kalacaðý süre.")]
    public float dogumUyariSuresi = 0.85f;

    [Tooltip("Boss doðum uyarýsýna eklenecek süre.")]
    public float bossEkUyariSuresi = 0.65f;

    [Tooltip("Doðum uyarýsýnýn taban yarýçapý.")]
    public float uyariHalkaYaricapi = 0.85f;

    [Tooltip("Normal doðum iþaretinin ana rengi. Kan kýrmýzýsý önerilir.")]
    public Color normalUyariRengi =
        new Color(0.72f, 0.025f, 0.095f, 1f);

    [Tooltip("Boss doðum iþaretinin rengi.")]
    public Color bossUyariRengi =
        new Color(0.88f, 0.035f, 0.28f, 1f);

    [Tooltip("Elit düþman doðum iþaretinin rengi.")]
    public Color elitUyariRengi =
        new Color(0.95f, 0.12f, 0.38f, 1f);

    [Tooltip("Doðum halkalarýnýn kalýnlýðý. Eski ince turuncu çizgiler yerine daha dolgun halkalar kullanýlýr.")]
    [Range(0.04f, 0.25f)]
    public float uyariCizgiKalinligi = 0.12f;

    [Tooltip("Doðum halkalarýnýn zemin üzerindeki basýklýðý.")]
    [Range(0.4f, 1f)]
    public float uyariYassilik = 0.68f;

    [Tooltip("Doðum halkalarýnýn Sorting Order deðeri.")]
    public int uyariSortingOrder = 8;

    [Header("Arena Sýnýrlarý")]
    public Vector2 minArenaIcSiniri =
        new Vector2(-12.5f, -7.8f);

    public Vector2 maxArenaIcSiniri =
        new Vector2(12.5f, 7.8f);

    [Tooltip("Eski ayar korunur. Gerçek minimum mesafe spawnRadius deðerinden küçük olamaz.")]
    public float oyuncuyaMinDogumMesafesi = 4f;

    [Tooltip("Doðum yapýlmayacak duvar, kaya ve engel katmanlarýný seç. Boþ býrakýlýrsa katman kontrolü yapýlmaz.")]
    public LayerMask dogumEngelLayerMask;

    [Tooltip("Ýki uyarý/doðum noktasýnýn birbirine minimum uzaklýðý.")]
    public float dogumNoktasiMinMesafesi = 1.8f;

    [Tooltip("Güvenli doðum noktasý bulmak için aday deneme sayýsý.")]
    [Range(20, 160)]
    public int dogumPozisyonuDenemeSayisi = 90;

    [Header("Doðum Güvenliði")]
    [Tooltip("0 ise spawnRadius kullanýlýr. Pozitif bir deðer girilirse minimum uzaklýðý artýrýr, azaltmaz.")]
    public float uyariSirasindaMinMesafe = 0f;

    [Tooltip("Uyarýdan sonra oyuncu o konuma yaklaþmýþsa ayný yerde doðmak yerine yeni nokta aranýr.")]
    [Range(1, 10)]
    public int dogumYenidenDenemeSayisi = 5;

    [Tooltip("Doðum noktasýnýn etrafýndaki engel kontrolüne eklenecek boþluk.")]
    public float dogumGuvenlikPayi = 0.2f;

    [Tooltip("Hareket eden oyuncunun gelecekteki konumu kaç saniye öngörülsün?")]
    [Range(0.05f, 0.8f)]
    public float oyuncuKonumTahminSuresi = 0.38f;

    [Tooltip("Hareket/dash rotasýnýn doðum noktasýna fazla yaklaþmasýný önleyen mesafe.")]
    [Range(0.5f, 3f)]
    public float oyuncuHareketKoridoruBoslugu = 1.6f;

    [Header("Düþman Sýnýrlarý")]
    public float dalgaBasinaCanArtisi = 0.045f;
    public float dalgaBasinaHasarArtisi = 0.022f;

    public int maxAyniAndaCanliDusman = 38;

    [Tooltip("Farm dalgalarýnda normal canlý düþman sýnýrýna eklenecek sayý.")]
    public int farmEkDusmanLimiti = 8;

    [Tooltip("Sürü dalgalarýnda normal canlý düþman sýnýrýna eklenecek sayý.")]
    public int suruEkDusmanLimiti = 10;

    // =========================================================
    // INSPECTOR - UI
    // =========================================================

    [Header("UI")]
    [Tooltip("Üst orta alanda yalnýzca DALGA 01 / 30 bilgisini gösterir.")]
    public TMP_Text waveText;

    [Tooltip("Dalga numarasýnýn altýnda kalan süreyi 00:20 biçiminde gösterir.")]
    public TMP_Text waveTimerText;

    [Tooltip("Sað üstte yalnýzca canlý düþman sayýsýný gösteren büyük sayý TMP nesnesi.")]
    public TMP_Text enemyCountText;

    [Tooltip("Sabit küçük baþlýk: CANLI DÜÞMAN.")]
    public TMP_Text enemyCountLabelText;

    [Tooltip("Düþman sayýsýnýn yanýndaki kafatasý Image bileþeni.")]
    public Image enemyCountIcon;

    [Header("Düþman Sayacý Renkleri")]
    public Color enemyCountDusukRenk =
        new Color(0.78f, 0.69f, 0.74f, 1f);

    public Color enemyCountYogunRenk =
        new Color(0.88f, 0.38f, 0.49f, 1f);

    public Color enemyCountTehlikeRenk =
        new Color(0.96f, 0.16f, 0.28f, 1f);

    [Header("Oyun Ýçi HUD Görünürlüðü")]
    [Tooltip("GameplayHUD ana nesnesindeki CanvasGroup. Dalga duyurusu sýrasýnda gizlenir, duyuru bitince açýlýr.")]
    public CanvasGroup gameplayHudCanvasGroup;

    [Tooltip("Player altýndaki HpBar kök nesnesine eklenen CanvasGroup. Dalga duyurusu sýrasýnda gizlenir ve HUD ile birlikte görünür.")]
    public CanvasGroup playerHealthBarCanvasGroup;

    [Min(0f)]
    [Tooltip("Dalga duyurusu bittikten sonra HUD'ýn görünme süresi.")]
    public float gameplayHudGirisSuresi = 0.35f;

    [Tooltip("WaveHUDBackground üzerindeki koyu arka plan Image bileþeni.")]
    public Image waveHudBackground;

    [Tooltip("HUD panelinin varsayýlan koyu bordo-siyah rengi.")]
    public Color waveHudBackgroundRengi =
        new Color(0.055f, 0.035f, 0.055f, 0.86f);

    [Tooltip("Eski tek satýrlýk duyuru metni. Yeni panel kullanýlmýyorsa yedek olarak çalýþýr.")]
    public TMP_Text waveNoticeText;

    [Header("Dalga Duyuru Paneli")]
    [Tooltip("Canvas altýndaki yeni WaveNoticePanel kök nesnesi.")]
    public GameObject waveNoticePanel;

    [Tooltip("Panelin CanvasGroup bileþeni. Boþ býrakýlýrsa kod otomatik ekler.")]
    public CanvasGroup waveNoticeCanvasGroup;

    [Tooltip("Panelin arka plan Image bileþeni.")]
    public Image waveNoticeBackground;

    [Tooltip("Panelin renkli vurgu þeridi veya dekoratif Image bileþeni.")]
    public Image waveNoticeAccent;

    [Tooltip("Örn. DALGA 01 / 30")]
    public TMP_Text waveNoticeKickerText;

    [Tooltip("Her dalgaya özel büyük baþlýk.")]
    public TMP_Text waveNoticeTitleText;

    [Tooltip("NORMAL DALGA, KAN HASADI, ELÝT gibi dalga türü.")]
    public TMP_Text waveNoticeTypeText;

    [Tooltip("Dalganýn atmosferik kýsa cümlesi.")]
    public TMP_Text waveNoticeDescriptionText;

    [Min(0.5f)]
    public float waveNoticeGosterimSuresi = 2.25f;

    [Min(0.05f)]
    public float waveNoticeGirisSuresi = 0.32f;

    [Min(0.05f)]
    public float waveNoticeCikisSuresi = 0.42f;

    [Header("HUD Kan Çizgisi Animasyonu")]
    [Tooltip("WaveHUDBackground altýndaki BloodAccentLine Image nesnesi.")]
    public Image bloodAccentLine;

    [Tooltip("Ýlk dalgalarda kullanýlacak soluk, kirli kan rengi.")]
    public Color hudKanCizgisiBaslangicRengi =
        new Color(0.43f, 0.17f, 0.23f, 0.88f);

    [Tooltip("Son dalgalarda kullanýlacak daha yoðun kan kýrmýzýsý.")]
    public Color hudKanCizgisiSonRengi =
        new Color(0.76f, 0.035f, 0.13f, 0.96f);

    [Tooltip("Çizginin parlaklýk nabzý.")]
    [Range(0f, 0.4f)]
    public float hudKanCizgisiNabizMiktari = 0.14f;

    [Tooltip("Çizginin nabýz hýzý.")]
    [Range(0.1f, 5f)]
    public float hudKanCizgisiNabizHizi = 1.35f;

    [Tooltip("Ýki küçük kan damlasý arasýndaki minimum ve maksimum süre (saniye).")]
    public Vector2 hudKanDamlaAraligi = new Vector2(12f, 20f);

    [Tooltip("Kan damlasýnýn aþaðý süzülme süresi.")]
    [Range(0.25f, 2f)]
    public float hudKanDamlaDusmeSuresi = 0.85f;

    [Tooltip("Kan damlasýnýn çizgiden aþaðý ineceði mesafe (UI pikseli).")]
    [Range(4f, 32f)]
    public float hudKanDamlaDusmeMesafesi = 15f;

    [Tooltip("Kan damlasýnýn yaklaþýk geniþliði ve yüksekliði (UI pikseli).")]
    public Vector2 hudKanDamlaBoyutu = new Vector2(5f, 8f);

    [Header("Dalga Sonu Panelleri")]
    public GameObject shopPanel;
    public GameObject victoryPanel;

    // =========================================================
    // PUBLIC DURUM
    // =========================================================

    public int CurrentWave => currentWave;
    public DalgaModu AktifDalgaModu => aktifMod;
    public float RemainingWaveTime => Mathf.Max(0f, waveTimer);

    // =========================================================
    // PRIVATE DURUM
    // =========================================================

    private int currentWave;
    private int lastDisplayedSecond = -1;

    private DalgaModu aktifMod = DalgaModu.Normal;
    private DalgaDurumu dalgaDurumu = DalgaDurumu.Hazirlaniyor;

    private WavePlan aktifPlan;

    private int enemiesRemaining;
    private int activeSceneEnemies;
    private int pendingSpawns;
    private int scheduledRegularSpawns;

    private readonly int[] spawnedByType = new int[9];
    private readonly int[] pendingByType = new int[9];

    private float waveTimer;
    private float nextEnemySyncTime;

    private bool isWaveActive;
    private bool waveEnded;
    private bool isBossWaveCurrent;
    private bool spawnedAllEnemiesInWave;
    private bool nextWaveButtonUsed;

    private Vector2 previousPlayerPosition;
    private Vector2 sampledPlayerVelocity;
    private Rigidbody2D playerRb;

    private Coroutine waveRoutine;
    private Coroutine spawnRoutine;

    private Material cachedLineMat;

    private RectTransform waveNoticePanelRect;
    private Vector2 waveNoticeBasePosition;
    private Vector3 waveNoticeBaseScale = Vector3.one;

    private Color bloodLineTargetColor = new Color(0.43f, 0.17f, 0.23f, 0.88f);
    private Sprite generatedBloodDropSprite;
    private Texture2D generatedBloodDropTexture;

    private readonly List<GameObject> activeMarkers =
        new List<GameObject>();

    private readonly List<Vector2> reservedSpawnPositions =
        new List<Vector2>();

    private readonly HashSet<GameObject> registeredWaveObjects =
        new HashSet<GameObject>();

    // =========================================================
    // WAVE WEIGHT / CAP HELPERS
    // =========================================================

    private static float[] W(
        float bat = 0f,
        float archer = 0f,
        float dasher = 0f,
        float tank = 0f,
        float minik1 = 0f,
        float fish = 0f,
        float minik2 = 0f,
        float plant = 0f,
        float turret = 0f)
    {
        return new float[]
        {
            bat, archer, dasher, tank, minik1,
            fish, minik2, plant, turret
        };
    }

    private static int[] C(
        int bat = 999,
        int archer = 999,
        int dasher = 999,
        int tank = 999,
        int minik1 = 999,
        int fish = 999,
        int minik2 = 999,
        int plant = 999,
        int turret = 999)
    {
        return new int[]
        {
            bat, archer, dasher, tank, minik1,
            fish, minik2, plant, turret
        };
    }

    private static WavePlan P(
        string title,
        float interval,
        int budget,
        float[] weights,
        int[] caps = null,
        int aliveBonus = 0,
        float health = 1f,
        float damage = 1f,
        float speed = 1f,
        int eliteIndex = -1)
    {
        return new WavePlan
        {
            baslik = title,
            spawnInterval = interval,
            spawnBudget = budget,
            weights = weights,
            caps = caps ?? C(),
            aliveBonus = aliveBonus,
            healthMultiplier = health,
            damageMultiplier = damage,
            speedMultiplier = speed,
            eliteEnemyIndex = eliteIndex
        };
    }

    // =========================================================
    // AWAKE / START
    // =========================================================

    private void Awake()
    {
        Shader shader = Shader.Find("Sprites/Default");

        if (shader != null)
            cachedLineMat = new Material(shader);

        DalgaDuyuruPaneliniHazirla();
        KanCizgisiAnimasyonunuHazirla();
    }

    private void Start()
    {
        OyuncuReferansiniYenile();

        if (bloodAccentLine != null)
            StartCoroutine(KanCizgisiAnimasyonRutini());

        // HUD baþlangýçta gizli kalýr; ilk dalga duyurusu bittikten sonra açýlýr.
        GameplayHudAnindaGizle();

        // WaveHUDBackground varsayýlan beyaz Image renginde kalmasýn.
        if (waveHudBackground != null)
            waveHudBackground.color = waveHudBackgroundRengi;

        if (shopPanel != null)
            shopPanel.SetActive(false);

        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        if (bossBarPanel != null)
            bossBarPanel.SetActive(false);

        if (waveNoticePanel != null)
            waveNoticePanel.SetActive(false);

        if (waveNoticeText != null)
            waveNoticeText.gameObject.SetActive(false);

        if (player == null)
        {
            Debug.LogError(
                "WaveManager: Player bulunamadý. Player referansýný Inspector'dan baðla."
            );

            enabled = false;
            return;
        }

        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            Debug.LogError(
                "WaveManager: Düþman prefablarý atanmamýþ."
            );

            enabled = false;
            return;
        }

        if (enemyPrefabs.Length < 9)
        {
            Debug.LogWarning(
                "WaveManager: 9 düþman yuvasý bekleniyor. Ýlk 5 eski düþman sýrasýný koru; yeni düþmanlarý 5-8 indekslerine ekle."
            );
        }

        maxWave = Mathf.Clamp(maxWave, 1, 30);
        previousPlayerPosition = player.position;

        BaslatDalgaRutini();
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
        TemizleAktifUyarilar();

        if (cachedLineMat != null)
        {
            Destroy(cachedLineMat);
            cachedLineMat = null;
        }

        if (generatedBloodDropSprite != null)
        {
            Destroy(generatedBloodDropSprite);
            generatedBloodDropSprite = null;
        }

        if (generatedBloodDropTexture != null)
        {
            Destroy(generatedBloodDropTexture);
            generatedBloodDropTexture = null;
        }
    }

    // =========================================================
    // 30 DALGALIK PLAN
    // =========================================================

    private WavePlan DalgaPlaniniOlustur(int wave)
    {
        switch (wave)
        {
            // BOLUM 1 - TEMEL DUSMANLARI TANIT
            case 1:
                return P("ÝLK ÝZLER", 1.22f, 14,
                    W(bat: 100), C());

            case 2:
                return P("KÜÇÜK SÜRÜ", 1.05f, 17,
                    W(bat: 78, minik2: 28), C(minik2: 5));

            case 3:
                return P("KARANLIK DÝÞLER", 0.98f, 20,
                    W(bat: 68, minik1: 18, minik2: 38),
                    C(minik1: 4, minik2: 9));

            case 4:
                return P("ÝLK ATIÞ", 0.92f, 23,
                    W(bat: 58, archer: 10, minik1: 22, minik2: 36),
                    C(archer: 2, minik1: 6, minik2: 10));

            case 5:
                return P("AVCI KOÞUSU", 0.86f, 26,
                    W(bat: 48, archer: 16, dasher: 12, minik1: 18, minik2: 32),
                    C(archer: 3, dasher: 2, minik1: 7, minik2: 11));

            case 6:
                return P("MAVÝ YARIK", 0.82f, 28,
                    W(bat: 42, archer: 15, dasher: 17, minik1: 17, fish: 14, minik2: 30),
                    C(archer: 4, dasher: 3, fish: 2, minik1: 8, minik2: 12));

            case 7:
                return P("AÐIR GÖVDE", 0.78f, 30,
                    W(bat: 38, archer: 14, dasher: 15, tank: 6, minik1: 17, fish: 16, minik2: 27),
                    C(tank: 1, fish: 3, archer: 4, dasher: 4, minik1: 8, minik2: 13));

            case 8:
                return P("KAN HASADI", 0.52f, 42,
                    W(bat: 75, minik1: 22, minik2: 65),
                    C(), 8, 0.82f, 0.82f, 1.02f);

            case 9:
                return P("ÝLK KUÞATMA", 0.73f, 35,
                    W(bat: 38, archer: 15, dasher: 16, tank: 7, minik1: 18, fish: 14, minik2: 26),
                    C(tank: 2, fish: 3, archer: 5, dasher: 5, minik1: 10, minik2: 14));

            // 10 - MINI BOSS
            case 10:
                return P("ÝLK BÜYÜK AV", 0.7f, 0,
                    W(), C());

            // BOLUM 2 - YENI TEHDITLER / OZEL DALGALAR
            case 11:
                return P("YARALI SESSÝZLÝK", 0.88f, 25,
                    W(bat: 75, minik1: 15, minik2: 40),
                    C(minik1: 5, minik2: 12), 0, 0.9f, 0.88f, 0.98f);

            case 12:
                return P("HAVA TOPLARI", 0.78f, 31,
                    W(bat: 38, archer: 19, dasher: 12, minik1: 16, fish: 13, minik2: 25, turret: 10),
                    C(archer: 5, dasher: 4, fish: 3, minik1: 9, minik2: 13, turret: 1));

            case 13:
                return P("KÖKLERÝN UYANIÞI", 0.75f, 32,
                    W(bat: 38, archer: 15, dasher: 12, minik1: 16, fish: 13, minik2: 25, plant: 10, turret: 7),
                    C(archer: 5, dasher: 4, fish: 3, minik1: 9, minik2: 13, plant: 1, turret: 1));

            case 14:
                return P("KAN HASADI II", 0.50f, 46,
                    W(bat: 72, minik1: 24, minik2: 68),
                    C(), 8, 0.82f, 0.82f, 1.03f);

            case 15:
                return P("ELÝT AVCI", 0.69f, 38,
                    W(bat: 35, archer: 14, dasher: 15, tank: 5, minik1: 15, fish: 13, minik2: 24, plant: 5, turret: 6),
                    C(tank: 2, fish: 4, plant: 1, turret: 1), 0, 1f, 1f, 1f, 5);

            case 16:
                return P("ÇAPRAZ ATEÞ", 0.65f, 41,
                    W(bat: 29, archer: 23, dasher: 13, tank: 5, minik1: 15, fish: 13, minik2: 22, turret: 12),
                    C(tank: 2, fish: 4, minik2: 16, turret: 2));

            case 17:
                return P("KÖK VE ZIRH", 0.63f, 43,
                    W(bat: 30, archer: 14, dasher: 14, tank: 9, minik1: 14, fish: 14, minik2: 21, plant: 12, turret: 8),
                    C(tank: 2, fish: 4, plant: 2, turret: 1));

            case 18:
                return P("SÜRÜ BASKISI", 0.38f, 58,
                    W(bat: 82, dasher: 15, minik1: 24, fish: 12, minik2: 78),
                    C(), 10, 0.78f, 0.84f, 1.02f);

            case 19:
                return P("SON HAZIRLIK", 0.57f, 48,
                    W(bat: 26, archer: 18, dasher: 16, tank: 9, minik1: 14, fish: 15, minik2: 22, plant: 9, turret: 10),
                    C(tank: 3, fish: 5, plant: 2, turret: 2));

            case 20:
                return P("ÝKÝNCÝ BÜYÜK AV", 0.7f, 0,
                    W(), C());

            // BOLUM 3 - SON KUÞATMA
            case 21:
                return P("KISA SOLUK", 0.83f, 27,
                    W(bat: 65, minik1: 18, minik2: 45, fish: 6),
                    C(fish: 2, minik1: 7, minik2: 14), 0, 0.92f, 0.9f, 1f);

            case 22:
                return P("KAN HASADI III", 0.48f, 49,
                    W(bat: 68, minik1: 26, minik2: 65, fish: 8),
                    C(fish: 3), 8, 0.80f, 0.82f, 1.04f);

            case 23:
                return P("KARIÞIK AV", 0.55f, 52,
                    W(bat: 27, archer: 16, dasher: 16, tank: 8, minik1: 15, fish: 16, minik2: 25, plant: 7, turret: 8),
                    C(tank: 3, fish: 5, plant: 2, turret: 2));

            case 24:
                return P("ÖLÜM BAHÇESÝ", 0.52f, 53,
                    W(bat: 28, archer: 16, dasher: 12, tank: 7, minik1: 14, fish: 12, minik2: 23, plant: 17, turret: 15),
                    C(tank: 3, fish: 4, plant: 3, turret: 2));

            case 25:
                return P("ELÝT ZIRHLI", 0.55f, 49,
                    W(bat: 27, archer: 15, dasher: 15, tank: 9, minik1: 14, fish: 14, minik2: 22, plant: 10, turret: 10),
                    C(tank: 3, fish: 5, plant: 2, turret: 2), 0, 1f, 1f, 1f, 3);

            case 26:
                return P("MAVÝ AKIN", 0.48f, 55,
                    W(bat: 25, archer: 11, dasher: 21, tank: 6, minik1: 12, fish: 28, minik2: 20, plant: 7, turret: 6),
                    C(tank: 2, fish: 8, plant: 2, turret: 1));

            case 27:
                return P("KAN HASADI IV", 0.47f, 58,
                    W(bat: 68, minik1: 28, minik2: 70, fish: 10),
                    C(fish: 4), 8, 0.78f, 0.82f, 1.05f);

            case 28:
                return P("SÜRÜ FIRTINASI", 0.35f, 64,
                    W(bat: 80, dasher: 18, minik1: 28, fish: 16, minik2: 76),
                    C(), 10, 0.76f, 0.84f, 1.04f);

            case 29:
                return P("SON ÇEMBER", 0.43f, 66,
                    W(bat: 24, archer: 17, dasher: 17, tank: 10, minik1: 14, fish: 17, minik2: 22, plant: 13, turret: 12),
                    C(tank: 4, fish: 6, plant: 3, turret: 3));

            case 30:
                return P("SON AV", 0.7f, 0,
                    W(), C());

            default:
                return P("SON DALGA", 0.65f, 60,
                    W(bat: 35, archer: 12, dasher: 12, tank: 6, minik1: 12, fish: 12, minik2: 18, plant: 6, turret: 6),
                    C());
        }
    }

    // =========================================================
    // DALGA BASLATMA
    // =========================================================

    private void BaslatDalgaRutini()
    {
        if (dalgaDurumu == DalgaDurumu.Zafer)
            return;

        if (waveRoutine != null)
            StopCoroutine(waveRoutine);

        waveRoutine = StartCoroutine(StartNextWaveRoutine());
    }

    private IEnumerator StartNextWaveRoutine()
    {
        dalgaDurumu = DalgaDurumu.Hazirlaniyor;

        // Yeni dalga duyurusu ekrana gelmeden önce oyun HUD'ýný gizle.
        GameplayHudAnindaGizle();

        isWaveActive = false;
        waveEnded = false;
        spawnedAllEnemiesInWave = false;
        nextWaveButtonUsed = false;

        if (currentWave == 0 && testBaslangicDalgasi > 0)
        {
            currentWave = Mathf.Clamp(
                testBaslangicDalgasi,
                1,
                maxWave
            );
        }
        else
        {
            currentWave++;
        }

        currentWave = Mathf.Clamp(currentWave, 1, maxWave);

        aktifMod = DalgaModunuBelirle(currentWave);
        aktifPlan = DalgaPlaniniOlustur(currentWave);
        KanCizgisiHedefRenginiAyarla();

        isBossWaveCurrent =
            aktifMod == DalgaModu.MiniBoss ||
            aktifMod == DalgaModu.FinalBoss;

        waveTimer = DalgaSuresiHesapla(
            currentWave,
            aktifMod
        );

        enemiesRemaining = 0;
        activeSceneEnemies = 0;
        pendingSpawns = 0;
        scheduledRegularSpawns = 0;

        System.Array.Clear(spawnedByType, 0, spawnedByType.Length);
        System.Array.Clear(pendingByType, 0, pendingByType.Length);

        reservedSpawnPositions.Clear();
        lastDisplayedSecond = -1;

        OyuncuReferansiniYenile();

        if (player != null)
            previousPlayerPosition = player.position;

        GuncelleDalgaUI(true);
        SenkronizeSahneDusmanSayisi();

        yield return StartCoroutine(DalgaDuyurusunuGoster());

        if (waveEnded || dalgaDurumu == DalgaDurumu.Zafer)
            yield break;

        if (player == null)
        {
            Debug.LogError(
                "WaveManager: Dalga baþlarken Player kayboldu."
            );

            yield break;
        }

        // Duyuru tamamen kapandýktan sonra HUD yumuþakça görünür.
        yield return StartCoroutine(GameplayHudGirisRutini());

        dalgaDurumu = DalgaDurumu.Aktif;
        isWaveActive = true;

        if (isBossWaveCurrent)
        {
            spawnRoutine = StartCoroutine(
                SpawnBossWithWarningRoutine(
                    aktifMod == DalgaModu.FinalBoss
                )
            );
        }
        else
        {
            spawnRoutine = StartCoroutine(
                SpawnEnemiesThroughoutWave()
            );
        }

        waveRoutine = null;
    }

    // =========================================================
    // DALGA MODU / SURE / BASLIK
    // =========================================================

    private DalgaModu DalgaModunuBelirle(int wave)
    {
        if (wave >= maxWave)
            return DalgaModu.FinalBoss;

        if (wave == firstMiniBossWave || wave == secondMiniBossWave)
            return DalgaModu.MiniBoss;

        if (DiziIceriyor(farmDalgalari, wave))
            return DalgaModu.FarmDalgasi;

        if (DiziIceriyor(elitDalgalari, wave))
            return DalgaModu.ElitDalgasi;

        if (DiziIceriyor(suruDalgalari, wave))
            return DalgaModu.SuruDalgasi;

        if (wave >= zorluBlokBaslangic && wave <= zorluBlokBitis)
            return DalgaModu.ZorluMucadele;

        return DalgaModu.Normal;
    }

    private bool DiziIceriyor(int[] dizi, int deger)
    {
        if (dizi == null)
            return false;

        for (int i = 0; i < dizi.Length; i++)
        {
            if (dizi[i] == deger)
                return true;
        }

        return false;
    }

    private float DalgaSuresiHesapla(int wave, DalgaModu mod)
    {
        switch (mod)
        {
            case DalgaModu.FinalBoss:
                return Mathf.Max(45f, bossDalgasiSuresi + 10f);

            case DalgaModu.MiniBoss:
                return Mathf.Max(35f, bossDalgasiSuresi);

            case DalgaModu.FarmDalgasi:
                {
                    int farmIndex = FarmDalgaSirasi(wave);
                    return Mathf.Max(
                        15f,
                        farmDalgasiSuresi + Mathf.Max(0, farmIndex) * 1.5f
                    );
                }

            case DalgaModu.ElitDalgasi:
                return Mathf.Clamp(
                    NormalDalgaSuresi(wave) + 2.5f,
                    15f,
                    maxNormalDalgaSuresi + 3f
                );

            case DalgaModu.SuruDalgasi:
                return Mathf.Clamp(
                    NormalDalgaSuresi(wave) + 3f,
                    15f,
                    maxNormalDalgaSuresi + 4f
                );

            case DalgaModu.ZorluMucadele:
                return Mathf.Clamp(
                    NormalDalgaSuresi(wave) + zorluBlokEkSure,
                    15f,
                    maxNormalDalgaSuresi + zorluBlokEkSure
                );

            default:
                return wave == 1
                    ? Mathf.Max(12f, dalga1Suresi)
                    : NormalDalgaSuresi(wave);
        }
    }

    private float NormalDalgaSuresi(int wave)
    {
        float sure =
            tabanDalgaSuresi +
            ((wave - 1) * dalgaBasinaEkSure);

        return Mathf.Clamp(
            sure,
            14f,
            maxNormalDalgaSuresi
        );
    }

    private int FarmDalgaSirasi(int wave)
    {
        if (farmDalgalari == null)
            return 0;

        int sira = 0;

        for (int i = 0; i < farmDalgalari.Length; i++)
        {
            if (farmDalgalari[i] == wave)
                return sira;

            if (farmDalgalari[i] < wave)
                sira++;
        }

        return sira;
    }

    private Color DalgaBaslikRengi(DalgaModu mod)
    {
        switch (mod)
        {
            case DalgaModu.FinalBoss:
                return new Color(0.92f, 0.20f, 1f);

            case DalgaModu.MiniBoss:
                return new Color(1f, 0.22f, 0.32f);

            case DalgaModu.FarmDalgasi:
                return new Color(0.55f, 0.88f, 0.46f);

            case DalgaModu.ElitDalgasi:
                return new Color(1f, 0.25f, 0.48f);

            case DalgaModu.SuruDalgasi:
                return new Color(1f, 0.48f, 0.22f);

            case DalgaModu.ZorluMucadele:
                return new Color(1f, 0.43f, 0.18f);

            default:
                return Color.white;
        }
    }

    // =========================================================
    // 30 DALGALIK ATMOSFERIK DUYURU SISTEMI
    // =========================================================

    private readonly string[] dalgaDuyuruBasliklari =
    {
        "ÝLK NEFES",
        "BÝR SES DAHA",
        "DÝÞLERÝN ARASINDA",
        "UZAKTA BÝR BAKIÞ",
        "PEÞÝNDEKÝ SESSÝZLÝK",
        "SOÐUK BÝR YARIK",
        "AÐIR ADIMLAR",
        "KAN HASADI",
        "DARALAN ÇEMBER",
        "ÝLK BÜYÜK AV",
        "YANKIDAN SONRA",
        "BOÐUK NAMLU",
        "KÖKLERÝN UYANIÞI",
        "KAN HASADI II",
        "KIZIL ÝZ",
        "ÇAPRAZ YANKI",
        "TOPRAÐIN NABZI",
        "SÜRÜNÜN SESÝ",
        "EÞÝÐE YAKIN",
        "ÝKÝNCÝ BÜYÜK AV",
        "KÜLÜN ALTINDA",
        "KAN HASADI III",
        "TANIDIK KÂBUSLAR",
        "ÖLÜ BAHÇE",
        "AÐIR KAN",
        "MAVÝ AKIN",
        "SON HASAT",
        "SÜRÜ FIRTINASI",
        "SON ÇEMBER",
        "ÇEMBER KAPANIYOR"
    };

    private readonly string[] dalgaDuyuruMesajlari =
    {
        "Gözlerini açtýðýnda maðara çoktan seni unutmuþtu.",
        "Karanlýkta yankýlanan þey, yardým çaðrýsý deðildi.",
        "Burada küçük olanlar da aç.",
        "Seni görüyorlar. Henüz yaklaþmýyorlar.",
        "Ayak sesleri seninkine karýþtý.",
        "Mavi bir gölge, karanlýðý yarýp geçiyor.",
        "Taþ bile senden daha sabýrlý.",
        "Bir süreliðine kaçmak kadar toplamak da önemli.",
        "Maðara geniþ. Kaçacak yer yine de az.",
        "Karanlýðýn içinden biri seni seçti.",
        "Sessizlik geri geldi. Bu kez daha aðýr.",
        "Karanlýk artýk yalnýzca yaklaþmýyor; uzaktan da vuruyor.",
        "Taþlarýn altýnda, uyumayan þeyler var.",
        "Yerde kalanlar, maðaranýn tek sessizliði.",
        "Bir tanesi diðerlerinden daha zor düþecek.",
        "Bir ses saðdan. Diðeri çoktan arkandan.",
        "Her kýpýrtý canlý deðil. Bazýlarý kök salmýþ.",
        "Tek tek deðiller artýk. Birbirlerini çaðýrýyorlar.",
        "Bir sonraki karanlýk, öncekini aratacak.",
        "Bu kez maðara seni hatýrlýyor.",
        "Dinlenmek, yalnýzca seslerin biraz uzaklaþmasý.",
        "Yürüdüðün yer, geride býraktýklarýnla dolu.",
        "Artýk hangi gölgenin ne taþýdýðýný biliyorsun.",
        "Burada kökler bile avlanýyor.",
        "Zýrhýn ardýnda da bir þey hâlâ atýyor.",
        "Soðuk gölgeler bu kez birlikte geliyor.",
        "Yerden alabileceðin þeyler giderek azalýyor.",
        "Karanlýk bu kez tek bir noktadan gelmiyor.",
        "Kaçýþ yolu kalmadý. Yalnýzca kalan nefes var.",
        "Buraya kadar geldin. Maðara henüz bitmedi."
    };

    // =========================================================
    // HUD KAN CIZGISI - NABIZ VE ARADA BIR DAMLAMA
    // =========================================================

    private void KanCizgisiAnimasyonunuHazirla()
    {
        if (bloodAccentLine == null)
            return;

        bloodAccentLine.raycastTarget = false;
        bloodAccentLine.type = Image.Type.Simple;

        KanCizgisiHedefRenginiAyarla();
        KanDamlaSpriteOlustur();
    }

    private void KanCizgisiHedefRenginiAyarla()
    {
        float ilerleme = Mathf.InverseLerp(1f, 30f, currentWave);

        Color renk = Color.Lerp(
            hudKanCizgisiBaslangicRengi,
            hudKanCizgisiSonRengi,
            ilerleme
        );

        // Özel dalgalar çizginin rengini tamamen deðiþtirmez;
        // yalnýzca ayný kan paleti içinde küçük bir vurgu kazanýr.
        switch (aktifMod)
        {
            case DalgaModu.FarmDalgasi:
                renk = Color.Lerp(renk, new Color(0.66f, 0.19f, 0.15f, renk.a), 0.16f);
                break;

            case DalgaModu.ElitDalgasi:
                renk = Color.Lerp(renk, new Color(0.91f, 0.035f, 0.16f, renk.a), 0.24f);
                break;

            case DalgaModu.SuruDalgasi:
                renk = Color.Lerp(renk, new Color(0.70f, 0.075f, 0.095f, renk.a), 0.20f);
                break;

            case DalgaModu.MiniBoss:
                renk = Color.Lerp(renk, new Color(0.92f, 0.025f, 0.12f, renk.a), 0.32f);
                break;

            case DalgaModu.FinalBoss:
                renk = Color.Lerp(renk, new Color(1f, 0.015f, 0.10f, renk.a), 0.48f);
                break;
        }

        bloodLineTargetColor = renk;

        if (bloodAccentLine != null)
            bloodAccentLine.color = bloodLineTargetColor;
    }

    private IEnumerator KanCizgisiAnimasyonRutini()
    {
        float sonrakiDamla = Random.Range(
            Mathf.Max(4f, hudKanDamlaAraligi.x),
            Mathf.Max(hudKanDamlaAraligi.x + 0.1f, hudKanDamlaAraligi.y)
        );

        while (bloodAccentLine != null)
        {
            // Time.unscaledTime kullanýldýðý için oyun duraklatýldýðýnda
            // çizginin çok hafif nabzý devam eder.
            float nabiz = 0.5f + 0.5f * Mathf.Sin(
                Time.unscaledTime * hudKanCizgisiNabizHizi
            );

            float parlaklik = Mathf.Lerp(
                1f - hudKanCizgisiNabizMiktari,
                1f,
                nabiz
            );

            Color cizgiRengi = bloodLineTargetColor;
            cizgiRengi.r *= parlaklik;
            cizgiRengi.g *= parlaklik;
            cizgiRengi.b *= parlaklik;
            cizgiRengi.a = bloodLineTargetColor.a;

            bloodAccentLine.color = cizgiRengi;

            // Damlalar yalnýzca aktif dalga sýrasýnda oluþur.
            // Maðazada veya dalga duyurusu sýrasýnda sayaç bekler.
            if (isWaveActive && !waveEnded)
            {
                sonrakiDamla -= Time.unscaledDeltaTime;

                if (sonrakiDamla <= 0f)
                {
                    StartCoroutine(KanDamlasiniDusur());

                    float alt = Mathf.Max(4f, hudKanDamlaAraligi.x);
                    float ust = Mathf.Max(alt + 0.1f, hudKanDamlaAraligi.y);
                    sonrakiDamla = Random.Range(alt, ust);
                }
            }

            yield return null;
        }

    }

    private void KanDamlaSpriteOlustur()
    {
        if (generatedBloodDropSprite != null)
            return;

        const int width = 20;
        const int height = 26;

        generatedBloodDropTexture = new Texture2D(
            width,
            height,
            TextureFormat.RGBA32,
            false
        );

        generatedBloodDropTexture.name = "Runtime_HUDBloodDrop_Texture";
        generatedBloodDropTexture.filterMode = FilterMode.Bilinear;
        generatedBloodDropTexture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float ny = ((y + 0.5f) / height) * 2f - 1f;

            for (int x = 0; x < width; x++)
            {
                float nx = ((x + 0.5f) / width) * 2f - 1f;

                // Alt bölüm yuvarlak, üst bölüm ince bir uca dönüþür.
                float body =
                    (nx * nx) / (0.48f * 0.48f) +
                    ((ny + 0.27f) * (ny + 0.27f)) / (0.59f * 0.59f);

                float bodyAlpha = Mathf.Clamp01((1f - body) * 7f);

                float tipAlpha = 0f;

                if (ny > 0.12f && ny <= 0.98f)
                {
                    float t = Mathf.InverseLerp(0.98f, 0.12f, ny);
                    float halfWidth = Mathf.Lerp(0.025f, 0.225f, t);
                    float edge = halfWidth - Mathf.Abs(nx);
                    tipAlpha = Mathf.Clamp01(edge * width * 1.8f);
                }

                float alpha = Mathf.Max(bodyAlpha, tipAlpha);
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        generatedBloodDropTexture.SetPixels(pixels);
        generatedBloodDropTexture.Apply(false, true);

        generatedBloodDropSprite = Sprite.Create(
            generatedBloodDropTexture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.9f),
            100f
        );

        generatedBloodDropSprite.name = "Runtime_HUDBloodDrop";
    }

    private IEnumerator KanDamlasiniDusur()
    {
        if (
            bloodAccentLine == null ||
            generatedBloodDropSprite == null ||
            bloodAccentLine.transform.parent == null
        )
            yield break;

        RectTransform lineRect = bloodAccentLine.rectTransform;
        Transform parent = bloodAccentLine.transform.parent;

        GameObject dropObject = new GameObject(
            "HUD_BloodDrop",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        dropObject.transform.SetParent(parent, false);

        RectTransform dropRect = dropObject.GetComponent<RectTransform>();
        dropRect.anchorMin = new Vector2(0.5f, 0.5f);
        dropRect.anchorMax = new Vector2(0.5f, 0.5f);
        dropRect.pivot = new Vector2(0.5f, 0.9f);

        float yarimGenislik = Mathf.Max(0f, lineRect.rect.width * 0.5f - 5f);
        float x = Random.Range(-yarimGenislik, yarimGenislik);

        Vector3 baslangicLocal = lineRect.localPosition +
            new Vector3(x, -lineRect.rect.height * 0.5f + 1f, 0f);

        dropRect.localPosition = baslangicLocal;
        dropRect.sizeDelta = new Vector2(
            Mathf.Max(2f, hudKanDamlaBoyutu.x),
            Mathf.Max(3f, hudKanDamlaBoyutu.y)
        );
        dropRect.localScale = Vector3.one;

        Image dropImage = dropObject.GetComponent<Image>();
        dropImage.sprite = generatedBloodDropSprite;
        dropImage.raycastTarget = false;
        dropImage.color = new Color(
            bloodLineTargetColor.r,
            bloodLineTargetColor.g,
            bloodLineTargetColor.b,
            0.92f
        );

        // Çizgi sibling'larýnýn önüne gelsin.
        dropObject.transform.SetAsLastSibling();

        float duration = Mathf.Max(0.25f, hudKanDamlaDusmeSuresi);
        float elapsed = 0f;
        float fallDistance = Mathf.Max(4f, hudKanDamlaDusmeMesafesi);
        Vector3 endLocal = baslangicLocal + Vector3.down * fallDistance;

        Color startColor = dropImage.color;
        Vector3 startScale = dropRect.localScale;

        while (elapsed < duration && dropImage != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            dropRect.localPosition = Vector3.Lerp(
                baslangicLocal,
                endLocal,
                eased
            );

            // Damla inerken küçülüp saydamlaþýr.
            float scale = Mathf.Lerp(1f, 0.48f, t);
            dropRect.localScale = startScale * scale;

            Color c = startColor;
            c.a = Mathf.Lerp(0.92f, 0f, t);
            dropImage.color = c;

            yield return null;
        }

        if (dropObject != null)
            Destroy(dropObject);
    }

    // =========================================================
    // OYUN ICI HUD GOSTER / GIZLE
    // =========================================================

    private void GameplayHudAnindaGizle()
    {
        if (gameplayHudCanvasGroup != null)
        {
            gameplayHudCanvasGroup.alpha = 0f;
            gameplayHudCanvasGroup.interactable = false;
            gameplayHudCanvasGroup.blocksRaycasts = false;
        }

        // Oyuncunun üzerindeki can barý GameplayHUD dýþýnda yaþar;
        // bu yüzden kendi CanvasGroup'u üzerinden ayrýca gizlenir.
        if (playerHealthBarCanvasGroup != null)
        {
            playerHealthBarCanvasGroup.alpha = 0f;
            playerHealthBarCanvasGroup.interactable = false;
            playerHealthBarCanvasGroup.blocksRaycasts = false;
        }
    }

    private IEnumerator GameplayHudGirisRutini()
    {
        bool gameplayHudVar = gameplayHudCanvasGroup != null;
        bool playerHealthBarVar = playerHealthBarCanvasGroup != null;

        if (!gameplayHudVar && !playerHealthBarVar)
            yield break;

        if (gameplayHudVar)
        {
            if (!gameplayHudCanvasGroup.gameObject.activeSelf)
                gameplayHudCanvasGroup.gameObject.SetActive(true);

            gameplayHudCanvasGroup.alpha = 0f;
            gameplayHudCanvasGroup.interactable = false;
            gameplayHudCanvasGroup.blocksRaycasts = false;
        }

        if (playerHealthBarVar)
        {
            if (!playerHealthBarCanvasGroup.gameObject.activeSelf)
                playerHealthBarCanvasGroup.gameObject.SetActive(true);

            playerHealthBarCanvasGroup.alpha = 0f;
            playerHealthBarCanvasGroup.interactable = false;
            playerHealthBarCanvasGroup.blocksRaycasts = false;
        }

        float sure = Mathf.Max(0f, gameplayHudGirisSuresi);

        if (sure <= 0.001f)
        {
            if (gameplayHudVar)
            {
                gameplayHudCanvasGroup.alpha = 1f;
                gameplayHudCanvasGroup.interactable = true;
                gameplayHudCanvasGroup.blocksRaycasts = true;
            }

            if (playerHealthBarVar)
            {
                playerHealthBarCanvasGroup.alpha = 1f;
                playerHealthBarCanvasGroup.interactable = false;
                playerHealthBarCanvasGroup.blocksRaycasts = false;
            }

            yield break;
        }

        float gecen = 0f;

        while (gecen < sure)
        {
            gecen += Time.unscaledDeltaTime;
            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gecen / sure));

            if (gameplayHudCanvasGroup != null)
                gameplayHudCanvasGroup.alpha = alpha;

            if (playerHealthBarCanvasGroup != null)
                playerHealthBarCanvasGroup.alpha = alpha;

            yield return null;
        }

        if (gameplayHudCanvasGroup != null)
        {
            gameplayHudCanvasGroup.alpha = 1f;
            gameplayHudCanvasGroup.interactable = true;
            gameplayHudCanvasGroup.blocksRaycasts = true;
        }

        if (playerHealthBarCanvasGroup != null)
        {
            playerHealthBarCanvasGroup.alpha = 1f;
            playerHealthBarCanvasGroup.interactable = false;
            playerHealthBarCanvasGroup.blocksRaycasts = false;
        }
    }

    private void DalgaDuyuruPaneliniHazirla()
    {
        if (waveNoticePanel == null)
            return;

        if (waveNoticeCanvasGroup == null)
        {
            waveNoticeCanvasGroup =
                waveNoticePanel.GetComponent<CanvasGroup>();

            if (waveNoticeCanvasGroup == null)
                waveNoticeCanvasGroup =
                    waveNoticePanel.AddComponent<CanvasGroup>();
        }

        waveNoticePanelRect =
            waveNoticePanel.GetComponent<RectTransform>();

        if (waveNoticePanelRect != null)
        {
            waveNoticeBasePosition =
                waveNoticePanelRect.anchoredPosition;

            waveNoticeBaseScale =
                waveNoticePanelRect.localScale;
        }

        if (waveNoticeBackground == null)
            waveNoticeBackground = waveNoticePanel.GetComponent<Image>();

        waveNoticeCanvasGroup.alpha = 0f;
        waveNoticeCanvasGroup.interactable = false;
        waveNoticeCanvasGroup.blocksRaycasts = false;
    }

    private string DalgaDuyuruTipi()
    {
        switch (aktifMod)
        {
            case DalgaModu.FinalBoss:
                return "SON KARÞILAÞMA  /  FÝNAL BOSS";

            case DalgaModu.MiniBoss:
                return "BÜYÜK TEHDÝT  /  MÝNÝ BOSS";

            case DalgaModu.FarmDalgasi:
                return "KAN HASADI  /  DAHA YOÐUN AKIN";

            case DalgaModu.ElitDalgasi:
                return "ELÝT TEHDÝT  /  GÜÇLENDÝRÝLMÝÞ DÜÞMAN";

            case DalgaModu.SuruDalgasi:
                return "SÜRÜ DALGASI  /  SAYILARI ARTIYOR";

            case DalgaModu.ZorluMucadele:
                return "AÐIR BASKI  /  DÝKKATLÝ OL";

            default:
                return "MAÐARADA BÝR DALGA DAHA";
        }
    }

    private void DalgaDuyuruRenkleriniAyarla(
        out Color background,
        out Color accent,
        out Color title,
        out Color muted)
    {
        // Oyun ilerledikçe ortam daha soðuk, karanlýk ve kanlý hale gelir.
        if (currentWave <= 5)
        {
            background = new Color(0.035f, 0.055f, 0.065f, 0.97f);
            accent = new Color(0.34f, 0.49f, 0.54f, 1f);
            title = new Color(0.82f, 0.85f, 0.83f, 1f);
            muted = new Color(0.58f, 0.66f, 0.67f, 1f);
        }
        else if (currentWave <= 10)
        {
            background = new Color(0.055f, 0.035f, 0.052f, 0.975f);
            accent = new Color(0.48f, 0.24f, 0.31f, 1f);
            title = new Color(0.87f, 0.78f, 0.78f, 1f);
            muted = new Color(0.65f, 0.49f, 0.53f, 1f);
        }
        else if (currentWave <= 20)
        {
            background = new Color(0.045f, 0.018f, 0.033f, 0.985f);
            accent = new Color(0.57f, 0.16f, 0.27f, 1f);
            title = new Color(0.88f, 0.73f, 0.76f, 1f);
            muted = new Color(0.69f, 0.39f, 0.47f, 1f);
        }
        else if (currentWave < 30)
        {
            background = new Color(0.018f, 0.008f, 0.018f, 0.99f);
            accent = new Color(0.39f, 0.075f, 0.15f, 1f);
            title = new Color(0.87f, 0.68f, 0.72f, 1f);
            muted = new Color(0.61f, 0.29f, 0.38f, 1f);
        }
        else
        {
            background = new Color(0.012f, 0.004f, 0.012f, 1f);
            accent = new Color(0.76f, 0.055f, 0.16f, 1f);
            title = new Color(0.98f, 0.78f, 0.80f, 1f);
            muted = new Color(0.78f, 0.30f, 0.39f, 1f);
        }

        // Özel dalgalar kendi kimlik rengini taþýr; ana karanlýk palet korunur.
        switch (aktifMod)
        {
            case DalgaModu.FarmDalgasi:
                accent = new Color(0.57f, 0.56f, 0.34f, 1f);
                muted = new Color(0.73f, 0.69f, 0.48f, 1f);
                break;

            case DalgaModu.ElitDalgasi:
                accent = new Color(0.78f, 0.20f, 0.36f, 1f);
                muted = new Color(0.82f, 0.40f, 0.51f, 1f);
                break;

            case DalgaModu.SuruDalgasi:
                accent = new Color(0.72f, 0.30f, 0.17f, 1f);
                muted = new Color(0.80f, 0.46f, 0.31f, 1f);
                break;

            case DalgaModu.ZorluMucadele:
                accent = new Color(0.61f, 0.25f, 0.29f, 1f);
                muted = new Color(0.76f, 0.39f, 0.42f, 1f);
                break;

            case DalgaModu.MiniBoss:
                accent = new Color(0.82f, 0.09f, 0.20f, 1f);
                muted = new Color(0.92f, 0.31f, 0.38f, 1f);
                break;

            case DalgaModu.FinalBoss:
                accent = new Color(0.98f, 0.10f, 0.22f, 1f);
                muted = new Color(1f, 0.40f, 0.44f, 1f);
                break;
        }
    }

    private IEnumerator DalgaDuyurusunuGoster()
    {
        int index = Mathf.Clamp(
            currentWave - 1,
            0,
            dalgaDuyuruBasliklari.Length - 1
        );

        string title = dalgaDuyuruBasliklari[index];
        string description = dalgaDuyuruMesajlari[index];
        string type = DalgaDuyuruTipi();

        Color backgroundColor;
        Color accentColor;
        Color titleColor;
        Color mutedColor;

        DalgaDuyuruRenkleriniAyarla(
            out backgroundColor,
            out accentColor,
            out titleColor,
            out mutedColor
        );

        // Yeni panel baðlýysa çok parçalý duyuruyu göster.
        if (waveNoticePanel != null && waveNoticeCanvasGroup != null)
        {
            if (waveNoticeKickerText != null)
                waveNoticeKickerText.text =
                    "DALGA " + currentWave.ToString("00") + " / " + maxWave.ToString("00");

            if (waveNoticeTitleText != null)
                waveNoticeTitleText.text = title;

            if (waveNoticeTypeText != null)
                waveNoticeTypeText.text = type;

            if (waveNoticeDescriptionText != null)
                waveNoticeDescriptionText.text = description;

            if (waveNoticeBackground != null)
                waveNoticeBackground.color = backgroundColor;

            if (waveNoticeAccent != null)
                waveNoticeAccent.color = accentColor;

            if (waveNoticeKickerText != null)
                waveNoticeKickerText.color = mutedColor;

            if (waveNoticeTitleText != null)
                waveNoticeTitleText.color = titleColor;

            if (waveNoticeTypeText != null)
                waveNoticeTypeText.color = accentColor;

            if (waveNoticeDescriptionText != null)
                waveNoticeDescriptionText.color = mutedColor;

            if (waveNoticeText != null)
                waveNoticeText.gameObject.SetActive(false);

            waveNoticePanel.SetActive(true);
            waveNoticeCanvasGroup.alpha = 0f;
            waveNoticeCanvasGroup.interactable = false;
            waveNoticeCanvasGroup.blocksRaycasts = false;

            if (waveNoticePanelRect != null)
            {
                waveNoticePanelRect.localScale = waveNoticeBaseScale * 0.94f;
                waveNoticePanelRect.anchoredPosition =
                    waveNoticeBasePosition + new Vector2(0f, -18f);
            }

            float elapsed = 0f;
            float fadeIn = Mathf.Max(0.05f, waveNoticeGirisSuresi);

            while (elapsed < fadeIn)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeIn);
                float eased = Mathf.SmoothStep(0f, 1f, t);

                waveNoticeCanvasGroup.alpha = eased;

                if (waveNoticePanelRect != null)
                {
                    waveNoticePanelRect.localScale =
                        Vector3.Lerp(waveNoticeBaseScale * 0.94f, waveNoticeBaseScale, eased);

                    waveNoticePanelRect.anchoredPosition =
                        Vector2.Lerp(
                            waveNoticeBasePosition + new Vector2(0f, -18f),
                            waveNoticeBasePosition,
                            eased
                        );
                }

                yield return null;
            }

            waveNoticeCanvasGroup.alpha = 1f;

            float hold = Mathf.Max(0.5f, waveNoticeGosterimSuresi);
            float holdElapsed = 0f;

            while (holdElapsed < hold)
            {
                holdElapsed += Time.unscaledDeltaTime;

                // Özel dalgalarda vurgu rengi hafifçe nefes alýr.
                if (waveNoticeAccent != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
                    Color pulseColor = Color.Lerp(
                        accentColor * 0.82f,
                        accentColor,
                        pulse
                    );
                    pulseColor.a = accentColor.a;
                    waveNoticeAccent.color = pulseColor;
                }

                yield return null;
            }

            elapsed = 0f;
            float fadeOut = Mathf.Max(0.05f, waveNoticeCikisSuresi);

            while (elapsed < fadeOut)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeOut);
                waveNoticeCanvasGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }

            waveNoticeCanvasGroup.alpha = 0f;
            waveNoticePanel.SetActive(false);

            if (waveNoticePanelRect != null)
            {
                waveNoticePanelRect.localScale = waveNoticeBaseScale;
                waveNoticePanelRect.anchoredPosition = waveNoticeBasePosition;
            }

            yield break;
        }

        // Yeni panel oluþturulmamýþsa eski tek TMP metniyle uyumluluk.
        if (waveNoticeText != null)
        {
            waveNoticeText.text =
                "DALGA " + currentWave + " — " + title + "\n" +
                type + "\n" + description;

            waveNoticeText.color = accentColor;
            waveNoticeText.gameObject.SetActive(true);

            yield return new WaitForSecondsRealtime(2f);

            if (waveNoticeText != null)
                waveNoticeText.gameObject.SetActive(false);

            yield break;
        }

        yield return new WaitForSecondsRealtime(0.7f);
    }

    // =========================================================
    // OYUNCU HAREKETINI OKU / GELECEGI TAHMIN ET
    // =========================================================

    private void OyuncuReferansiniYenile()
    {
        if (player == null)
        {
            if (
                GameManager.Instance != null &&
                GameManager.Instance.player != null
            )
            {
                player = GameManager.Instance.player.transform;
            }
            else
            {
                GameObject playerObj =
                    GameObject.FindGameObjectWithTag("Player");

                if (playerObj != null)
                    player = playerObj.transform;
            }
        }

        if (player != null)
        {
            playerRb = player.GetComponent<Rigidbody2D>();

            if (playerRb == null)
                playerRb = player.GetComponentInParent<Rigidbody2D>();
        }
    }

    private void OyuncuHareketiniOrnekle()
    {
        if (player == null)
            return;

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector2 now = player.position;
        Vector2 positionVelocity = (now - previousPlayerPosition) / dt;

        if (positionVelocity.sqrMagnitude > 0.04f)
        {
            sampledPlayerVelocity = Vector2.Lerp(
                sampledPlayerVelocity,
                positionVelocity,
                0.65f
            );
        }
        else
        {
            sampledPlayerVelocity = Vector2.Lerp(
                sampledPlayerVelocity,
                Vector2.zero,
                0.35f
            );
        }

        previousPlayerPosition = now;
    }

    private Vector2 GetPlayerVelocity()
    {
        if (playerRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            Vector2 v = playerRb.linearVelocity;
#else
            Vector2 v = playerRb.velocity;
#endif
            if (v.sqrMagnitude > 0.04f)
                return v;
        }

        return sampledPlayerVelocity;
    }

    private Vector2 TahminiOyuncuKonumu(out Vector2 velocity)
    {
        Vector2 current = player.position;
        velocity = GetPlayerVelocity();

        float speed = velocity.magnitude;

        if (speed < 0.15f)
            return current;

        float predictionDistance = Mathf.Clamp(
            speed * Mathf.Max(0.05f, oyuncuKonumTahminSuresi),
            0f,
            3.5f
        );

        return current + velocity.normalized * predictionDistance;
    }

    // =========================================================
    // GUVENLI DOGUM NOKTASI
    // =========================================================

    private float GercekMinimumDogumMesafesi()
    {
        return Mathf.Max(
            Mathf.Max(0f, oyuncuyaMinDogumMesafesi),
            Mathf.Max(0f, spawnRadius)
        );
    }

    private float DusmanMinimumDogumMesafesi(int index)
    {
        float distance = GercekMinimumDogumMesafesi();

        // Bosslar normal dusmanlardan biraz daha uzakta ve okunakli bir noktada dogar.
        if (index < 0)
            distance += 1.25f;

        switch (index)
        {
            case 2: // Dash Tazý
            case 5: // BalikEnemy
                distance += 0.45f;
                break;

            case 8: // Sabit top: ilk atýþ anýnda hemen menzile girmesin.
                distance += 1.5f;
                break;

            case 3: // Tank
                distance += 0.2f;
                break;
        }

        if (uyariSirasindaMinMesafe > 0f)
            distance = Mathf.Max(distance, uyariSirasindaMinMesafe);

        Vector2 velocity = GetPlayerVelocity();
        distance += Mathf.Clamp(velocity.magnitude * 0.055f, 0f, 0.75f);

        return distance;
    }

    private float DusmanDogumBoslugu(int index)
    {
        if (index < 0)
            return 1.25f;

        switch (index)
        {
            case 3: return 0.95f; // Tank
            case 7: return 0.8f;  // Bitki
            case 8: return 0.9f;  // Top
            case 5: return 0.7f;  // Balik
            default: return 0.55f;
        }
    }

    private bool ArenaIcindeMi(Vector2 position, float margin)
    {
        return
            position.x >= minArenaIcSiniri.x + margin &&
            position.x <= maxArenaIcSiniri.x - margin &&
            position.y >= minArenaIcSiniri.y + margin &&
            position.y <= maxArenaIcSiniri.y - margin;
    }

    private float NoktaninDogrusalYolaMesafesi(
        Vector2 point,
        Vector2 lineStart,
        Vector2 lineEnd)
    {
        Vector2 line = lineEnd - lineStart;

        if (line.sqrMagnitude < 0.0001f)
            return Vector2.Distance(point, lineStart);

        float t = Mathf.Clamp01(
            Vector2.Dot(point - lineStart, line) / line.sqrMagnitude
        );

        Vector2 closest = lineStart + line * t;
        return Vector2.Distance(point, closest);
    }

    private bool DogumNoktasiAyrikMi(Vector2 candidate)
    {
        float minDistance = Mathf.Max(0.1f, dogumNoktasiMinMesafesi);
        float minSqr = minDistance * minDistance;

        for (int i = 0; i < reservedSpawnPositions.Count; i++)
        {
            if ((reservedSpawnPositions[i] - candidate).sqrMagnitude < minSqr)
                return false;
        }

        return true;
    }

    private bool EngelVarMi(Vector2 position, float radius)
    {
        if (dogumEngelLayerMask.value == 0)
            return false;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            position,
            radius + Mathf.Max(0f, dogumGuvenlikPayi),
            dogumEngelLayerMask
        );

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];

            if (hit == null || hit.isTrigger)
                continue;

            return true;
        }

        return false;
    }

    private bool YakindaDusmanVarMi(Vector2 position, float radius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            position,
            Mathf.Max(0.6f, radius)
        );

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];

            if (hit == null)
                continue;

            Transform root = hit.attachedRigidbody != null
                ? hit.attachedRigidbody.transform
                : hit.transform.root;

            if (root != null && root.CompareTag("Enemy"))
                return true;
        }

        return false;
    }

    private bool DogumPozisyonuGecerli(
        Vector2 position,
        int enemyIndex,
        bool checkReserved)
    {
        if (player == null)
            return false;

        float clearance = DusmanDogumBoslugu(enemyIndex);
        float margin = clearance + Mathf.Max(0f, dogumGuvenlikPayi);

        // Harita disi konum kesinlikle reddedilir. Clamp/fallback yok.
        if (!ArenaIcindeMi(position, margin))
            return false;

        Vector2 playerNow = player.position;
        Vector2 playerVelocity;
        Vector2 predicted = TahminiOyuncuKonumu(out playerVelocity);

        float minDistance = DusmanMinimumDogumMesafesi(enemyIndex);

        if (Vector2.Distance(position, playerNow) < minDistance)
            return false;

        // Hareket eden karakterin biraz sonraki konumunun dibine de spawn olma.
        float predictedSafeDistance = Mathf.Max(
            minDistance * 0.68f,
            minDistance - 2.4f
        );

        if (Vector2.Distance(position, predicted) < predictedSafeDistance)
            return false;

        // Oyuncunun yürüdüðü/dash attýðý çizgi üzerinde doðum yapma.
        if (playerVelocity.magnitude > 1.2f)
        {
            float pathDistance = NoktaninDogrusalYolaMesafesi(
                position,
                playerNow,
                predicted
            );

            float pathClearance =
                oyuncuHareketKoridoruBoslugu +
                Mathf.Clamp(playerVelocity.magnitude * 0.025f, 0f, 0.65f);

            if (pathDistance < pathClearance)
                return false;
        }

        if (checkReserved && !DogumNoktasiAyrikMi(position))
            return false;

        if (EngelVarMi(position, clearance))
            return false;

        if (YakindaDusmanVarMi(position, clearance + 0.25f))
            return false;

        return true;
    }

    private bool GuvenliDogumPozisyonuHesapla(
        int enemyIndex,
        out Vector3 result)
    {
        result = Vector3.zero;

        if (player == null)
            return false;

        Vector2 velocity;
        Vector2 anchor = TahminiOyuncuKonumu(out velocity);

        float minDistance = DusmanMinimumDogumMesafesi(enemyIndex);
        float maxDistance = minDistance + 3.0f;

        int attempts = Mathf.Max(20, dogumPozisyonuDenemeSayisi);

        // 1. Aþama: Oyuncunun tahmini konumu çevresinde halka.
        for (int i = 0; i < attempts; i++)
        {
            Vector2 direction = Random.insideUnitCircle;

            if (direction.sqrMagnitude < 0.001f)
                direction = Random.insideUnitCircle;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.right;

            direction.Normalize();

            // Hýzlý hareket/dash sýrasýnda yönün ilerisindeki noktalarý
            // tamamen yasaklamýyoruz; fakat doðrudan hareket koridoru reddedilir.
            float distance = Random.Range(minDistance, maxDistance);
            Vector2 candidate = anchor + direction * distance;

            if (DogumPozisyonuGecerli(candidate, enemyIndex, true))
            {
                result = new Vector3(candidate.x, candidate.y, 0f);
                return true;
            }
        }

        // 2. Aþama: Arena içindeki rastgele noktalarý tara.
        // Bu aþamada da oyuncu mesafesi, hareket koridoru ve engel kontrolleri korunur.
        float margin = DusmanDogumBoslugu(enemyIndex) +
                       Mathf.Max(0f, dogumGuvenlikPayi);

        float minX = minArenaIcSiniri.x + margin;
        float maxX = maxArenaIcSiniri.x - margin;
        float minY = minArenaIcSiniri.y + margin;
        float maxY = maxArenaIcSiniri.y - margin;

        if (maxX <= minX || maxY <= minY)
            return false;

        Vector2 best = Vector2.zero;
        float bestScore = float.NegativeInfinity;
        bool found = false;

        int arenaAttempts = attempts * 2;

        for (int i = 0; i < arenaAttempts; i++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(minX, maxX),
                Random.Range(minY, maxY)
            );

            if (!DogumPozisyonuGecerli(candidate, enemyIndex, true))
                continue;

            float playerDistance =
                Vector2.Distance(candidate, player.position);

            float anchorDistance =
                Vector2.Distance(candidate, anchor);

            // Güvenli adaylarýn içinden hedef halkaya yakýn ve oyuncudan
            // makul uzaklýkta olaný tercih et.
            float score =
                -Mathf.Abs(anchorDistance - (minDistance + 1.1f)) * 0.8f +
                Mathf.Min(playerDistance, minDistance + 4f) * 0.12f;

            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
                found = true;
            }
        }

        if (!found)
            return false;

        result = new Vector3(best.x, best.y, 0f);
        return true;
    }

    // =========================================================
    // DALGA SPAWN DIREKTORU
    // =========================================================

    private int AktifDusmanLimiti()
    {
        int limit = Mathf.Max(1, maxAyniAndaCanliDusman);

        int profileBonus = aktifPlan != null
            ? Mathf.Max(0, aktifPlan.aliveBonus)
            : 0;

        if (aktifMod == DalgaModu.FarmDalgasi)
            limit += Mathf.Max(Mathf.Max(0, farmEkDusmanLimiti), profileBonus);
        else if (aktifMod == DalgaModu.SuruDalgasi)
            limit += Mathf.Max(Mathf.Max(0, suruEkDusmanLimiti), profileBonus);
        else
            limit += profileBonus;

        return limit;
    }

    private IEnumerator SpawnEnemiesThroughoutWave()
    {
        // Elit dalgasýnda bir güçlendirilmiþ düþman önce ayrý uyarýyla gelir.
        if (aktifPlan != null && aktifPlan.eliteEnemyIndex >= 0)
        {
            int eliteIndex = aktifPlan.eliteEnemyIndex;

            if (PrefabMevcut(eliteIndex))
            {
                pendingSpawns++;
                pendingByType[eliteIndex]++;

                yield return StartCoroutine(
                    SpawnSingleEnemyWithWarningRoutine(
                        eliteIndex,
                        true
                    )
                );
            }
            else
            {
                Debug.LogWarning(
                    "WaveManager: Elit dalgasý için gereken prefab atanmamýþ. Prefab indeksi: " + eliteIndex
                );
            }
        }

        float interval = Mathf.Max(
            0.15f,
            aktifPlan != null ? aktifPlan.spawnInterval : 0.8f
        );

        int budget = Mathf.Max(
            0,
            aktifPlan != null ? aktifPlan.spawnBudget : 20
        );

        while (
            isWaveActive &&
            !waveEnded &&
            waveTimer > 0f &&
            scheduledRegularSpawns < budget
        )
        {
            if (Time.timeScale <= 0f)
            {
                yield return null;
                continue;
            }

            int aliveAndPending = activeSceneEnemies + pendingSpawns;

            if (aliveAndPending < AktifDusmanLimiti())
            {
                int selectedIndex = DalgaDusmaniSec();

                if (selectedIndex >= 0)
                {
                    scheduledRegularSpawns++;
                    pendingSpawns++;
                    pendingByType[selectedIndex]++;

                    StartCoroutine(
                        SpawnSingleEnemyWithWarningRoutine(
                            selectedIndex,
                            false
                        )
                    );
                }
                else
                {
                    // Inspector'da bu dalga için gereken prefab atanmamýþsa
                    // ayný türü sonsuz kez denemek yerine doðumu durdur.
                    Debug.LogWarning(
                        "WaveManager: " + currentWave + ". dalga için uygun/atanmýþ düþman prefabý bulunamadý."
                    );
                    break;
                }
            }

            float elapsed = 0f;

            while (
                elapsed < interval &&
                isWaveActive &&
                !waveEnded &&
                waveTimer > 0f
            )
            {
                if (Time.timeScale > 0f)
                    elapsed += Time.deltaTime;

                yield return null;
            }
        }

        spawnedAllEnemiesInWave = true;
        spawnRoutine = null;
    }

    private int DalgaDusmaniSec()
    {
        if (
            aktifPlan == null ||
            aktifPlan.weights == null ||
            aktifPlan.caps == null
        )
            return -1;

        float totalWeight = 0f;

        for (int i = 0; i < 9; i++)
        {
            if (i >= aktifPlan.weights.Length || i >= aktifPlan.caps.Length)
                continue;

            if (!PrefabMevcut(i))
                continue;

            float weight = aktifPlan.weights[i];
            int cap = aktifPlan.caps[i];

            if (weight <= 0f)
                continue;

            if (cap >= 0 && spawnedByType[i] + pendingByType[i] >= cap)
                continue;

            totalWeight += weight;
        }

        if (totalWeight <= 0f)
            return -1;

        float roll = Random.Range(0f, totalWeight);

        for (int i = 0; i < 9; i++)
        {
            if (i >= aktifPlan.weights.Length || i >= aktifPlan.caps.Length)
                continue;

            if (!PrefabMevcut(i))
                continue;

            float weight = aktifPlan.weights[i];
            int cap = aktifPlan.caps[i];

            if (weight <= 0f)
                continue;

            if (cap >= 0 && spawnedByType[i] + pendingByType[i] >= cap)
                continue;

            roll -= weight;

            if (roll <= 0f)
                return i;
        }

        return -1;
    }

    private bool PrefabMevcut(int index)
    {
        return
            enemyPrefabs != null &&
            index >= 0 &&
            index < enemyPrefabs.Length &&
            enemyPrefabs[index] != null;
    }

    private IEnumerator SpawnSingleEnemyWithWarningRoutine(
        int selectedIndex,
        bool isElite)
    {
        bool spawned = false;
        int retryCount = Mathf.Max(1, dogumYenidenDenemeSayisi);

        float clearance = DusmanDogumBoslugu(selectedIndex);
        float warningRadius = Mathf.Max(
            uyariHalkaYaricapi,
            0.75f + clearance * 0.25f
        );

        float warningTime = DusmanUyariSuresi(selectedIndex);

        Color markerColor = isElite
            ? elitUyariRengi
            : normalUyariRengi;

        for (int attempt = 0; attempt < retryCount; attempt++)
        {
            if (
                !isWaveActive ||
                waveEnded ||
                dalgaDurumu != DalgaDurumu.Aktif ||
                !PrefabMevcut(selectedIndex)
            )
                break;

            Vector3 spawnPos;

            if (!GuvenliDogumPozisyonuHesapla(selectedIndex, out spawnPos))
            {
                yield return null;
                continue;
            }

            reservedSpawnPositions.Add(spawnPos);

            // Uyarý noktasý sabit kalýr. Son anda baþka noktaya kaydýrýlmaz.
            yield return StartCoroutine(
                UyariIsaretiGoster(
                    spawnPos,
                    warningRadius,
                    warningTime,
                    markerColor
                )
            );

            reservedSpawnPositions.Remove(spawnPos);

            if (!isWaveActive || waveEnded || !PrefabMevcut(selectedIndex))
                break;

            // Oyuncu uyarý sýrasýnda bölgeye geldiyse o noktada doðurma;
            // yeni uyarýyla yeni bir güvenli nokta aranýr.
            if (!DogumPozisyonuGecerli(spawnPos, selectedIndex, true))
            {
                yield return null;
                continue;
            }

            SpawnSingleEnemyAtPosition(
                selectedIndex,
                spawnPos,
                isElite
            );

            spawned = true;
            break;
        }

        pendingSpawns = Mathf.Max(0, pendingSpawns - 1);
        pendingByType[selectedIndex] = Mathf.Max(
            0,
            pendingByType[selectedIndex] - 1
        );

        if (!spawned && isElite)
        {
            Debug.LogWarning(
                "WaveManager: Elit düþman için güvenli doðum noktasý bulunamadý; elit doðumu atlandý."
            );
        }
    }

    private float DusmanUyariSuresi(int index)
    {
        float extra = 0f;

        if (index == 2 || index == 5)
            extra = 0.12f;
        else if (index == 3 || index == 7 || index == 8)
            extra = 0.2f;

        return Mathf.Max(0.25f, dogumUyariSuresi + extra);
    }

    // =========================================================
    // KAN KIRMIZISI DOGUM ISARETI
    // =========================================================

    private LineRenderer MarkerCizgisiOlustur(
        Transform parent,
        string name,
        float width,
        int sortingOrder,
        bool loop)
    {
        GameObject lineObj = new GameObject(name);
        lineObj.transform.SetParent(parent, false);

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = loop;
        lr.positionCount = loop ? 48 : 2;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.numCapVertices = 5;
        lr.numCornerVertices = 5;
        lr.alignment = LineAlignment.View;
        lr.textureMode = LineTextureMode.Stretch;
        lr.sortingOrder = sortingOrder;

        if (cachedLineMat != null)
            lr.sharedMaterial = cachedLineMat;

        return lr;
    }

    private void CemberNoktalariniAyarla(
        LineRenderer lr,
        float radius,
        int segments = 48)
    {
        if (lr == null)
            return;

        lr.positionCount = segments;

        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;

            lr.SetPosition(
                i,
                new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * uyariYassilik,
                    0f
                )
            );
        }
    }

    private void UyariIlerlemeYayiAyarla(
        LineRenderer lr,
        float radius,
        float progress,
        int segments = 56)
    {
        if (lr == null)
            return;

        progress = Mathf.Clamp01(progress);

        int count = Mathf.Max(
            2,
            Mathf.CeilToInt(segments * progress) + 1
        );

        lr.positionCount = count;

        for (int i = 0; i < count; i++)
        {
            float t = count <= 1 ? 0f : i / (float)(count - 1);
            float angle = -Mathf.PI * 0.5f + t * Mathf.PI * 2f * progress;

            lr.SetPosition(
                i,
                new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * uyariYassilik,
                    0f
                )
            );
        }
    }

    private IEnumerator UyariIsaretiGoster(
        Vector3 position,
        float radius,
        float duration,
        Color color)
    {
        if (
            duration <= 0f ||
            !isWaveActive ||
            waveEnded
        )
            yield break;

        GameObject markerObj = new GameObject("KanUyariIsareti");
        markerObj.transform.position = new Vector3(position.x, position.y, 0f);
        activeMarkers.Add(markerObj);

        // Dýþta kalýn koyu halka, içeride canlý kan kýrmýzýsý halka,
        // zaman ilerledikçe dolan parlak bir yay.
        LineRenderer outer = MarkerCizgisiOlustur(
            markerObj.transform,
            "KoyuDisHalka",
            uyariCizgiKalinligi * 1.35f,
            uyariSortingOrder,
            true
        );

        LineRenderer inner = MarkerCizgisiOlustur(
            markerObj.transform,
            "KanHalkasi",
            uyariCizgiKalinligi * 0.72f,
            uyariSortingOrder + 1,
            true
        );

        LineRenderer progress = MarkerCizgisiOlustur(
            markerObj.transform,
            "DolumYayi",
            uyariCizgiKalinligi * 1.05f,
            uyariSortingOrder + 2,
            false
        );

        CemberNoktalariniAyarla(outer, radius * 1.08f);
        CemberNoktalariniAyarla(inner, radius * 0.78f);

        Color darkBlood = new Color(0.16f, 0.005f, 0.025f, 0.95f);
        Color brightBlood = color;
        brightBlood.a = 0.96f;

        outer.startColor = darkBlood;
        outer.endColor = darkBlood;
        inner.startColor = brightBlood;
        inner.endColor = brightBlood;
        progress.startColor = Color.white;
        progress.endColor = brightBlood;

        float elapsed = 0f;

        while (
            elapsed < duration &&
            markerObj != null &&
            isWaveActive &&
            !waveEnded
        )
        {
            if (Time.timeScale > 0f)
            {
                elapsed += Time.deltaTime;

                float progress01 = Mathf.Clamp01(elapsed / duration);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 13f);
                float outerScale = Mathf.Lerp(1.12f, 0.98f, progress01);
                float innerScale = Mathf.Lerp(0.72f, 0.84f, progress01);

                CemberNoktalariniAyarla(
                    outer,
                    radius * outerScale
                );

                CemberNoktalariniAyarla(
                    inner,
                    radius * innerScale
                );

                UyariIlerlemeYayiAyarla(
                    progress,
                    radius * 0.98f,
                    progress01
                );

                Color pulseColor = Color.Lerp(
                    brightBlood,
                    new Color(1f, 0.22f, 0.36f, 1f),
                    pulse * 0.35f
                );

                inner.startColor = pulseColor;
                inner.endColor = pulseColor;
                progress.startColor = Color.white;
                progress.endColor = pulseColor;

                float widthPulse = Mathf.Lerp(0.9f, 1.18f, pulse);
                outer.startWidth = uyariCizgiKalinligi * 1.35f * widthPulse;
                outer.endWidth = outer.startWidth;
            }

            yield return null;
        }

        activeMarkers.Remove(markerObj);

        if (markerObj != null)
            Destroy(markerObj);
    }

    private void TemizleAktifUyarilar()
    {
        for (int i = activeMarkers.Count - 1; i >= 0; i--)
        {
            if (activeMarkers[i] != null)
                Destroy(activeMarkers[i]);
        }

        activeMarkers.Clear();
        reservedSpawnPositions.Clear();
    }

    // =========================================================
    // BOSS SPAWN
    // =========================================================

    private IEnumerator SpawnBossWithWarningRoutine(bool isFinalBoss)
    {
        GameObject bossPrefab =
            isFinalBoss ? finalBossPrefab : miniBossPrefab;

        if (bossPrefab == null)
        {
            Debug.LogError(
                isFinalBoss
                    ? "WaveManager: Final Boss prefabý atanmamýþ."
                    : "WaveManager: Mini Boss prefabý atanmamýþ."
            );

            spawnedAllEnemiesInWave = true;
            spawnRoutine = null;
            BitirDalgayi();
            yield break;
        }

        float bossWarningRadius = uyariHalkaYaricapi * (isFinalBoss ? 1.9f : 1.6f);
        float warningDuration = dogumUyariSuresi + bossEkUyariSuresi;

        while (isWaveActive && !waveEnded && !spawnedAllEnemiesInWave)
        {
            if (player == null)
                OyuncuReferansiniYenile();

            Vector3 spawnPos;

            if (!GuvenliDogumPozisyonuHesapla(-1, out spawnPos))
            {
                yield return null;
                continue;
            }

            reservedSpawnPositions.Add(spawnPos);

            yield return StartCoroutine(
                UyariIsaretiGoster(
                    spawnPos,
                    bossWarningRadius,
                    warningDuration,
                    bossUyariRengi
                )
            );

            reservedSpawnPositions.Remove(spawnPos);

            if (!isWaveActive || waveEnded)
                break;

            if (!DogumPozisyonuGecerli(spawnPos, -1, true))
            {
                yield return null;
                continue;
            }

            SpawnBossAtPosition(isFinalBoss, spawnPos);
            spawnedAllEnemiesInWave = true;
        }

        spawnRoutine = null;
    }

    private void SpawnBossAtPosition(
        bool isFinalBoss,
        Vector3 spawnPos)
    {
        GameObject prefab =
            isFinalBoss ? finalBossPrefab : miniBossPrefab;

        if (prefab == null)
            return;

        GameObject boss = Instantiate(
            prefab,
            spawnPos,
            Quaternion.identity
        );

        if (boss == null)
            return;

        SinirKoruyucuEkle(boss);

        enemiesRemaining++;
        activeSceneEnemies++;

        UpdateEnemyCountUI();

        float canCarpani =
            1f + ((currentWave - 1) * dalgaBasinaCanArtisi);

        float hasarCarpani =
            1f + ((currentWave - 1) * dalgaBasinaHasarArtisi);

        float hizCarpani = Mathf.Min(
            1.22f,
            1f + ((currentWave - 1) * 0.006f)
        );

        if (isFinalBoss)
        {
            FinalBossAI fScript =
                boss.GetComponent<FinalBossAI>();

            if (fScript != null)
            {
                fScript.maxHealth =
                    Mathf.Max(fScript.maxHealth, 4800f);

                fScript.bossBarPanel = bossBarPanel;
                fScript.bossHealthFill = bossHealthFill;
                fScript.bossNameText = bossNameText;

                fScript.InitHealthUI();
            }
        }
        else
        {
            MiniBossAI mScript =
                boss.GetComponent<MiniBossAI>();

            if (mScript != null)
            {
                float tabanCan =
                    Mathf.Max(mScript.maxHealth, 1600f);

                mScript.maxHealth =
                    currentWave >= secondMiniBossWave
                        ? Mathf.RoundToInt(tabanCan * 1.45f)
                        : tabanCan;

                mScript.DalgaOlcekle(
                    canCarpani,
                    hasarCarpani,
                    hizCarpani
                );

                mScript.bossBarPanel = bossBarPanel;
                mScript.bossHealthFill = bossHealthFill;
                mScript.bossNameText = bossNameText;

                mScript.InitHealthUI();
            }
        }
    }

    // =========================================================
    // DUSMAN OLUSTURMA / TAG / SINIR
    // =========================================================

    private void SpawnSingleEnemyAtPosition(
        int selectedIndex,
        Vector3 spawnPos,
        bool isElite)
    {
        if (player == null || !PrefabMevcut(selectedIndex))
            return;

        GameObject dusman = Instantiate(
            enemyPrefabs[selectedIndex],
            spawnPos,
            Quaternion.identity
        );

        if (dusman == null)
            return;

        dusman.tag = "Enemy";

        SinirKoruyucuEkle(dusman);
        DalgaCarpanlariUygula(dusman, isElite);

        if (isElite)
            ElitGorselUygula(dusman);

        enemiesRemaining++;
        activeSceneEnemies++;
        spawnedByType[selectedIndex]++;

        UpdateEnemyCountUI();
    }

    private void DalgaCarpanlariUygula(
        GameObject dusman,
        bool isElite)
    {
        if (dusman == null)
            return;

        float canCarpani =
            1f + ((currentWave - 1) * dalgaBasinaCanArtisi);

        float hasarCarpani =
            1f + ((currentWave - 1) * dalgaBasinaHasarArtisi);

        float hizCarpani = Mathf.Min(
            1.22f,
            1f + ((currentWave - 1) * 0.006f)
        );

        if (aktifPlan != null)
        {
            canCarpani *= aktifPlan.healthMultiplier;
            hasarCarpani *= aktifPlan.damageMultiplier;
            hizCarpani *= aktifPlan.speedMultiplier;
        }

        if (isElite && aktifPlan != null)
        {
            canCarpani *= aktifPlan.eliteHealthMultiplier;
            hasarCarpani *= aktifPlan.eliteDamageMultiplier;
            hizCarpani *= aktifPlan.eliteSpeedMultiplier;
        }

        MinikEnemy1 minik1 = dusman.GetComponent<MinikEnemy1>();
        if (minik1 != null)
        {
            minik1.DalgaOlcekle(
                canCarpani,
                hasarCarpani,
                hizCarpani,
                hasarCarpani
            );
            return;
        }

        MinikEnemy2 minik2 = dusman.GetComponent<MinikEnemy2>();
        if (minik2 != null)
        {
            minik2.DalgaOlcekle(
                canCarpani,
                hasarCarpani,
                hizCarpani
            );
            return;
        }

        BalikEnemy balik = dusman.GetComponent<BalikEnemy>();
        if (balik != null)
        {
            balik.DalgaOlcekle(
                canCarpani,
                hasarCarpani,
                hizCarpani
            );
            return;
        }

        DibineGirincePatlayanBitki bitki =
            dusman.GetComponent<DibineGirincePatlayanBitki>();

        if (bitki != null)
        {
            bitki.DalgaOlcekle(
                canCarpani,
                hasarCarpani,
                hizCarpani
            );
            return;
        }

        SabitDuranHavaTopuMisali top =
            dusman.GetComponent<SabitDuranHavaTopuMisali>();

        if (top != null)
        {
            top.DalgaOlcekle(
                canCarpani,
                hasarCarpani,
                hizCarpani,
                hasarCarpani
            );
            return;
        }

        Enemy yarasa = dusman.GetComponent<Enemy>();
        if (yarasa != null)
        {
            int yeniHasar = Mathf.Max(
                1,
                Mathf.RoundToInt(yarasa.damage * hasarCarpani)
            );

            yarasa.SetStats(
                yarasa.health * canCarpani,
                yarasa.moveSpeed * hizCarpani,
                yeniHasar
            );
            return;
        }

        OkcuAI okcu = dusman.GetComponent<OkcuAI>();
        if (okcu != null)
        {
            okcu.DalgaOlcekle(
                canCarpani,
                hasarCarpani,
                hizCarpani
            );
            return;
        }

        DashEnemyAI dash = dusman.GetComponent<DashEnemyAI>();
        if (dash != null)
        {
            dash.DalgaOlcekle(
                canCarpani,
                hasarCarpani,
                hizCarpani
            );
            return;
        }

        TankEnemyAI tank = dusman.GetComponent<TankEnemyAI>();
        if (tank != null)
        {
            tank.DalgaOlcekle(
                canCarpani,
                hasarCarpani,
                hizCarpani
            );
        }
    }

    private void ElitGorselUygula(GameObject dusman)
    {
        if (dusman == null)
            return;

        dusman.name = "ELÝT - " + dusman.name;

        SpriteRenderer mainSprite =
            dusman.GetComponentInChildren<SpriteRenderer>(true);

        if (mainSprite == null)
            return;

        Color c = mainSprite.color;
        Color bloodTint = new Color(0.95f, 0.16f, 0.30f, c.a);
        mainSprite.color = Color.Lerp(c, bloodTint, 0.42f);

        // Elit görünüm yalnýzca renk üzerinden verilir.
        // Böylece özel düþmanlarýn kendi görsel animasyonlarý ölçeði geri sýfýrlamaz.
    }

    private void SinirKoruyucuEkle(GameObject dusman)
    {
        if (dusman == null)
            return;

        ArenaSinirKilidi kilit =
            dusman.GetComponent<ArenaSinirKilidi>();

        if (kilit == null)
            kilit = dusman.AddComponent<ArenaSinirKilidi>();

        kilit.minSinir = minArenaIcSiniri;
        kilit.maxSinir = maxArenaIcSiniri;
        kilit.sinirPayi = 0.35f;
    }

    // =========================================================
    // GECICI DALGA NESNELERI
    // =========================================================

    public void RegisterWaveObject(GameObject obj)
    {
        if (obj == null || waveEnded)
            return;

        registeredWaveObjects.Add(obj);
    }

    public void UnregisterWaveObject(GameObject obj)
    {
        if (obj == null)
            return;

        registeredWaveObjects.Remove(obj);
    }

    private void TemizleDalgaNesneleri()
    {
        foreach (GameObject obj in registeredWaveObjects)
        {
            if (obj != null)
                Destroy(obj);
        }

        registeredWaveObjects.Clear();
    }

    // =========================================================
    // DUSMAN OLUMU
    // =========================================================

    public void EnemyDied()
    {
        if (waveEnded)
            return;

        // Öldürülen düþman sayýsýný güncelle.
        if (GameManager.Instance != null)
            GameManager.Instance.AddKill();

        enemiesRemaining = Mathf.Max(0, enemiesRemaining - 1);
        activeSceneEnemies = Mathf.Max(0, activeSceneEnemies - 1);

        UpdateEnemyCountUI();

        if (
            isBossWaveCurrent &&
            enemiesRemaining <= 0 &&
            isWaveActive &&
            spawnedAllEnemiesInWave
        )
        {
            BitirDalgayi();
        }
    }

    // =========================================================
    // DALGA SONU / MAGAZA
    // =========================================================

    private void BitirDalgayi()
    {
        if (
            waveEnded ||
            dalgaDurumu == DalgaDurumu.Magaza ||
            dalgaDurumu == DalgaDurumu.Zafer
        )
            return;

        waveEnded = true;
        isWaveActive = false;

        // HUD maðaza/zafer ekraný sýrasýnda görünmesin.
        GameplayHudAnindaGizle();

        waveTimer = 0f;
        enemiesRemaining = 0;
        activeSceneEnemies = 0;
        pendingSpawns = 0;

        dalgaDurumu =
            currentWave >= maxWave
                ? DalgaDurumu.Zafer
                : DalgaDurumu.Magaza;

        StopAllCoroutines();

        waveRoutine = null;
        spawnRoutine = null;

        TemizleAktifUyarilar();
        TemizleDalgaNesneleri();

        if (sureBitinceKalanDusmanlariTemizle)
            TemizleKalanDusmanlari();
        else
            SenkronizeSahneDusmanSayisi();

        GuncelleDalgaUI(true);
        UpdateEnemyCountUI();

        if (bossBarPanel != null)
            bossBarPanel.SetActive(false);

        OnWaveCompleted();
    }

    private void TemizleKalanDusmanlari()
    {
        GameObject[] kalanDusmanlar =
            GameObject.FindGameObjectsWithTag("Enemy");

        for (int i = 0; i < kalanDusmanlar.Length; i++)
        {
            if (kalanDusmanlar[i] != null)
                Destroy(kalanDusmanlar[i]);
        }

        activeSceneEnemies = 0;
        enemiesRemaining = 0;

        UpdateEnemyCountUI();
    }

    private void OnWaveCompleted()
    {
        UpgradeManager upgradeManager =
            FindFirstObjectByType<UpgradeManager>();

        if (currentWave >= maxWave)
        {
            dalgaDurumu = DalgaDurumu.Zafer;

            if (victoryPanel != null)
                victoryPanel.SetActive(true);

            if (shopPanel != null)
                shopPanel.SetActive(false);

            Time.timeScale = 0f;

            // Son bossun verdiði XP ile kazanýlan seçim haklarý da
            // zafer ekranýnýn üzerinde gösterilir.
            if (upgradeManager != null)
                upgradeManager.DalgaSonundaBekleyenSecimleriGoster();

            return;
        }

        dalgaDurumu = DalgaDurumu.Magaza;

        if (shopPanel != null)
        {
            shopPanel.SetActive(true);
            Time.timeScale = 0f;

            // Önce biriken seviye seçimleri, hepsi tamamlanýnca maðaza kullanýlýr.
            if (upgradeManager != null)
                upgradeManager.DalgaSonundaBekleyenSecimleriGoster();
        }
        else
        {
            // Maðaza paneli yoksa da bekleyen seviye seçimlerini kaybetme.
            Time.timeScale = 0f;
            bool secimAcildi = upgradeManager != null &&
                               upgradeManager.DalgaSonundaBekleyenSecimleriGoster();

            if (!secimAcildi)
            {
                Debug.LogWarning(
                    "WaveManager: Shop Panel atanmamýþ. Sonraki dalga otomatik baþlatýlýyor."
                );

                Time.timeScale = 1f;
                BaslatDalgaRutini();
            }
        }
    }

    // UpgradeManager biriken seviye seçimlerini bitirdiðinde çaðrýlýr.
    // Maðaza varsa maðazada bekler; maðaza yoksa sonraki dalgayý baþlatýr.
    public void SeviyeSecimleriTamamlandi()
    {
        if (currentWave >= maxWave || dalgaDurumu == DalgaDurumu.Zafer)
        {
            Time.timeScale = 0f;
            return;
        }

        if (dalgaDurumu != DalgaDurumu.Magaza)
            return;

        if (shopPanel == null)
        {
            Time.timeScale = 1f;
            BaslatDalgaRutini();
        }
        else
        {
            Time.timeScale = 0f;
        }
    }

    public void SonrakiDalgayaGec()
    {
        if (dalgaDurumu != DalgaDurumu.Magaza)
            return;

        if (nextWaveButtonUsed)
            return;

        if (currentWave >= maxWave)
            return;

        nextWaveButtonUsed = true;

        if (shopPanel != null)
            shopPanel.SetActive(false);

        Time.timeScale = 1f;

        BaslatDalgaRutini();
    }

    // =========================================================
    // UI / SENKRONIZASYON
    // =========================================================

    private void SenkronizeSahneDusmanSayisi()
    {
        GameObject[] canliDusmanlar =
            GameObject.FindGameObjectsWithTag("Enemy");

        activeSceneEnemies =
            canliDusmanlar != null
                ? canliDusmanlar.Length
                : 0;

        UpdateEnemyCountUI();
    }

    private void GuncelleDalgaUI(bool force = false)
    {
        int saniye = Mathf.CeilToInt(waveTimer);

        if (!force && saniye == lastDisplayedSecond)
            return;

        lastDisplayedSecond = saniye;

        if (waveText != null)
        {
            waveText.text =
                "DALGA " + currentWave.ToString("00") +
                " / " + maxWave.ToString("00");
        }

        if (waveTimerText != null)
        {
            int dakika = saniye / 60;
            int kalanSaniye = saniye % 60;

            waveTimerText.text =
                string.Format("{0:00}:{1:00}", dakika, kalanSaniye);
        }
    }

    private void UpdateEnemyCountUI()
    {
        int count = Mathf.Max(0, activeSceneEnemies);

        // Büyük sayý alaný yalnýzca sayýyý gösterir: 08, 14, 27...
        if (enemyCountText != null)
            enemyCountText.text = count.ToString("00");

        // Düþman sayýsý arttýkça renk daha tehditkâr bir kýrmýzýya yaklaþýr.
        float danger = Mathf.InverseLerp(5f, 28f, count);

        Color middleColor = Color.Lerp(
            enemyCountDusukRenk,
            enemyCountYogunRenk,
            Mathf.Clamp01(danger * 1.6f)
        );

        Color finalColor = Color.Lerp(
            middleColor,
            enemyCountTehlikeRenk,
            Mathf.Clamp01((danger - 0.55f) * 2.2f)
        );

        if (enemyCountText != null)
            enemyCountText.color = finalColor;

        if (enemyCountIcon != null)
            enemyCountIcon.color = finalColor;

        if (enemyCountLabelText != null)
        {
            Color labelColor = Color.Lerp(
                enemyCountDusukRenk,
                enemyCountYogunRenk,
                danger * 0.65f
            );

            labelColor.a = 0.88f;
            enemyCountLabelText.color = labelColor;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (player == null)
            OyuncuReferansiniYenile();

        if (player != null)
            OyuncuHareketiniOrnekle();

        if (isWaveActive && !waveEnded)
        {
            waveTimer = Mathf.Max(
                0f,
                waveTimer - Time.deltaTime
            );

            GuncelleDalgaUI();

            if (waveTimer <= 0f)
            {
                BitirDalgayi();
                return;
            }
        }

        if (Time.time >= nextEnemySyncTime)
        {
            nextEnemySyncTime = Time.time + 0.5f;
            SenkronizeSahneDusmanSayisi();
        }
    }

    // =========================================================
    // ARENA GIZMO
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.25f, 0.9f, 0.45f, 0.8f);

        Vector3 center = new Vector3(
            (minArenaIcSiniri.x + maxArenaIcSiniri.x) * 0.5f,
            (minArenaIcSiniri.y + maxArenaIcSiniri.y) * 0.5f,
            0f
        );

        Vector3 size = new Vector3(
            maxArenaIcSiniri.x - minArenaIcSiniri.x,
            maxArenaIcSiniri.y - minArenaIcSiniri.y,
            0f
        );

        Gizmos.DrawWireCube(center, size);

        if (player != null)
        {
            Gizmos.color = new Color(1f, 0.15f, 0.2f, 0.7f);

            Gizmos.DrawWireSphere(
                player.position,
                GercekMinimumDogumMesafesi()
            );
        }
    }
}

// =============================================================
// ARENA SINIR KILIDI
// =============================================================

public class ArenaSinirKilidi : MonoBehaviour
{
    public Vector2 minSinir;
    public Vector2 maxSinir;
    public float sinirPayi = 0.35f;

    private void LateUpdate()
    {
        Vector3 pos = transform.position;

        pos.x = Mathf.Clamp(
            pos.x,
            minSinir.x + sinirPayi,
            maxSinir.x - sinirPayi
        );

        pos.y = Mathf.Clamp(
            pos.y,
            minSinir.y + sinirPayi,
            maxSinir.y - sinirPayi
        );

        transform.position = pos;
    }
}
