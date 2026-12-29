using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RelentlessShopUI : MonoBehaviour
{
    [System.Serializable]
    public class ShopItemEntry
    {
        public string itemId;
        public string displayName;
        [TextArea(1, 3)] public string description;
        public Sprite icon;
        public float baseStatValue = 10f;
        public string statUnit = "Hasar";
    }

    [System.Serializable]
    public class OfferCardUI
    {
        public Button buyButton;
        public Image iconImage;
        public TMP_Text nameText;
        public TMP_Text descText;
        public TMP_Text priceText;
    }

    [System.Serializable]
    public class StatIcons
    {
        public Sprite hasar;
        public Sprite maksimumCan;
        public Sprite canYenileme;
        public Sprite canCalma;
        public Sprite hareketHizi;
        public Sprite beklemeAzaltma;
        public Sprite etkiAlani;
        public Sprite kritikSansi;
        public Sprite kritikHasari;
        public Sprite zirh;
        public Sprite toplamaMenzili;
        public Sprite kacinma;
        public Sprite sure;
        public Sprite kanKazanimi;
    }

    [Header("Ana Sistem Referanslarý")]
    public ShopManager shopManager;
    public WaveManager waveManager;
    public PlayerMovement player;
    public UpgradeManager upgradeManager;
    public GameObject settingsPanel;

    [Header("Maðaza Kan Göstergesi")]
    public TMP_Text shopBloodText;

    [Header("12 Eþya Tanýmý")]
    public List<ShopItemEntry> items = new List<ShopItemEntry>();

    [Header("3 Teklif Kartý & Yenile")]
    public OfferCardUI[] offerCards = new OfferCardUI[3];
    public Button rerollButton;

    [Header("Yenileme Maliyeti")]
    public TMP_Text rerollCostText;
    public int rerollBaseCost = 5;
    public int rerollCostIncrease = 1;

    public int rerollCost = 5;

    [Header("12 Envanter Slotu")]
    public List<Button> inventorySlots = new List<Button>();
    public Color emptySlotColor = new Color(1f, 1f, 1f, 0f);
    public Color filledSlotColor = Color.white;

    [Header("Geliþtirme Paneli")]
    public Image upgradeIcon;
    public TMP_Text upgradeNameText;
    public TMP_Text upgradeLevelText;
    public TMP_Text upgradeCurrentStatText;
    public TMP_Text upgradeNextStatText;
    public TMP_Text upgradeCostText;
    public Button upgradeButton;

    [Header("Ýstatistikler")]
    public Transform statsContent;
    public StatRowUI statRowPrefab;
    public StatIcons statIcons = new StatIcons();

    [Header("Maðazacý & Alt Butonlar")]
    public TMP_Text merchantDialogueText;
    public Button nextWaveButton;
    public Button settingsButton;

    [TextArea(2, 4)]
    public string[] merchantQuotes = new string[]
    {
        "Yüzüðün ilk sahibinin kaný hâlâ taþlarda kurumadý. Gücünü kanla besle.",
        "Her damla yeni bir diþ açar. Hangi yarayý derinleþtireceksin?",
        "Dalgalar sertleþiyor; zayýf kalan kaný yerde kalýr."
    };

    private readonly int[] currentOffers = new int[3]
    {
        -1, -1, -1
    };

    private readonly bool[] offerDiscounted = new bool[3];

    private int[] slotToItemIndex = new int[12];

    private int selectedItemIndex = -1;
    private int sonBilinenKan = -1;
    private int sonTeklifYenilenenDalga = -1;

    private float nextStatsRefreshTime = 0f;
    private string lastStatsSignature = "";

    private const int MAX_ITEM_COUNT = 12;
    private const float UPGRADE_DISCOUNT = 0.8f;
    private const float STATS_REFRESH_INTERVAL = 0.2f;

    private void Awake()
    {
        ReferanslariBul();

        if (items == null || items.Count == 0)
            FillDefaultItems();

        slotToItemIndex = new int[MAX_ITEM_COUNT];

        for (int i = 0; i < slotToItemIndex.Length; i++)
            slotToItemIndex[i] = -1;

        rerollCost = Mathf.Max(0, rerollBaseCost);

        BindButtons();

        TeklifleriYeniDalgaIcinHazirla();
    }

    private void OnEnable()
    {
        ReferanslariBul();

        if (BloodManager.Instance != null)
        {
            BloodManager.Instance.OnBloodChanged -= OnBloodChanged;
            BloodManager.Instance.OnBloodChanged += OnBloodChanged;
        }

        if (merchantDialogueText != null &&
            merchantQuotes != null &&
            merchantQuotes.Length > 0)
        {
            merchantDialogueText.text =
                merchantQuotes[Random.Range(0, merchantQuotes.Length)];
        }

        TeklifleriYeniDalgaIcinHazirla();

        sonBilinenKan = -1;
        lastStatsSignature = "";
        nextStatsRefreshTime = 0f;

        RefreshAllUI();
        Invoke(nameof(RefreshAllUI), 0.05f);
    }

    private void OnDisable()
    {
        CancelInvoke(nameof(RefreshAllUI));

        if (BloodManager.Instance != null)
            BloodManager.Instance.OnBloodChanged -= OnBloodChanged;
    }

    private void Update()
    {
        int guncelKan = GetCurrentBloodValue();

        if (guncelKan != sonBilinenKan)
        {
            sonBilinenKan = guncelKan;

            RefreshBloodUI();
            RefreshOffersUI();
            RefreshUpgradePanel();
            RefreshRerollUI();
        }

        if (statsContent != null &&
            statsContent.gameObject.activeInHierarchy &&
            Time.unscaledTime >= nextStatsRefreshTime)
        {
            nextStatsRefreshTime =
                Time.unscaledTime + STATS_REFRESH_INTERVAL;

            RefreshStatsUI();
        }
    }

    private void ReferanslariBul()
    {
        if (shopManager == null)
            shopManager = FindFirstObjectByType<ShopManager>();

        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        if (upgradeManager == null)
            upgradeManager = FindFirstObjectByType<UpgradeManager>();
    }

    private int GetCurrentWaveValue()
    {
        if (waveManager == null)
            waveManager = FindFirstObjectByType<WaveManager>();

        return waveManager != null
            ? Mathf.Max(1, waveManager.CurrentWave)
            : 1;
    }

    private void TeklifleriYeniDalgaIcinHazirla()
    {
        int currentWave = GetCurrentWaveValue();

        if (sonTeklifYenilenenDalga == currentWave)
            return;

        sonTeklifYenilenenDalga = currentWave;

        rerollCost = Mathf.Max(0, rerollBaseCost);

        RollOffers();
    }

    private void OnBloodChanged(int _)
    {
        RefreshAllUI();
    }

    private int GetCurrentBloodValue()
    {
        if (BloodManager.Instance != null)
            return BloodManager.Instance.CurrentBlood;

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        return player != null ? player.currentBlood : 0;
    }

    private bool SpendBloodSafe(int amount)
    {
        if (amount <= 0)
            return true;

        if (GetCurrentBloodValue() < amount)
            return false;

        if (BloodManager.Instance != null)
            return BloodManager.Instance.SpendBlood(amount);

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        return player != null && player.SpendBlood(amount);
    }

    private void AddBloodSafe(int amount)
    {
        if (amount <= 0)
            return;

        if (BloodManager.Instance != null)
        {
            BloodManager.Instance.AddBlood(amount);
            return;
        }

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        if (player != null)
            player.AddBlood(amount);
    }

    private void RestoreBloodTo(int targetBlood)
    {
        int currentBlood = GetCurrentBloodValue();
        int difference = targetBlood - currentBlood;

        if (difference > 0)
            AddBloodSafe(difference);
        else if (difference < 0)
            SpendBloodSafe(-difference);
    }

    private void RefreshBloodUI()
    {
        int guncelKan = GetCurrentBloodValue();

        sonBilinenKan = guncelKan;

        if (shopBloodText != null)
            shopBloodText.text = guncelKan.ToString();
    }

    private void RefreshRerollUI()
    {
        int currentBlood = GetCurrentBloodValue();

        if (rerollCostText != null)
            rerollCostText.text = $"{rerollCost} Kan";

        if (rerollButton != null)
            rerollButton.interactable = currentBlood >= rerollCost;
    }

    private void FillDefaultItems()
    {
        items = new List<ShopItemEntry>
        {
            new ShopItemEntry { itemId = "ArcOrb", displayName = "Arc Orb", description = "Etrafýnda dönen ark küresi yakýndaki düþmanlara çarpar.", baseStatValue = 14f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "AshRupture", displayName = "Kül Patlamasý", description = "Zamanla kül patlamasý tetikleyerek alaný yakar.", baseStatValue = 22f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "GallowsSpike", displayName = "Ýnfaz Kazýðý", description = "Zeminden ani infaz kazýklarý çýkarýr.", baseStatValue = 26f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "ShroudPool", displayName = "Kefen Havuzu", description = "Düþmanlarý yavaþlatan ve yýpratan karanlýk havuz býrakýr.", baseStatValue = 12f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "HystericCleave", displayName = "Histerik Feryat", description = "Geniþ bir yarýçapta yýkýcý kesme dalgasý savurur.", baseStatValue = 28f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "BleedingSteps", displayName = "Kanayan Adýmlar", description = "Yürüdüðün izlerde kanlý tuzaklar býrakýr.", baseStatValue = 11f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "LeaveMeAlone", displayName = "Beni Yalnýz Býrak", description = "Yaklaþan düþmanlarý iten koruyucu halka oluþturur.", baseStatValue = 15f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "ShadowCompanion", displayName = "Gölge Yoldaþ", description = "Seni takip eden gölge suret saldýrýlara katýlýr.", baseStatValue = 16f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "EchoOfMistakes", displayName = "Hatalarýn Dönüþü", description = "Geçmiþ darbe yankýlarýný düþmanlara geri yansýtýr.", baseStatValue = 20f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "DontDieForMe", displayName = "Benim Ýçin Ölme", description = "Feda edilen ruh enerjisini yýkýcý güce çevirir.", baseStatValue = 25f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "SurvivorGuilt", displayName = "Vicdan Baðý", description = "Hayatta kalmanýn bedeli olarak zincirlerle baðlar.", baseStatValue = 18f, statUnit = "Hasar" },
            new ShopItemEntry { itemId = "EndOfTheRoad", displayName = "Yolun Sonu", description = "Aðýr ve delici son darbe atýþlarý gönderir.", baseStatValue = 35f, statUnit = "Hasar" }
        };
    }

    private void BindButtons()
    {
        if (offerCards != null)
        {
            for (int i = 0; i < Mathf.Min(3, offerCards.Length); i++)
            {
                int idx = i;

                if (offerCards[i] != null &&
                    offerCards[i].buyButton != null)
                {
                    offerCards[i].buyButton.onClick.RemoveAllListeners();
                    offerCards[i].buyButton.onClick.AddListener(
                        () => BuyOffer(idx)
                    );
                }
            }
        }

        if (rerollButton != null)
        {
            rerollButton.onClick.RemoveAllListeners();
            rerollButton.onClick.AddListener(OnRerollClicked);
        }

        for (int s = 0; s < inventorySlots.Count; s++)
        {
            int slotIdx = s;

            if (inventorySlots[s] != null)
            {
                inventorySlots[s].onClick.RemoveAllListeners();
                inventorySlots[s].onClick.AddListener(
                    () => OnInventorySlotClicked(slotIdx)
                );
            }
        }

        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.onClick.AddListener(OnUpgradeClicked);
        }

        if (nextWaveButton != null)
        {
            nextWaveButton.onClick.RemoveAllListeners();
            nextWaveButton.onClick.AddListener(() =>
            {
                if (player != null)
                    player.YeniDalgaIcinCanYenile();

                if (waveManager != null)
                    waveManager.SonrakiDalgayaGec();
            });
        }

        if (settingsButton != null)
        {
            settingsButton.onClick.RemoveAllListeners();
            settingsButton.onClick.AddListener(() =>
            {
                if (settingsPanel != null)
                    settingsPanel.SetActive(!settingsPanel.activeSelf);
            });
        }
    }

    private int GetItemLevel(int index)
    {
        if (shopManager == null || index < 0 || index >= MAX_ITEM_COUNT)
            return 0;

        return shopManager.GetSeviye(index);
    }

    private float GetItemCostMultiplier(int index)
    {
        if (shopManager == null)
            return 1f;

        switch (index)
        {
            case 0: return shopManager.arcOrbMaliyetCarpani;
            case 1: return shopManager.ashRuptureMaliyetCarpani;
            case 2: return shopManager.spikeMaliyetCarpani;
            case 3: return shopManager.poolMaliyetCarpani;
            case 4: return shopManager.cleaveMaliyetCarpani;
            case 5: return shopManager.stepMaliyetCarpani;
            case 6: return shopManager.leaveMeAloneMaliyetCarpani;
            case 7: return shopManager.shadowMaliyetCarpani;
            case 8: return shopManager.mistakesMaliyetCarpani;
            case 9: return shopManager.dontDieMaliyetCarpani;
            case 10: return shopManager.guiltMaliyetCarpani;
            case 11: return shopManager.endOfRoadMaliyetCarpani;
            default: return 1f;
        }
    }

    private int GetOwnedCount()
    {
        int count = 0;

        for (int i = 0; i < Mathf.Min(items.Count, MAX_ITEM_COUNT); i++)
        {
            if (GetItemLevel(i) > 0)
                count++;
        }

        return count;
    }

    private int GetBaseCost(int itemIndex, int level)
    {
        int temel = shopManager != null
            ? Mathf.Max(1, shopManager.temelMaliyet)
            : 10;

        int ek = shopManager != null
            ? Mathf.Max(1, shopManager.seviyeBasinaEkMaliyet)
            : 2;

        float egilim = shopManager != null
            ? shopManager.seviyeEgilimCarpani
            : 1.022f;

        int dalga = waveManager != null
            ? Mathf.Max(1, waveManager.CurrentWave)
            : 1;

        float dalgaArtis = shopManager != null
            ? shopManager.dalgaBasinaMaliyetArtisi
            : 0.02f;

        float maxDalga = shopManager != null
            ? shopManager.maxDalgaCarpani
            : 1.75f;

        float esyaCarpani =
            Mathf.Max(0.1f, GetItemCostMultiplier(itemIndex));

        float dalgaCarpan = Mathf.Clamp(
            1f + ((dalga - 1) * dalgaArtis),
            1f,
            Mathf.Max(1f, maxDalga)
        );

        float ham = (temel + (level * ek)) *
                    Mathf.Pow(egilim, level);

        return Mathf.Max(
            1,
            Mathf.RoundToInt(ham * dalgaCarpan * esyaCarpani)
        );
    }

    private float GetActiveDiscountMultiplier(int offerSlot)
    {
        float mult = 1f;

        if (offerSlot >= 0 && offerSlot < offerDiscounted.Length && offerDiscounted[offerSlot])
            mult *= UPGRADE_DISCOUNT;

        if (upgradeManager != null && upgradeManager.tuccarinLutfuAktif)
            mult *= Mathf.Clamp01(1f - upgradeManager.tuccarinLutfuIndirimOrani);

        return mult;
    }

    private int GetOfferCost(int offerSlot)
    {
        if (offerSlot < 0 || offerSlot >= currentOffers.Length)
            return 0;

        int itemIdx = currentOffers[offerSlot];

        if (itemIdx < 0)
            return 0;

        int lvl = GetItemLevel(itemIdx);
        int cost = GetBaseCost(itemIdx, lvl);
        float mult = GetActiveDiscountMultiplier(offerSlot);

        if (mult < 0.9999f)
            cost = Mathf.Max(1, Mathf.RoundToInt(cost * mult));

        return cost;
    }

    public void OnRerollClicked()
    {
        if (GetCurrentBloodValue() < rerollCost)
            return;

        if (!SpendBloodSafe(rerollCost))
            return;

        RollOffers();

        rerollCost += Mathf.Max(0, rerollCostIncrease);

        RefreshAllUI();
    }

    public void RollOffers()
    {
        List<int> pool = new List<int>();

        int count = Mathf.Min(MAX_ITEM_COUNT, items.Count);

        for (int i = 0; i < count; i++)
            pool.Add(i);

        for (int i = 0; i < currentOffers.Length; i++)
        {
            currentOffers[i] = -1;
            offerDiscounted[i] = false;

            if (pool.Count == 0)
                continue;

            int pick = Random.Range(0, pool.Count);
            int chosen = pool[pick];

            pool.RemoveAt(pick);

            currentOffers[i] = chosen;
            offerDiscounted[i] = GetItemLevel(chosen) > 0;
        }
    }

    private void BuyOffer(int offerSlot)
    {
        if (offerSlot < 0 || offerSlot >= currentOffers.Length)
            return;

        if (shopManager == null)
            return;

        int itemIdx = currentOffers[offerSlot];

        if (itemIdx < 0 || itemIdx >= items.Count)
            return;

        int lvl = GetItemLevel(itemIdx);
        int maxLvl = shopManager.maksimumSeviye;

        if (lvl >= maxLvl)
            return;

        if (lvl == 0 &&
            GetOwnedCount() >= shopManager.maksimumAktifSlot)
            return;

        int cost = GetOfferCost(offerSlot);

        if (GetCurrentBloodValue() < cost)
            return;

        int normalCost = GetBaseCost(itemIdx, lvl);
        int indirimFarki = Mathf.Max(0, normalCost - cost);

        int eskiKan = GetCurrentBloodValue();

        if (indirimFarki > 0)
            AddBloodSafe(indirimFarki);

        TriggerShopPurchase(itemIdx);

        int yeniSeviye = GetItemLevel(itemIdx);

        if (yeniSeviye <= lvl)
        {
            RestoreBloodTo(eskiKan);
            RefreshAllUI();
            return;
        }

        if (upgradeManager != null && upgradeManager.tuccarinLutfuAktif)
            upgradeManager.TuccarinLutfunuKullan();

        EnsureItemInInventorySlot(itemIdx);

        selectedItemIndex = itemIdx;
        offerDiscounted[offerSlot] = true;

        RefreshAllUI();
    }

    private void TriggerShopPurchase(int itemIdx)
    {
        if (shopManager == null)
            return;

        switch (itemIdx)
        {
            case 0: shopManager.ArcOrbSatinAl(); break;
            case 1: shopManager.AshRuptureSatinAl(); break;
            case 2: shopManager.SpikeSatinAl(); break;
            case 3: shopManager.ShroudPoolSatinAl(); break;
            case 4: shopManager.HystericCleaveSatinAl(); break;
            case 5: shopManager.BleedingStepsSatinAl(); break;
            case 6: shopManager.LeaveMeAloneSatinAl(); break;
            case 7: shopManager.ShadowCompanionSatinAl(); break;
            case 8: shopManager.EchoOfMistakesSatinAl(); break;
            case 9: shopManager.DontDieForMeSatinAl(); break;
            case 10: shopManager.SurvivorGuiltSatinAl(); break;
            case 11: shopManager.EndOfTheRoadSatinAl(); break;
        }
    }

    private void EnsureItemInInventorySlot(int itemIdx)
    {
        if (slotToItemIndex == null || slotToItemIndex.Length == 0)
            return;

        for (int i = 0; i < slotToItemIndex.Length; i++)
        {
            if (slotToItemIndex[i] == itemIdx)
                return;
        }

        for (int i = 0; i < slotToItemIndex.Length; i++)
        {
            if (slotToItemIndex[i] == -1)
            {
                slotToItemIndex[i] = itemIdx;
                return;
            }
        }
    }

    private void OnInventorySlotClicked(int slotIdx)
    {
        if (slotIdx < 0 || slotIdx >= slotToItemIndex.Length)
            return;

        int itemIdx = slotToItemIndex[slotIdx];

        if (itemIdx >= 0 && itemIdx < items.Count)
        {
            selectedItemIndex = itemIdx;
            RefreshUpgradePanel();
        }
    }

    private void OnUpgradeClicked()
    {
        if (selectedItemIndex < 0 || shopManager == null)
            return;

        int lvl = GetItemLevel(selectedItemIndex);

        if (lvl <= 0 || lvl >= shopManager.maksimumSeviye)
            return;

        int cost = GetBaseCost(selectedItemIndex, lvl);

        if (GetCurrentBloodValue() < cost)
            return;

        TriggerShopPurchase(selectedItemIndex);

        int yeniSeviye = GetItemLevel(selectedItemIndex);

        if (yeniSeviye > lvl)
            RefreshAllUI();
        else
            RefreshUpgradePanel();
    }

    public void RefreshAllUI()
    {
        RefreshBloodUI();
        RefreshOffersUI();
        RefreshInventoryUI();
        RefreshUpgradePanel();

        lastStatsSignature = "";
        RefreshStatsUI();

        RefreshRerollUI();
    }

    private void RefreshOffersUI()
    {
        int currentBlood = GetCurrentBloodValue();
        int owned = GetOwnedCount();

        int maxSlots = shopManager != null
            ? shopManager.maksimumAktifSlot
            : MAX_ITEM_COUNT;

        int maxLvl = shopManager != null
            ? shopManager.maksimumSeviye
            : 100;

        bool lutfAktif = upgradeManager != null && upgradeManager.tuccarinLutfuAktif;

        if (offerCards == null)
            return;

        for (int i = 0; i < Mathf.Min(3, offerCards.Length); i++)
        {
            OfferCardUI card = offerCards[i];

            if (card == null)
                continue;

            int itemIdx = currentOffers[i];

            if (itemIdx < 0 || itemIdx >= items.Count)
            {
                if (card.nameText != null)
                    card.nameText.text = "—";

                if (card.descText != null)
                    card.descText.text = "";

                if (card.priceText != null)
                    card.priceText.text = "";

                if (card.iconImage != null)
                {
                    card.iconImage.sprite = null;
                    card.iconImage.color = emptySlotColor;
                }

                if (card.buyButton != null)
                    card.buyButton.interactable = false;

                continue;
            }

            ShopItemEntry entry = items[itemIdx];

            int lvl = GetItemLevel(itemIdx);
            int cost = GetOfferCost(i);

            if (card.iconImage != null)
            {
                card.iconImage.sprite = entry.icon;
                card.iconImage.preserveAspect = true;
                card.iconImage.color =
                    entry.icon != null ? Color.white : emptySlotColor;
            }

            if (card.nameText != null)
            {
                card.nameText.text = lvl > 0
                    ? $"{entry.displayName} (Sv.{lvl})"
                    : entry.displayName;
            }

            if (card.descText != null)
                card.descText.text = entry.description;

            bool isMax = lvl >= maxLvl;
            bool slotFull = lvl == 0 && owned >= maxSlots;
            bool canAfford = currentBlood >= cost;

            if (card.priceText != null)
            {
                if (isMax)
                    card.priceText.text = $"MAKS {maxLvl}";
                else if (slotFull)
                    card.priceText.text = "SLOT DOLU";
                else if (lutfAktif)
                    card.priceText.text = $"{cost} Kan (Lütuf)";
                else if (offerDiscounted[i])
                    card.priceText.text = $"{cost} Kan (-%20)";
                else
                    card.priceText.text = $"{cost} Kan";
            }

            if (card.buyButton != null)
            {
                card.buyButton.interactable =
                    !isMax && !slotFull && canAfford;
            }
        }
    }

    private void RefreshInventoryUI()
    {
        for (int i = 0; i < inventorySlots.Count; i++)
        {
            Button btn = inventorySlots[i];

            if (btn == null)
                continue;

            Image img = btn.GetComponent<Image>();

            if (img == null)
                continue;

            int itemIdx = i < slotToItemIndex.Length
                ? slotToItemIndex[i]
                : -1;

            if (itemIdx >= 0 &&
                itemIdx < items.Count &&
                items[itemIdx].icon != null)
            {
                img.sprite = items[itemIdx].icon;
                img.preserveAspect = true;
                img.color = filledSlotColor;
            }
            else
            {
                img.sprite = null;
                img.color = emptySlotColor;
            }
        }
    }

    private void RefreshUpgradePanel()
    {
        if (selectedItemIndex < 0 ||
            selectedItemIndex >= items.Count ||
            shopManager == null)
        {
            if (upgradeIcon != null)
            {
                upgradeIcon.sprite = null;
                upgradeIcon.color = emptySlotColor;
            }

            if (upgradeNameText != null)
                upgradeNameText.text = "Eþya seçilmedi";

            if (upgradeLevelText != null)
                upgradeLevelText.text = "";

            if (upgradeCurrentStatText != null)
                upgradeCurrentStatText.text = "";

            if (upgradeNextStatText != null)
                upgradeNextStatText.text = "";

            if (upgradeCostText != null)
                upgradeCostText.text = "";

            if (upgradeButton != null)
                upgradeButton.interactable = false;

            return;
        }

        ShopItemEntry entry = items[selectedItemIndex];

        int lvl = GetItemLevel(selectedItemIndex);
        int maxLvl = shopManager.maksimumSeviye;

        if (lvl <= 0)
        {
            if (upgradeNameText != null)
                upgradeNameText.text = "Eþya bulunamadý";

            if (upgradeLevelText != null)
                upgradeLevelText.text = "";

            if (upgradeCurrentStatText != null)
                upgradeCurrentStatText.text = "";

            if (upgradeNextStatText != null)
                upgradeNextStatText.text = "";

            if (upgradeCostText != null)
                upgradeCostText.text = "";

            if (upgradeButton != null)
                upgradeButton.interactable = false;

            return;
        }

        float curMult = shopManager.EsyaGucCarpaniHesapla(lvl);

        float nextMult = shopManager.EsyaGucCarpaniHesapla(
            Mathf.Min(maxLvl, lvl + 1)
        );

        float curVal = entry.baseStatValue * curMult;
        float nextVal = entry.baseStatValue * nextMult;

        if (upgradeIcon != null)
        {
            upgradeIcon.sprite = entry.icon;
            upgradeIcon.preserveAspect = true;
            upgradeIcon.color =
                entry.icon != null ? Color.white : emptySlotColor;
        }

        if (upgradeNameText != null)
            upgradeNameText.text = entry.displayName;

        if (upgradeLevelText != null)
            upgradeLevelText.text = $"Seviye: {lvl} / {maxLvl}";

        if (upgradeCurrentStatText != null)
            upgradeCurrentStatText.text =
                $"Mevcut {entry.statUnit}: {curVal:0.0}";

        if (lvl >= maxLvl)
        {
            if (upgradeNextStatText != null)
                upgradeNextStatText.text = "Sonraki: MAKS SEVÝYE";

            if (upgradeCostText != null)
                upgradeCostText.text = "MAKS";

            if (upgradeButton != null)
                upgradeButton.interactable = false;
        }
        else
        {
            int cost = GetBaseCost(selectedItemIndex, lvl);
            int currentBlood = GetCurrentBloodValue();

            if (upgradeNextStatText != null)
                upgradeNextStatText.text =
                    $"Sonraki {entry.statUnit}: {nextVal:0.0}";

            if (upgradeCostText != null)
                upgradeCostText.text = $"{cost} Kan";

            if (upgradeButton != null)
                upgradeButton.interactable = currentBlood >= cost;
        }
    }

    private void RefreshStatsUI()
    {
        if (statsContent == null || statRowPrefab == null)
            return;

        ReferanslariBul();

        if (upgradeManager == null || player == null)
            return;

        int maxCan = player.maxHealth;
        float maxCanBonus = upgradeManager.GetMaksimumCanBonusu();

        float hasarBonus = upgradeManager.GetHasarBonusuYuzde();
        float canYenilemeBonus = upgradeManager.GetCanYenilemeBonusu();
        float canCalmaBonus = upgradeManager.GetCanCalmaBonusuYuzde();
        float hareketHiziBonus = upgradeManager.GetHareketHiziBonusuYuzde();
        float dolumHiziBonus = upgradeManager.GetBeklemeAzaltmaBonusuYuzde();
        float alanBonus = upgradeManager.GetEtkiAlaniBonusuYuzde();
        float kritikSansBonus = upgradeManager.GetKritikSansBonusuYuzde();
        float kritikHasarBonus = upgradeManager.GetKritikHasariBonusuYuzde();
        float zirhBonus = upgradeManager.GetZirhBonusuYuzde();
        float toplamaBonus = upgradeManager.GetToplamaMenziliBonusuYuzde();
        float kacinmaBonus = upgradeManager.GetKacinmaBonusuYuzde();
        float etkiSuresiBonus = upgradeManager.GetSureBonusuYuzde();
        float kanBonus = upgradeManager.GetKanKazanimiBonusuYuzde();

        string statsSignature =
            $"{maxCan}|{maxCanBonus:F2}|{hasarBonus:F2}|{canYenilemeBonus:F2}|" +
            $"{canCalmaBonus:F2}|{hareketHiziBonus:F2}|{dolumHiziBonus:F2}|" +
            $"{alanBonus:F2}|{kritikSansBonus:F2}|{kritikHasarBonus:F2}|" +
            $"{zirhBonus:F2}|{toplamaBonus:F2}|{kacinmaBonus:F2}|" +
            $"{etkiSuresiBonus:F2}|{kanBonus:F2}";

        if (statsSignature == lastStatsSignature)
            return;

        lastStatsSignature = statsSignature;

        for (int i = statsContent.childCount - 1; i >= 0; i--)
            Destroy(statsContent.GetChild(i).gameObject);

        AddStatRow(statIcons.maksimumCan,
            $"Maksimum Can: {maxCan}",
            GetTierColor(maxCanBonus, 120f));

        AddStatRow(statIcons.hasar,
            $"Hasar: {FormatBonusValue(hasarBonus)}",
            GetTierColor(hasarBonus, 150f));

        AddStatRow(statIcons.canYenileme,
            $"Can Yenileme: {FormatFlatValue(canYenilemeBonus)}/sn",
            GetTierColor(canYenilemeBonus, 10f));

        AddStatRow(statIcons.canCalma,
            $"Can Çalma: {FormatBonusValue(canCalmaBonus)}",
            GetTierColor(canCalmaBonus, 30f));

        AddStatRow(statIcons.hareketHizi,
            $"Hareket Hýzý: {FormatBonusValue(hareketHiziBonus)}",
            GetTierColor(hareketHiziBonus, 80f));

        AddStatRow(statIcons.beklemeAzaltma,
            $"Dolum Hýzý: {FormatBonusValue(dolumHiziBonus)}",
            GetTierColor(dolumHiziBonus, 60f));

        AddStatRow(statIcons.etkiAlani,
            $"Etki Alaný: {FormatBonusValue(alanBonus)}",
            GetTierColor(alanBonus, 100f));

        AddStatRow(statIcons.kritikSansi,
            $"Kritik Þansý: {FormatBonusValue(kritikSansBonus)}",
            GetTierColor(kritikSansBonus, 60f));

        AddStatRow(statIcons.kritikHasari,
            $"Kritik Hasarý: {FormatBonusValue(kritikHasarBonus)}",
            GetTierColor(kritikHasarBonus, 150f));

        AddStatRow(statIcons.zirh,
            $"Zýrh: {FormatBonusValue(zirhBonus)}",
            GetTierColor(zirhBonus, 50f));

        AddStatRow(statIcons.toplamaMenzili,
            $"Toplama Menzili: {FormatBonusValue(toplamaBonus)}",
            GetTierColor(toplamaBonus, 140f));

        AddStatRow(statIcons.kacinma,
            $"Kaçýnma: {FormatBonusValue(kacinmaBonus)}",
            GetTierColor(kacinmaBonus, 50f));

        AddStatRow(statIcons.sure,
            $"Etki Süresi: {FormatBonusValue(etkiSuresiBonus)}",
            GetTierColor(etkiSuresiBonus, 100f));

        AddStatRow(statIcons.kanKazanimi,
            $"Kan Kazanýmý: {FormatBonusValue(kanBonus)}",
            GetTierColor(kanBonus, 150f));
    }

    private string FormatBonusValue(float value)
    {
        if (value > 0.001f)
            return $"+{value:0.#}%";

        if (value < -0.001f)
            return $"-{Mathf.Abs(value):0.#}%";

        return "0%";
    }

    private string FormatFlatValue(float value)
    {
        if (value > 0.001f)
            return $"+{value:0.#}";

        if (value < -0.001f)
            return $"-{Mathf.Abs(value):0.#}";

        return "0";
    }

    private Color GetTierColor(float bonusValue, float maxScale)
    {
        if (bonusValue <= 0.001f)
            return new Color(0.95f, 0.92f, 0.88f, 1f);

        float t = Mathf.Clamp01(bonusValue / Mathf.Max(0.01f, maxScale));

        Color yesil = new Color(0.24f, 0.90f, 0.41f, 1f);
        Color mavi = new Color(0.22f, 0.71f, 1.00f, 1f);
        Color mor = new Color(0.75f, 0.42f, 1.00f, 1f);
        Color kirmizi = new Color(1.00f, 0.28f, 0.28f, 1f);

        if (t <= 0.35f)
            return Color.Lerp(yesil, mavi, t / 0.35f);

        if (t <= 0.70f)
            return Color.Lerp(mavi, mor, (t - 0.35f) / 0.35f);

        return Color.Lerp(mor, kirmizi, (t - 0.70f) / 0.30f);
    }

    private void AddStatRow(Sprite icon, string text, Color rowColor)
    {
        if (statRowPrefab == null || statsContent == null)
            return;

        StatRowUI row = Instantiate(statRowPrefab, statsContent);
        row.Setup(icon, text, rowColor);
    }
}