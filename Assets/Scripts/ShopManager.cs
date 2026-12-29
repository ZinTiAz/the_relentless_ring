
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    [Header("Referanslar")]
    public PlayerMovement player;
    public WaveManager waveManager;

    [Header("Maðaza & Slot Dengesi (30 Dalga / 100 Seviye)")]
    [Tooltip("Ayný anda sahip olunabilecek maksimum farklý eþya slotu.")]
    public int maksimumAktifSlot = 12;
    [Range(1, 200)] public int maksimumSeviye = 100;
    public int temelMaliyet = 10;
    public int seviyeBasinaEkMaliyet = 2;

    [Header("Zayýf Baþlangýç & 30 Dalga Güçlenme")]
    [Range(0.05f, 1f)] public float baslangicGucCarpani = 0.25f;
    [Range(0.01f, 0.5f)] public float seviyeBasinaGucArtisi = 0.045f;
    public float maxEsyaGucCarpani = 5.0f;

    [Header("Dalga & Uzun Süreli Maliyet Ölçekleme")]
    public float dalgaBasinaMaliyetArtisi = 0.02f;
    public float maxDalgaCarpani = 1.75f;
    [Range(1.005f, 1.08f)] public float seviyeEgilimCarpani = 1.022f;

    [Header("1. Eþya: Arc Orb")]
    public GameObject arcOrbPrefab;
    public Button arcOrbButton;
    public TMP_Text arcOrbYaziText;
    [Range(0.5f, 2f)] public float arcOrbMaliyetCarpani = 1.0f;
    private int arcOrbSeviye = 0;
    private ArcOrb aktifOrbScript;

    [Header("2. Eþya: Ash Rupture")]
    public GameObject ashRupturePrefab;
    public Button ashRuptureButton;
    public TMP_Text ashRuptureYaziText;
    [Range(0.5f, 2f)] public float ashRuptureMaliyetCarpani = 1.05f;
    private int ashRuptureSeviye = 0;
    private AshRupture aktifRuptureScript;

    [Header("3. Eþya: Gallows Spike")]
    public GameObject spikeSpawnerPrefab;
    public Button spikeButton;
    public TMP_Text spikeYaziText;
    [Range(0.5f, 2f)] public float spikeMaliyetCarpani = 1.0f;
    private int spikeSeviye = 0;
    private GallowsSpikeSpawner aktifSpikeScript;

    [Header("4. Eþya: Shroud Pool")]
    public GameObject poolSpawnerPrefab;
    public Button poolButton;
    public TMP_Text poolYaziText;
    [Range(0.5f, 2f)] public float poolMaliyetCarpani = 1.05f;
    private int poolSeviye = 0;
    private ShroudPoolSpawner aktifPoolScript;

    [Header("5. Eþya: Hysteric Cleave")]
    public GameObject cleavePrefab;
    public Button cleaveButton;
    public TMP_Text cleaveYaziText;
    [Range(0.5f, 2f)] public float cleaveMaliyetCarpani = 1.0f;
    private int cleaveSeviye = 0;
    private HystericCleaveSpawner aktifCleaveScript;

    [Header("6. Eþya: Bleeding Steps")]
    public GameObject stepPrefab;
    public Button stepButton;
    public TMP_Text stepYaziText;
    [Range(0.5f, 2f)] public float stepMaliyetCarpani = 0.95f;
    private int stepSeviye = 0;
    private BleedingStepsSpawner aktifStepScript;

    [Header("7. Eþya: Leave Me Alone")]
    public GameObject leaveMeAlonePrefab;
    public Button leaveMeAloneButton;
    public TMP_Text leaveMeAloneYaziText;
    [Range(0.5f, 2f)] public float leaveMeAloneMaliyetCarpani = 1.05f;
    private int leaveMeAloneSeviye = 0;
    private LeaveMeAlone aktifLeaveMeAloneScript;

    [Header("8. Eþya: Shadow Companion")]
    public GameObject shadowPrefab;
    public Button shadowButton;
    public TMP_Text shadowYaziText;
    [Range(0.5f, 2f)] public float shadowMaliyetCarpani = 1.15f;
    private int shadowSeviye = 0;
    private ShadowCompanion aktifShadowScript;

    [Header("9. Eþya: Echo of Mistakes")]
    public GameObject mistakesPrefab;
    public Button mistakesButton;
    public TMP_Text mistakesYaziText;
    [Range(0.5f, 2f)] public float mistakesMaliyetCarpani = 1.0f;
    private int mistakesSeviye = 0;
    private EchoOfMistakesSpawner aktifMistakesScript;

    [Header("10. Eþya: Don't Die For Me")]
    public GameObject dontDiePrefab;
    public Button dontDieButton;
    public TMP_Text dontDieYaziText;
    [Range(0.5f, 2f)] public float dontDieMaliyetCarpani = 1.15f;
    private int dontDieSeviye = 0;
    private DontDieForMeSpawner aktifDontDieScript;

    [Header("11. Eþya: Hayatta Kalanýn Azabý")]
    public Material guiltChainMat;
    public Sprite[] guiltKareleri;
    public Button guiltButton;
    public TMP_Text guiltYaziText;
    [Range(0.5f, 2f)] public float guiltMaliyetCarpani = 1.10f;
    private int guiltSeviye = 0;
    private SurvivorGuiltSpawner aktifGuiltScript;

    [Header("12. Eþya: Yolun Sonu")]
    public GameObject endOfRoadPrefab;
    public Button endOfRoadButton;
    public TMP_Text endOfRoadYaziText;
    [Range(0.5f, 2f)] public float endOfRoadMaliyetCarpani = 1.20f;
    private int endOfRoadSeviye = 0;
    private EndOfTheRoadSpawner aktifEndOfRoadScript;

    private int sonBilinenKan = -1;

    public int GetSeviye(int index)
    {
        switch (index)
        {
            case 0: return arcOrbSeviye;
            case 1: return ashRuptureSeviye;
            case 2: return spikeSeviye;
            case 3: return poolSeviye;
            case 4: return cleaveSeviye;
            case 5: return stepSeviye;
            case 6: return leaveMeAloneSeviye;
            case 7: return shadowSeviye;
            case 8: return mistakesSeviye;
            case 9: return dontDieSeviye;
            case 10: return guiltSeviye;
            case 11: return endOfRoadSeviye;
            default: return 0;
        }
    }

    private int MevcutKan()
    {
        if (BloodManager.Instance != null)
            return BloodManager.Instance.CurrentBlood;

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        return player != null ? player.currentBlood : 0;
    }

    private bool KanHarca(int miktar)
    {
        if (miktar <= 0)
            return true;

        if (BloodManager.Instance != null)
            return BloodManager.Instance.SpendBlood(miktar);

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        return player != null && player.SpendBlood(miktar);
    }

    private void Awake()
    {
        ReferanslariBul();
    }

    private void Start()
    {
        ReferanslariBul();
        EsyaGucunuOyuncuyaYansit();
        GuncelleUI();
    }

    private void OnEnable()
    {
        ReferanslariBul();

        if (BloodManager.Instance != null)
        {
            BloodManager.Instance.OnBloodChanged -= HandleBloodChanged;
            BloodManager.Instance.OnBloodChanged += HandleBloodChanged;
        }

        GuncelleUI();
    }

    private void OnDisable()
    {
        if (BloodManager.Instance != null)
            BloodManager.Instance.OnBloodChanged -= HandleBloodChanged;
    }

    private void ReferanslariBul()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();
    }

    private void HandleBloodChanged(int _)
    {
        GuncelleUI();
    }

    private void Update()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        int guncelKan = MevcutKan();

        if (guncelKan != sonBilinenKan)
            GuncelleUI();
    }

    public void KanDegisti()
    {
        GuncelleUI();
    }

    private int AktifSlotSayisi()
    {
        int sayi = 0;

        if (arcOrbSeviye > 0) sayi++;
        if (ashRuptureSeviye > 0) sayi++;
        if (spikeSeviye > 0) sayi++;
        if (poolSeviye > 0) sayi++;
        if (cleaveSeviye > 0) sayi++;
        if (stepSeviye > 0) sayi++;
        if (leaveMeAloneSeviye > 0) sayi++;
        if (shadowSeviye > 0) sayi++;
        if (mistakesSeviye > 0) sayi++;
        if (dontDieSeviye > 0) sayi++;
        if (guiltSeviye > 0) sayi++;
        if (endOfRoadSeviye > 0) sayi++;

        return sayi;
    }

    private bool YeniEsyaAlinabilirMi(int mevcutSeviye)
    {
        if (mevcutSeviye > 0)
            return true;

        return AktifSlotSayisi() < Mathf.Max(0, maksimumAktifSlot);
    }

    private float DalgaMaliyetCarpaniAl()
    {
        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        int dalga = waveManager != null
            ? Mathf.Max(1, waveManager.CurrentWave)
            : 1;

        float carpan = 1f +
            ((dalga - 1) * Mathf.Max(0f, dalgaBasinaMaliyetArtisi));

        return Mathf.Clamp(
            carpan,
            1f,
            Mathf.Max(1f, maxDalgaCarpani)
        );
    }

    public float EsyaGucCarpaniHesapla(int seviye)
    {
        if (seviye <= 0)
            return 0f;

        float carpan = baslangicGucCarpani +
            ((seviye - 1) * seviyeBasinaGucArtisi);

        return Mathf.Clamp(
            carpan,
            baslangicGucCarpani,
            Mathf.Max(baslangicGucCarpani, maxEsyaGucCarpani)
        );
    }

    private float OrtalamaAktifEsyaGucu()
    {
        float toplam = 0f;
        int aktifAdet = 0;

        void Ekle(int seviye)
        {
            if (seviye <= 0)
                return;

            toplam += EsyaGucCarpaniHesapla(seviye);
            aktifAdet++;
        }

        Ekle(arcOrbSeviye);
        Ekle(ashRuptureSeviye);
        Ekle(spikeSeviye);
        Ekle(poolSeviye);
        Ekle(cleaveSeviye);
        Ekle(stepSeviye);
        Ekle(leaveMeAloneSeviye);
        Ekle(shadowSeviye);
        Ekle(mistakesSeviye);
        Ekle(dontDieSeviye);
        Ekle(guiltSeviye);
        Ekle(endOfRoadSeviye);

        return aktifAdet > 0
            ? toplam / aktifAdet
            : baslangicGucCarpani;
    }

    private void EsyaGucunuOyuncuyaYansit()
    {
        if (player == null)
            return;

        float ortalamaGuc = OrtalamaAktifEsyaGucu();

        player.esyaHasarCarpani = Mathf.Clamp(
            ortalamaGuc,
            0.15f,
            maxEsyaGucCarpani
        );
    }

    private int MaliyetHesapla(int mevcutSeviye, float esyaCarpani = 1f)
    {
        int seviyeIndex = Mathf.Max(0, mevcutSeviye);

        float seviyeKatkisi =
            seviyeIndex * Mathf.Max(1, seviyeBasinaEkMaliyet);

        float yumusakEgilim =
            Mathf.Pow(seviyeEgilimCarpani, seviyeIndex);

        float hamMaliyet =
            (Mathf.Max(1, temelMaliyet) + seviyeKatkisi) *
            yumusakEgilim;

        float toplamCarpan =
            DalgaMaliyetCarpaniAl() * Mathf.Max(0.1f, esyaCarpani);

        return Mathf.Max(
            1,
            Mathf.RoundToInt(hamMaliyet * toplamCarpan)
        );
    }

    private bool SatinAlmaOnKontrol(
        int mevcutSeviye,
        bool prefabGerekli,
        GameObject prefab,
        float esyaCarpani)
    {
        ReferanslariBul();

        if (player == null)
            return false;

        if (mevcutSeviye >= maksimumSeviye)
            return false;

        if (!YeniEsyaAlinabilirMi(mevcutSeviye))
            return false;

        if (mevcutSeviye == 0 && prefabGerekli && prefab == null)
            return false;

        int maliyet = MaliyetHesapla(mevcutSeviye, esyaCarpani);

        if (MevcutKan() < maliyet)
            return false;

        return KanHarca(maliyet);
    }

    public void ArcOrbSatinAl()
    {
        if (!SatinAlmaOnKontrol(arcOrbSeviye, true, arcOrbPrefab, arcOrbMaliyetCarpani))
            return;

        if (arcOrbSeviye == 0)
        {
            GameObject obj = Instantiate(
                arcOrbPrefab,
                player.transform.position + Vector3.right * 2f,
                Quaternion.identity
            );

            aktifOrbScript = obj.GetComponent<ArcOrb>();

            if (aktifOrbScript == null)
            {
                Debug.LogError("Arc Orb prefabýnda ArcOrb scripti bulunamadý.");
                Destroy(obj);
                return;
            }

            aktifOrbScript.oyuncu = player.transform;
        }

        arcOrbSeviye++;
        aktifOrbScript.SeviyeGuncelle(arcOrbSeviye);
        SatinAlmaSonrasi();
    }

    public void AshRuptureSatinAl()
    {
        if (!SatinAlmaOnKontrol(ashRuptureSeviye, true, ashRupturePrefab, ashRuptureMaliyetCarpani))
            return;

        if (ashRuptureSeviye == 0)
        {
            GameObject obj = Instantiate(
                ashRupturePrefab,
                player.transform.position,
                Quaternion.identity
            );

            aktifRuptureScript = obj.GetComponent<AshRupture>();

            if (aktifRuptureScript == null)
            {
                Debug.LogError("Ash Rupture prefabýnda AshRupture scripti bulunamadý.");
                Destroy(obj);
                return;
            }

            aktifRuptureScript.oyuncu = player.transform;
        }

        ashRuptureSeviye++;
        aktifRuptureScript.SeviyeGuncelle(ashRuptureSeviye);
        SatinAlmaSonrasi();
    }

    public void SpikeSatinAl()
    {
        if (!SatinAlmaOnKontrol(spikeSeviye, true, spikeSpawnerPrefab, spikeMaliyetCarpani))
            return;

        if (spikeSeviye == 0)
        {
            GameObject obj = Instantiate(
                spikeSpawnerPrefab,
                player.transform.position,
                Quaternion.identity
            );

            aktifSpikeScript = obj.GetComponent<GallowsSpikeSpawner>();

            if (aktifSpikeScript == null)
            {
                Debug.LogError("Spike prefabýnda GallowsSpikeSpawner scripti bulunamadý.");
                Destroy(obj);
                return;
            }

            aktifSpikeScript.oyuncu = player.transform;
        }

        spikeSeviye++;
        aktifSpikeScript.SeviyeGuncelle(spikeSeviye);
        SatinAlmaSonrasi();
    }

    public void ShroudPoolSatinAl()
    {
        if (!SatinAlmaOnKontrol(poolSeviye, true, poolSpawnerPrefab, poolMaliyetCarpani))
            return;

        if (poolSeviye == 0)
        {
            aktifPoolScript = player.gameObject.AddComponent<ShroudPoolSpawner>();
            aktifPoolScript.poolPrefab = poolSpawnerPrefab;
        }

        poolSeviye++;
        aktifPoolScript.SeviyeGuncelle(poolSeviye);
        SatinAlmaSonrasi();
    }

    public void HystericCleaveSatinAl()
    {
        if (!SatinAlmaOnKontrol(cleaveSeviye, true, cleavePrefab, cleaveMaliyetCarpani))
            return;

        if (cleaveSeviye == 0)
        {
            aktifCleaveScript = player.gameObject.AddComponent<HystericCleaveSpawner>();
            aktifCleaveScript.cleavePrefab = cleavePrefab;
        }

        cleaveSeviye++;
        aktifCleaveScript.SeviyeGuncelle(cleaveSeviye);
        SatinAlmaSonrasi();
    }

    public void BleedingStepsSatinAl()
    {
        if (!SatinAlmaOnKontrol(stepSeviye, true, stepPrefab, stepMaliyetCarpani))
            return;

        if (stepSeviye == 0)
        {
            aktifStepScript = player.gameObject.AddComponent<BleedingStepsSpawner>();
            aktifStepScript.stepPrefab = stepPrefab;
        }

        stepSeviye++;
        aktifStepScript.SeviyeGuncelle(stepSeviye);
        SatinAlmaSonrasi();
    }

    public void LeaveMeAloneSatinAl()
    {
        if (!SatinAlmaOnKontrol(leaveMeAloneSeviye, true, leaveMeAlonePrefab, leaveMeAloneMaliyetCarpani))
            return;

        if (leaveMeAloneSeviye == 0)
        {
            GameObject obj = Instantiate(
                leaveMeAlonePrefab,
                player.transform.position,
                Quaternion.identity
            );

            aktifLeaveMeAloneScript = obj.GetComponent<LeaveMeAlone>();

            if (aktifLeaveMeAloneScript == null)
            {
                Debug.LogError("Leave Me Alone prefabýnda LeaveMeAlone scripti bulunamadý.");
                Destroy(obj);
                return;
            }

            aktifLeaveMeAloneScript.oyuncu = player.transform;
        }

        leaveMeAloneSeviye++;
        aktifLeaveMeAloneScript.SeviyeGuncelle(leaveMeAloneSeviye);
        SatinAlmaSonrasi();
    }

    public void ShadowCompanionSatinAl()
    {
        if (!SatinAlmaOnKontrol(shadowSeviye, true, shadowPrefab, shadowMaliyetCarpani))
            return;

        if (shadowSeviye == 0)
        {
            GameObject obj = Instantiate(
                shadowPrefab,
                player.transform.position,
                Quaternion.identity
            );

            aktifShadowScript = obj.GetComponent<ShadowCompanion>();

            if (aktifShadowScript == null)
            {
                Debug.LogError("Shadow prefabýnda ShadowCompanion scripti bulunamadý.");
                Destroy(obj);
                return;
            }

            aktifShadowScript.oyuncu = player.transform;
        }

        shadowSeviye++;
        aktifShadowScript.SeviyeGuncelle(shadowSeviye);
        SatinAlmaSonrasi();
    }

    public void EchoOfMistakesSatinAl()
    {
        if (!SatinAlmaOnKontrol(mistakesSeviye, true, mistakesPrefab, mistakesMaliyetCarpani))
            return;

        if (mistakesSeviye == 0)
        {
            aktifMistakesScript = player.gameObject.AddComponent<EchoOfMistakesSpawner>();
            aktifMistakesScript.mistakePrefab = mistakesPrefab;
        }

        mistakesSeviye++;
        aktifMistakesScript.SeviyeGuncelle(mistakesSeviye);
        SatinAlmaSonrasi();
    }

    public void DontDieForMeSatinAl()
    {
        if (!SatinAlmaOnKontrol(dontDieSeviye, true, dontDiePrefab, dontDieMaliyetCarpani))
            return;

        if (dontDieSeviye == 0)
        {
            aktifDontDieScript = player.gameObject.AddComponent<DontDieForMeSpawner>();
            aktifDontDieScript.soulPrefab = dontDiePrefab;
        }

        dontDieSeviye++;
        aktifDontDieScript.SeviyeGuncelle(dontDieSeviye);
        SatinAlmaSonrasi();
    }

    public void SurvivorGuiltSatinAl()
    {
        if (!SatinAlmaOnKontrol(guiltSeviye, false, null, guiltMaliyetCarpani))
            return;

        if (guiltSeviye == 0)
        {
            aktifGuiltScript = player.gameObject.AddComponent<SurvivorGuiltSpawner>();
            aktifGuiltScript.zincirMateryali = guiltChainMat;
            aktifGuiltScript.zincirKareleri = guiltKareleri;
        }

        guiltSeviye++;
        aktifGuiltScript.SeviyeGuncelle(guiltSeviye);
        SatinAlmaSonrasi();
    }

    public void EndOfTheRoadSatinAl()
    {
        if (!SatinAlmaOnKontrol(endOfRoadSeviye, true, endOfRoadPrefab, endOfRoadMaliyetCarpani))
            return;

        if (endOfRoadSeviye == 0)
        {
            aktifEndOfRoadScript = player.gameObject.AddComponent<EndOfTheRoadSpawner>();
            aktifEndOfRoadScript.projectilePrefab = endOfRoadPrefab;
        }

        endOfRoadSeviye++;
        aktifEndOfRoadScript.SeviyeGuncelle(endOfRoadSeviye);
        SatinAlmaSonrasi();
    }

    private void SatinAlmaSonrasi()
    {
        EsyaGucunuOyuncuyaYansit();
        GuncelleUI();
    }

    private void ButonUIYonet(
        Button btn,
        TMP_Text yaziText,
        string esyaAdi,
        int seviye,
        bool slotlarDolu,
        int guncelKan,
        float esyaCarpani)
    {
        if (yaziText == null)
            return;

        if (seviye >= maksimumSeviye)
        {
            yaziText.text = esyaAdi + "\n(MAKS " + maksimumSeviye + ")";

            if (btn != null)
                btn.interactable = false;

            return;
        }

        if (seviye == 0 && slotlarDolu)
        {
            yaziText.text = esyaAdi + "\n(SLOT DOLU)";

            if (btn != null)
                btn.interactable = false;

            return;
        }

        int maliyet = MaliyetHesapla(seviye, esyaCarpani);
        bool yeterliKan = guncelKan >= maliyet;

        if (btn != null)
            btn.interactable = yeterliKan;

        if (seviye == 0)
        {
            yaziText.text = esyaAdi + "\n(" + maliyet + " Kan)";
        }
        else
        {
            yaziText.text =
                esyaAdi + " (Sev " + (seviye + 1) + ")\n(" + maliyet + " Kan)";
        }
    }

    public void GuncelleUI()
    {
        int guncelKan = MevcutKan();
        sonBilinenKan = guncelKan;

        bool slotlarDolu =
            AktifSlotSayisi() >= Mathf.Max(0, maksimumAktifSlot);

        ButonUIYonet(arcOrbButton, arcOrbYaziText, "Arc Orb", arcOrbSeviye, slotlarDolu, guncelKan, arcOrbMaliyetCarpani);
        ButonUIYonet(ashRuptureButton, ashRuptureYaziText, "Kül Patlamasý", ashRuptureSeviye, slotlarDolu, guncelKan, ashRuptureMaliyetCarpani);
        ButonUIYonet(spikeButton, spikeYaziText, "Ýnfaz Kazýðý", spikeSeviye, slotlarDolu, guncelKan, spikeMaliyetCarpani);
        ButonUIYonet(poolButton, poolYaziText, "Kefen Havuzu", poolSeviye, slotlarDolu, guncelKan, poolMaliyetCarpani);
        ButonUIYonet(cleaveButton, cleaveYaziText, "Histerik Feryat", cleaveSeviye, slotlarDolu, guncelKan, cleaveMaliyetCarpani);
        ButonUIYonet(stepButton, stepYaziText, "Kanayan Adýmlar", stepSeviye, slotlarDolu, guncelKan, stepMaliyetCarpani);
        ButonUIYonet(leaveMeAloneButton, leaveMeAloneYaziText, "Beni Yalnýz Býrak", leaveMeAloneSeviye, slotlarDolu, guncelKan, leaveMeAloneMaliyetCarpani);
        ButonUIYonet(shadowButton, shadowYaziText, "Gölge Yoldaþ", shadowSeviye, slotlarDolu, guncelKan, shadowMaliyetCarpani);
        ButonUIYonet(mistakesButton, mistakesYaziText, "Hatalarýn Dönüþü", mistakesSeviye, slotlarDolu, guncelKan, mistakesMaliyetCarpani);
        ButonUIYonet(dontDieButton, dontDieYaziText, "Benim Ýçin Ölme", dontDieSeviye, slotlarDolu, guncelKan, dontDieMaliyetCarpani);
        ButonUIYonet(guiltButton, guiltYaziText, "Vicdan Baðý", guiltSeviye, slotlarDolu, guncelKan, guiltMaliyetCarpani);
        ButonUIYonet(endOfRoadButton, endOfRoadYaziText, "Yolun Sonu", endOfRoadSeviye, slotlarDolu, guncelKan, endOfRoadMaliyetCarpani);
    }
}
