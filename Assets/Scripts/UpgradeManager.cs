using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeManager : MonoBehaviour
{
    [Header("Paneller ve Referanslar")]
    public GameObject levelUpPanel;
    public GameObject shopPanel;
    public PlayerMovement player;

    public enum UpgradeType
    {
        Hasar,
        MaksimumCan,
        CanYenileme,
        HareketHizi,
        BeklemeAzaltma,
        EtkiAlani,
        KritikSans,
        KritikHasari,
        Zirh,
        ToplamaMenzili,
        Kacinma,
        Sure,
        KanKazanimi,
        CanCalma,
        OzelCan,
        OzelKan,
        OzelIndirim
    }

    [System.Serializable]
    public class UpgradeCard
    {
        public string kartAdi;

        [TextArea]
        public string aciklama;

        public UpgradeType tip;
    }

    [Header("3 Butonun UI Referansları")]
    public Button[] secimButonlari;
    public TMP_Text[] kartBaslikTextleri;
    public TMP_Text[] kartAciklamaTextleri;

    // ------------------------------------------------
    // KART İKONLARI
    // ------------------------------------------------

    [Header("3 Kartın İkon Image Referansları")]
    public Image[] kartIkonlari;

    [Header("Normal Yükseltme İkonları")]

    public Sprite hasarIkonu;
    public Sprite maksimumCanIkonu;
    public Sprite canYenilemeIkonu;
    public Sprite hareketHiziIkonu;
    public Sprite beklemeAzaltmaIkonu;
    public Sprite etkiAlaniIkonu;
    public Sprite kritikSansIkonu;
    public Sprite kritikHasariIkonu;
    public Sprite zirhIkonu;
    public Sprite toplamaMenziliIkonu;
    public Sprite kacinmaIkonu;
    public Sprite sureIkonu;
    public Sprite kanKazanimiIkonu;
    public Sprite canCalmaIkonu;

    [Header("Özel Yükseltme İkonları")]

    public Sprite ozelCanIkonu;
    public Sprite ozelKanIkonu;
    public Sprite ozelIndirimIkonu;

    // ------------------------------------------------
    // İSTATİSTİK SEVİYELERİ
    // ------------------------------------------------

    [Header("İstatistik Seviyeleri")]

    [Range(1, 100)]
    public int maksimumStatSeviyesi = 10;

    public int hasarSeviyesi;
    public int maksimumCanSeviyesi;
    public int canYenilemeSeviyesi;
    public int hareketHiziSeviyesi;
    public int beklemeAzaltmaSeviyesi;
    public int etkiAlaniSeviyesi;
    public int kritikSansSeviyesi;
    public int kritikHasariSeviyesi;
    public int zirhSeviyesi;
    public int toplamaMenziliSeviyesi;
    public int kacinmaSeviyesi;
    public int sureSeviyesi;
    public int kanKazanimiSeviyesi;
    public int canCalmaSeviyesi;

    // ------------------------------------------------
    // ÖZEL BONUSLAR
    // ------------------------------------------------

    [Header("Özel Bonuslar")]

    public int ozelKanMiktari = 30;
    public int ozelCanMiktari = 25;

    [Range(0.05f, 0.75f)]
    public float tuccarinLutfuIndirimOrani = 0.25f;

    public bool tuccarinLutfuAktif { get; private set; }

    // ------------------------------------------------
    // SEVİYE SEÇİMİ AKIŞI
    // ------------------------------------------------

    [Header("Seviye Seçimi Akışı")]

    [Tooltip("Açıksa seviye atlama kartları savaş sırasında açılmaz; dalga sonunda toplu olarak gösterilir.")]
    public bool secimleriDalgaSonunaErtele = true;

    [SerializeField, Min(0)]
    private int bekleyenSeviyeSecimiSayisi;

    public int BekleyenSeviyeSecimiSayisi =>
        bekleyenSeviyeSecimiSayisi;

    private bool dalgaSonuSecimleriAktif;

    private readonly UpgradeCard[] secenekler =
        new UpgradeCard[3];

    private readonly List<UpgradeCard> kartHavuzu = new();

    private bool menuAcik;
    private bool butonlarBaglandi;
    private bool baslangicDegerleriKaydedildi;

    // ------------------------------------------------
    // SEÇİM ANİMASYONU
    // ------------------------------------------------

    [Header("Seçim Animasyonu")]

    [SerializeField]
    private float secimAnimasyonuSuresi = 0.38f;

    [SerializeField]
    private float panelKapanmaSuresi = 0.18f;

    [SerializeField]
    private float sonrakiSecimBekleme = 0.12f;

    private bool secimAnimasyonuOynuyor;
    private bool panelKapatmaAnimasyonuOynuyor;

    private CanvasGroup levelUpCanvasGroup;

    // ------------------------------------------------
    // BAŞLANGIÇ İSTATİSTİKLERİ
    // ------------------------------------------------

    private float baslangicMoveSpeed;
    private float baslangicBeklemeCarpani;
    private float baslangicEtkiAlani;
    private float baslangicKritikSans;
    private float baslangicKritikHasari;
    private float baslangicZirh;
    private float baslangicToplamaMenzili;
    private float baslangicKacinma;
    private float baslangicSure;
    private float baslangicKanCarpani;
    private float baslangicCanCalma;
    private float baslangicCanYenileme;

    private int baslangicMaxHealth;

    // ------------------------------------------------
    // AWAKE
    // ------------------------------------------------

    private void Awake()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        if (levelUpPanel != null)
        {
            levelUpCanvasGroup =
                levelUpPanel.GetComponent<CanvasGroup>();

            if (levelUpCanvasGroup == null)
            {
                levelUpCanvasGroup =
                    levelUpPanel.AddComponent<CanvasGroup>();
            }
        }

        BaslangicDegerleriniKaydet();

        VarsayilanKartlariDoldur();

        ButonDinleyicileriniBagla();
    }

    private void OnDestroy()
    {
        ButonDinleyicileriniKaldir();
    }

    // ------------------------------------------------
    // TÜCCAR BONUSU
    // ------------------------------------------------

    public void TuccarinLutfunuKullan()
    {
        tuccarinLutfuAktif = false;
    }

    // ------------------------------------------------
    // BAŞLANGIÇ DEĞERLERİNİ KAYDET
    // ------------------------------------------------

    private void BaslangicDegerleriniKaydet()
    {
        if (baslangicDegerleriKaydedildi)
            return;

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        if (player == null)
            return;

        baslangicMoveSpeed = player.moveSpeed;
        baslangicBeklemeCarpani = player.beklemeCarpani;
        baslangicEtkiAlani = player.etkiAlaniCarpani;
        baslangicKritikSans = player.kritikSans;
        baslangicKritikHasari = player.kritikHasarCarpani;
        baslangicZirh = player.zirh;
        baslangicToplamaMenzili = player.toplamaMenziliCarpani;
        baslangicKacinma = player.kacınmaSansı;
        baslangicSure = player.sureCarpani;
        baslangicKanCarpani = player.kanCarpani;
        baslangicCanCalma = player.canCalmaOrani;
        baslangicCanYenileme = player.canYenilemeSaniyede;
        baslangicMaxHealth = player.maxHealth;

        baslangicDegerleriKaydedildi = true;
    }

    // ------------------------------------------------
    // BUTON DİNLEYİCİLERİ
    // ------------------------------------------------

    private void ButonDinleyicileriniBagla()
    {
        if (butonlarBaglandi || secimButonlari == null)
            return;

        if (secimButonlari.Length > 0 &&
            secimButonlari[0] != null)
        {
            secimButonlari[0].onClick.AddListener(Buton1Secildi);
        }

        if (secimButonlari.Length > 1 &&
            secimButonlari[1] != null)
        {
            secimButonlari[1].onClick.AddListener(Buton2Secildi);
        }

        if (secimButonlari.Length > 2 &&
            secimButonlari[2] != null)
        {
            secimButonlari[2].onClick.AddListener(Buton3Secildi);
        }

        butonlarBaglandi = true;
    }

    private void ButonDinleyicileriniKaldir()
    {
        if (secimButonlari == null)
            return;

        if (secimButonlari.Length > 0 &&
            secimButonlari[0] != null)
        {
            secimButonlari[0].onClick.RemoveListener(Buton1Secildi);
        }

        if (secimButonlari.Length > 1 &&
            secimButonlari[1] != null)
        {
            secimButonlari[1].onClick.RemoveListener(Buton2Secildi);
        }

        if (secimButonlari.Length > 2 &&
            secimButonlari[2] != null)
        {
            secimButonlari[2].onClick.RemoveListener(Buton3Secildi);
        }

        butonlarBaglandi = false;
    }

    // ------------------------------------------------
    // İKON SEÇİM SİSTEMİ
    // ------------------------------------------------

    private Sprite IkonAl(UpgradeType tip)
    {
        switch (tip)
        {
            case UpgradeType.Hasar:
                return hasarIkonu;

            case UpgradeType.MaksimumCan:
                return maksimumCanIkonu;

            case UpgradeType.CanYenileme:
                return canYenilemeIkonu;

            case UpgradeType.HareketHizi:
                return hareketHiziIkonu;

            case UpgradeType.BeklemeAzaltma:
                return beklemeAzaltmaIkonu;

            case UpgradeType.EtkiAlani:
                return etkiAlaniIkonu;

            case UpgradeType.KritikSans:
                return kritikSansIkonu;

            case UpgradeType.KritikHasari:
                return kritikHasariIkonu;

            case UpgradeType.Zirh:
                return zirhIkonu;

            case UpgradeType.ToplamaMenzili:
                return toplamaMenziliIkonu;

            case UpgradeType.Kacinma:
                return kacinmaIkonu;

            case UpgradeType.Sure:
                return sureIkonu;

            case UpgradeType.KanKazanimi:
                return kanKazanimiIkonu;

            case UpgradeType.CanCalma:
                return canCalmaIkonu;

            case UpgradeType.OzelCan:
                return ozelCanIkonu;

            case UpgradeType.OzelKan:
                return ozelKanIkonu;

            case UpgradeType.OzelIndirim:
                return ozelIndirimIkonu;

            default:
                return null;
        }
    }

    private void KartIkonunuGuncelle(int index, UpgradeType tip)
    {
        if (kartIkonlari == null ||
            kartIkonlari.Length <= index ||
            kartIkonlari[index] == null)
        {
            return;
        }

        Image ikon = kartIkonlari[index];

        Sprite yeniIkon = IkonAl(tip);

        ikon.sprite = yeniIkon;

        // Sprite atanmadıysa Image görünmesin.
        ikon.enabled = yeniIkon != null;

        // İkonun oranı bozulmasın.
        ikon.preserveAspect = true;

        // İkona tıklama engellenmesin.
        ikon.raycastTarget = false;
    }

    private void KartIkonunuTemizle(int index)
    {
        if (kartIkonlari == null ||
            kartIkonlari.Length <= index ||
            kartIkonlari[index] == null)
        {
            return;
        }

        kartIkonlari[index].sprite = null;
        kartIkonlari[index].enabled = false;
    }

    // ------------------------------------------------
    // KART HAVUZU
    // ------------------------------------------------

    private void VarsayilanKartlariDoldur()
    {
        kartHavuzu.Clear();

        Ekle(
            UpgradeType.Hasar,
            "Hasar +10",
            "Mermi, yakın dövüş ve eşyaların verdiği hasarı %10 artırır."
        );

        Ekle(
            UpgradeType.MaksimumCan,
            "Maksimum Can +15",
            "Maksimum can sınırını 15 artırır ve anında 15 can yeniler."
        );

        Ekle(
            UpgradeType.CanYenileme,
            "Can Yenileme +0.5/sn",
            "Her saniye kendiliğinden dolan pasif can miktarını 0.5 artırır."
        );

        Ekle(
            UpgradeType.CanCalma,
            "Can Çalma +2",
            "Vurduğun hasarın %2'si kadar can çeker."
        );

        Ekle(
            UpgradeType.HareketHizi,
            "Hareket Hızı +6",
            "Karakterinin yürüme ve kaçma hızını %6 artırır."
        );

        Ekle(
            UpgradeType.BeklemeAzaltma,
            "Dolum Hızı +5",
            "Atış, yakın dövüş ve eşya bekleme sürelerini %5 kısaltarak daha sık vurmanı sağlar."
        );

        Ekle(
            UpgradeType.EtkiAlani,
            "Etki Alanı +8",
            "Alan etkili saldırıların ve patlamaların yarıçapını %8 büyütür."
        );

        Ekle(
            UpgradeType.KritikSans,
            "Kritik Şansı +3",
            "Kritik vuruş yapma ihtimalini %3 artırır."
        );

        Ekle(
            UpgradeType.KritikHasari,
            "Kritik Hasarı +15",
            "Kritik vuruşların ekstra hasar çarpanını +0.15 artırır."
        );

        Ekle(
            UpgradeType.Zirh,
            "Zırh +5",
            "Düşmanlardan aldığın hasarı %5 azaltır."
        );

        Ekle(
            UpgradeType.ToplamaMenzili,
            "Toplama Menzili +20",
            "Etraftaki XP kristallerini kendine çekme mesafesini %20 artırır."
        );

        Ekle(
            UpgradeType.Kacinma,
            "Kaçınma +3",
            "Gelen saldırıları tamamen savuşturma şansını %3 artırır."
        );

        Ekle(
            UpgradeType.Sure,
            "Etki Süresi +8",
            "Sahnedeki eşyaların ve aktif etkilerin kalma süresini %8 uzatır."
        );

        Ekle(
            UpgradeType.KanKazanimi,
            "Kan Kazanımı +10",
            "Düşmanlardan ve kaynaklardan topladığın kan miktarını %10 artırır."
        );

        Ekle(
            UpgradeType.OzelCan,
            "Son Nefes (+25 Can)",
            "Mevcut canını 25 puan yeniler."
        );

        Ekle(
            UpgradeType.OzelKan,
            "Kan Hediyesi (+30 Kan)",
            "Mağazada harcayabileceğin 30 kan kazandırır."
        );

        int indirimYuzde = Mathf.RoundToInt(
            tuccarinLutfuIndirimOrani * 100f
        );

        Ekle(
            UpgradeType.OzelIndirim,
            $"Tüccarın Lütfu (-%{indirimYuzde})",
            $"Mağazadaki bir sonraki alışveriş teklifine %{indirimYuzde} indirim sağlar."
        );
    }

    private void Ekle(
    UpgradeType tip,
    string ad,
    string aciklama
)
    {
        kartHavuzu.Add(new UpgradeCard
        {
            tip = tip,
            kartAdi = ad,
            aciklama = aciklama
        });
    }

    // ------------------------------------------------
    // EŞYA HASARI
    // ------------------------------------------------

    public float EsyaHasariHesapla(float temelHasar)
    {
        if (player == null)
            return temelHasar;

        return temelHasar *
            Mathf.Max(0.1f, player.esyaHasarCarpani);
    }

    // ------------------------------------------------
    // LEVEL UP
    // ------------------------------------------------

    public void MenuyuAcVeKartlariSec()
    {
        if (levelUpPanel == null)
        {
            Debug.LogWarning(
                "UpgradeManager: Level Up Panel referansı atanmamış.",
                this
            );

            return;
        }

        if (secimleriDalgaSonunaErtele)
        {
            bekleyenSeviyeSecimiSayisi++;
            return;
        }

        SecimPaneliniAcVeKartlariDoldur();
    }

    // ------------------------------------------------
    // DALGA SONU SEÇİMLERİ
    // ------------------------------------------------

    public bool DalgaSonundaBekleyenSecimleriGoster()
    {
        if (!secimleriDalgaSonunaErtele ||
            bekleyenSeviyeSecimiSayisi <= 0)
        {
            return false;
        }

        if (levelUpPanel == null)
        {
            Debug.LogWarning(
                "UpgradeManager: Bekleyen seviye seçimleri var ancak Level Up Panel atanmamış.",
                this
            );

            return false;
        }

        dalgaSonuSecimleriAktif = true;

        SecimPaneliniAcVeKartlariDoldur();

        return menuAcik;
    }

    // ------------------------------------------------
    // SEÇİM PANELİNİ AÇ
    // ------------------------------------------------

    private void SecimPaneliniAcVeKartlariDoldur()
    {
        if (menuAcik || levelUpPanel == null)
            return;

        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();

        if (player == null)
            return;

        BaslangicDegerleriniKaydet();

        if (kartHavuzu.Count == 0)
            VarsayilanKartlariDoldur();

        List<UpgradeCard> uygunlar = new();

        // Normal istatistik kartlarını kontrol et.
        for (int i = 0; i < kartHavuzu.Count; i++)
        {
            UpgradeCard kart = kartHavuzu[i];

            if (!NormalStatMi(kart.tip))
                continue;

            if (SeviyeAl(kart.tip) < maksimumStatSeviyesi)
                uygunlar.Add(kart);
        }

        // Üç normal kart çıkarılamıyorsa özel kartları ekle.
        if (uygunlar.Count < 3)
        {
            UpgradeCard ozelCan =
                KartBul(UpgradeType.OzelCan);

            UpgradeCard ozelKan =
                KartBul(UpgradeType.OzelKan);

            UpgradeCard ozelIndirim =
                KartBul(UpgradeType.OzelIndirim);

            if (ozelCan != null && !uygunlar.Contains(ozelCan))
                uygunlar.Add(ozelCan);

            if (ozelKan != null && !uygunlar.Contains(ozelKan))
                uygunlar.Add(ozelKan);

            if (ozelIndirim != null && !uygunlar.Contains(ozelIndirim))
                uygunlar.Add(ozelIndirim);
        }

        // Animasyon ve panel durumlarını sıfırla.
        menuAcik = true;

        secimAnimasyonuOynuyor = false;
        panelKapatmaAnimasyonuOynuyor = false;

        levelUpPanel.SetActive(true);

        if (levelUpCanvasGroup != null)
        {
            levelUpCanvasGroup.alpha = 1f;
            levelUpCanvasGroup.interactable = true;
            levelUpCanvasGroup.blocksRaycasts = true;
        }

        levelUpPanel.transform.SetAsLastSibling();

        Time.timeScale = 0f;

        // Üç kartı yeniden hazırla.
        for (int i = 0; i < 3; i++)
        {
            secenekler[i] = null;

            if (secimButonlari != null &&
                secimButonlari.Length > i &&
                secimButonlari[i] != null)
            {
                Button buton = secimButonlari[i];

                buton.interactable = false;

                UpgradeCardAnimation animasyon =
                    buton.GetComponent<UpgradeCardAnimation>();

                if (animasyon != null)
                    animasyon.ResetCard();
            }

            if (uygunlar.Count == 0)
            {
                if (kartBaslikTextleri != null &&
                    kartBaslikTextleri.Length > i &&
                    kartBaslikTextleri[i] != null)
                {
                    kartBaslikTextleri[i].text = "—";
                }

                if (kartAciklamaTextleri != null &&
                    kartAciklamaTextleri.Length > i &&
                    kartAciklamaTextleri[i] != null)
                {
                    kartAciklamaTextleri[i].text = "";
                }

                KartIkonunuTemizle(i);

                continue;
            }

            int index = Random.Range(0, uygunlar.Count);

            secenekler[i] = uygunlar[index];

            uygunlar.RemoveAt(index);

            string baslik = secenekler[i].kartAdi;

            if (NormalStatMi(secenekler[i].tip))
            {
                int sonrakiSeviye =
                    SeviyeAl(secenekler[i].tip) + 1;

                baslik =
                    $"{baslik} (Sv.{sonrakiSeviye}/{maksimumStatSeviyesi})";
            }

            if (kartBaslikTextleri != null &&
                kartBaslikTextleri.Length > i &&
                kartBaslikTextleri[i] != null)
            {
                kartBaslikTextleri[i].text = baslik;
            }

            if (kartAciklamaTextleri != null &&
                kartAciklamaTextleri.Length > i &&
                kartAciklamaTextleri[i] != null)
            {
                kartAciklamaTextleri[i].text =
                    secenekler[i].aciklama;
            }

            // Yeni: Kartın ikonunu da seçilen yükseltmeye göre güncelle.
            KartIkonunuGuncelle(i, secenekler[i].tip);

            if (secimButonlari != null &&
                secimButonlari.Length > i &&
                secimButonlari[i] != null)
            {
                secimButonlari[i].interactable = true;
            }
        }
    }

    // ------------------------------------------------
    // KART BUL
    // ------------------------------------------------

    private UpgradeCard KartBul(UpgradeType tip)
    {
        for (int i = 0; i < kartHavuzu.Count; i++)
        {
            if (kartHavuzu[i].tip == tip)
                return kartHavuzu[i];
        }

        return null;
    }

    // ------------------------------------------------
    // NORMAL STAT KONTROLÜ
    // ------------------------------------------------

    private bool NormalStatMi(UpgradeType tip)
    {
        return (int)tip <= (int)UpgradeType.CanCalma;
    }

    // ------------------------------------------------
    // STAT SEVİYESİ AL
    // ------------------------------------------------

    private int SeviyeAl(UpgradeType tip)
    {
        return tip switch
        {
            UpgradeType.Hasar => hasarSeviyesi,
            UpgradeType.MaksimumCan => maksimumCanSeviyesi,
            UpgradeType.CanYenileme => canYenilemeSeviyesi,
            UpgradeType.HareketHizi => hareketHiziSeviyesi,
            UpgradeType.BeklemeAzaltma => beklemeAzaltmaSeviyesi,
            UpgradeType.EtkiAlani => etkiAlaniSeviyesi,
            UpgradeType.KritikSans => kritikSansSeviyesi,
            UpgradeType.KritikHasari => kritikHasariSeviyesi,
            UpgradeType.Zirh => zirhSeviyesi,
            UpgradeType.ToplamaMenzili => toplamaMenziliSeviyesi,
            UpgradeType.Kacinma => kacinmaSeviyesi,
            UpgradeType.Sure => sureSeviyesi,
            UpgradeType.KanKazanimi => kanKazanimiSeviyesi,
            UpgradeType.CanCalma => canCalmaSeviyesi,

            _ => maksimumStatSeviyesi,
        };
    }

    // ------------------------------------------------
    // STAT SEVİYESİ ARTIR
    // ------------------------------------------------

    private void SeviyeArtir(UpgradeType tip)
    {
        switch (tip)
        {
            case UpgradeType.Hasar:
                hasarSeviyesi++;
                break;

            case UpgradeType.MaksimumCan:
                maksimumCanSeviyesi++;
                break;

            case UpgradeType.CanYenileme:
                canYenilemeSeviyesi++;
                break;

            case UpgradeType.HareketHizi:
                hareketHiziSeviyesi++;
                break;

            case UpgradeType.BeklemeAzaltma:
                beklemeAzaltmaSeviyesi++;
                break;

            case UpgradeType.EtkiAlani:
                etkiAlaniSeviyesi++;
                break;

            case UpgradeType.KritikSans:
                kritikSansSeviyesi++;
                break;

            case UpgradeType.KritikHasari:
                kritikHasariSeviyesi++;
                break;

            case UpgradeType.Zirh:
                zirhSeviyesi++;
                break;

            case UpgradeType.ToplamaMenzili:
                toplamaMenziliSeviyesi++;
                break;

            case UpgradeType.Kacinma:
                kacinmaSeviyesi++;
                break;

            case UpgradeType.Sure:
                sureSeviyesi++;
                break;

            case UpgradeType.KanKazanimi:
                kanKazanimiSeviyesi++;
                break;

            case UpgradeType.CanCalma:
                canCalmaSeviyesi++;
                break;
        }
    }

    // ------------------------------------------------
    // BUTON SEÇİMLERİ
    // ------------------------------------------------

    public void Buton1Secildi()
    {
        KartiUygula(secenekler[0], 0);
    }

    public void Buton2Secildi()
    {
        KartiUygula(secenekler[1], 1);
    }

    public void Buton3Secildi()
    {
        KartiUygula(secenekler[2], 2);
    }

    // ------------------------------------------------
    // KART SEÇİM ANİMASYONU
    // ------------------------------------------------

    private void KartiUygula(
        UpgradeCard kart,
        int secilenIndex
    )
    {
        if (!menuAcik ||
            kart == null ||
            player == null ||
            secimAnimasyonuOynuyor)
        {
            return;
        }

        secimAnimasyonuOynuyor = true;

        if (levelUpCanvasGroup != null)
        {
            levelUpCanvasGroup.interactable = false;
            levelUpCanvasGroup.blocksRaycasts = false;
        }

        for (int i = 0; i < 3; i++)
        {
            if (secimButonlari == null ||
                secimButonlari.Length <= i ||
                secimButonlari[i] == null)
            {
                continue;
            }

            secimButonlari[i].interactable = false;

            UpgradeCardAnimation animasyon =
                secimButonlari[i].GetComponent<UpgradeCardAnimation>();

            if (animasyon == null)
                continue;

            if (i == secilenIndex)
                animasyon.PlaySelected();
            else
                animasyon.PlayDimmed();
        }

        StartCoroutine(
            SecimAnimasyonuSonrasiUygula(kart)
        );
    }

    private IEnumerator SecimAnimasyonuSonrasiUygula(
        UpgradeCard kart
    )
    {
        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, secimAnimasyonuSuresi)
        );

        KartiUygulaVeDevamEt(kart);
    }

    // ------------------------------------------------
    // YÜKSELTMELERİ UYGULA
    // ------------------------------------------------

    private void KartiUygulaVeDevamEt(UpgradeCard kart)
    {
        if (kart == null || player == null)
            return;

        switch (kart.tip)
        {
            case UpgradeType.Hasar:

                player.mermiHasari *= 1.10f;
                player.meleeDamage *= 1.10f;
                player.esyaHasarCarpani += 0.10f;

                break;

            case UpgradeType.MaksimumCan:

                player.maxHealth += 15;
                player.Heal(15);

                break;

            case UpgradeType.CanYenileme:

                player.canYenilemeSaniyede += 0.5f;

                break;

            case UpgradeType.HareketHizi:

                player.moveSpeed = Mathf.Min(
                    player.maxMoveSpeed,
                    player.moveSpeed * 1.06f
                );

                break;

            case UpgradeType.BeklemeAzaltma:

                player.fireRate = Mathf.Max(
                    player.minFireRate,
                    player.fireRate * 0.95f
                );

                player.meleeCooldown = Mathf.Max(
                    player.minMeleeCooldown,
                    player.meleeCooldown * 0.95f
                );

                player.beklemeCarpani = Mathf.Max(
                    0.25f,
                    player.beklemeCarpani * 0.95f
                );

                player.esyaBeklemeCarpani = Mathf.Max(
                    0.5f,
                    player.esyaBeklemeCarpani - 0.05f
                );

                break;

            case UpgradeType.EtkiAlani:

                player.etkiAlaniCarpani *= 1.08f;

                break;

            case UpgradeType.KritikSans:

                player.kritikSans = Mathf.Min(
                    0.75f,
                    player.kritikSans + 0.03f
                );

                break;

            case UpgradeType.KritikHasari:

                player.kritikHasarCarpani += 0.15f;

                break;

            case UpgradeType.Zirh:

                player.zirh = Mathf.Min(
                    0.75f,
                    player.zirh + 0.05f
                );

                break;

            case UpgradeType.ToplamaMenzili:

                player.toplamaMenziliCarpani *= 1.20f;

                XpKristali[] kristaller =
                    FindObjectsByType<XpKristali>(
                        FindObjectsSortMode.None
                    );

                foreach (XpKristali kristal in kristaller)
                {
                    if (kristal != null)
                        kristal.cekimMesafesi *= 1.20f;
                }

                break;

            case UpgradeType.Kacinma:

                player.kacınmaSansı = Mathf.Min(
                    0.75f,
                    player.kacınmaSansı + 0.03f
                );

                break;

            case UpgradeType.Sure:

                player.sureCarpani *= 1.08f;

                break;

            case UpgradeType.KanKazanimi:

                player.kanCarpani *= 1.10f;

                if (BloodManager.Instance != null)
                {
                    BloodManager.Instance.bloodMultiplier =
                        player.kanCarpani;
                }

                break;

            case UpgradeType.CanCalma:

                player.canCalmaOrani = Mathf.Min(
                    0.5f,
                    player.canCalmaOrani + 0.02f
                );

                break;

            case UpgradeType.OzelCan:

                player.Heal(ozelCanMiktari);

                break;

            case UpgradeType.OzelKan:

                player.AddBlood(ozelKanMiktari);

                break;

            case UpgradeType.OzelIndirim:

                tuccarinLutfuAktif = true;

                break;
        }

        if (NormalStatMi(kart.tip))
            SeviyeArtir(kart.tip);

        player.UpdateHealthUI();

        DevamEt();
    }

    // ------------------------------------------------
    // BONUS HESAPLAMALARI
    // ------------------------------------------------

    public float GetHasarBonusuYuzde()
    {
        return (Mathf.Pow(1.10f, hasarSeviyesi) - 1f) * 100f;
    }

    public float GetMaksimumCanBonusu()
    {
        return player != null
            ? player.maxHealth - baslangicMaxHealth
            : maksimumCanSeviyesi * 15f;
    }

    public float GetCanYenilemeBonusu()
    {
        return player != null
            ? player.canYenilemeSaniyede - baslangicCanYenileme
            : canYenilemeSeviyesi * 0.5f;
    }

    public float GetHareketHiziBonusuYuzde()
    {
        if (player == null || baslangicMoveSpeed <= 0f)
            return 0f;

        return (
            player.moveSpeed / baslangicMoveSpeed - 1f
        ) * 100f;
    }

    public float GetBeklemeAzaltmaBonusuYuzde()
    {
        if (player == null || baslangicBeklemeCarpani <= 0f)
            return 0f;

        return (
            1f - player.beklemeCarpani /
            baslangicBeklemeCarpani
        ) * 100f;
    }

    public float GetEtkiAlaniBonusuYuzde()
    {
        if (player == null || baslangicEtkiAlani <= 0f)
            return 0f;

        return (
            player.etkiAlaniCarpani /
            baslangicEtkiAlani - 1f
        ) * 100f;
    }

    public float GetKritikSansBonusuYuzde()
    {
        return player != null
            ? (player.kritikSans - baslangicKritikSans) * 100f
            : kritikSansSeviyesi * 3f;
    }

    public float GetKritikHasariBonusuYuzde()
    {
        return player != null
            ? (
                player.kritikHasarCarpani -
                baslangicKritikHasari
            ) * 100f
            : kritikHasariSeviyesi * 15f;
    }

    public float GetZirhBonusuYuzde()
    {
        return player != null
            ? (player.zirh - baslangicZirh) * 100f
            : zirhSeviyesi * 5f;
    }

    public float GetToplamaMenziliBonusuYuzde()
    {
        if (player == null || baslangicToplamaMenzili <= 0f)
            return 0f;

        return (
            player.toplamaMenziliCarpani /
            baslangicToplamaMenzili - 1f
        ) * 100f;
    }

    public float GetKacinmaBonusuYuzde()
    {
        return player != null
            ? (player.kacınmaSansı - baslangicKacinma) * 100f
            : kacinmaSeviyesi * 3f;
    }

    public float GetSureBonusuYuzde()
    {
        if (player == null || baslangicSure <= 0f)
            return 0f;

        return (
            player.sureCarpani / baslangicSure - 1f
        ) * 100f;
    }

    public float GetKanKazanimiBonusuYuzde()
    {
        if (player == null || baslangicKanCarpani <= 0f)
            return 0f;

        return (
            player.kanCarpani / baslangicKanCarpani - 1f
        ) * 100f;
    }

    public float GetCanCalmaBonusuYuzde()
    {
        return player != null
            ? (player.canCalmaOrani - baslangicCanCalma) * 100f
            : canCalmaSeviyesi * 2f;
    }

    // ------------------------------------------------
    // PANEL KAPATMA VE SONRAKİ SEÇİM
    // ------------------------------------------------

    private void DevamEt()
    {
        if (panelKapatmaAnimasyonuOynuyor)
            return;

        StartCoroutine(PaneliKapatVeDevamEt());
    }

    private IEnumerator PaneliKapatVeDevamEt()
    {
        panelKapatmaAnimasyonuOynuyor = true;

        // Paneli yumuşakça soldur.
        if (levelUpCanvasGroup != null)
        {
            float baslangicAlpha = levelUpCanvasGroup.alpha;
            float sure = Mathf.Max(0f, panelKapanmaSuresi);

            if (sure > 0f)
            {
                float gecenSure = 0f;

                while (gecenSure < sure)
                {
                    gecenSure += Time.unscaledDeltaTime;

                    float t = Mathf.Clamp01(
                        gecenSure / sure
                    );

                    levelUpCanvasGroup.alpha = Mathf.Lerp(
                        baslangicAlpha,
                        0f,
                        t
                    );

                    yield return null;
                }
            }

            levelUpCanvasGroup.alpha = 0f;
        }

        if (levelUpPanel != null)
            levelUpPanel.SetActive(false);

        menuAcik = false;

        for (int i = 0; i < 3; i++)
            secenekler[i] = null;

        // Dalga sonunda biriken her seviye için
        // ayrı bir seçim sun.
        if (dalgaSonuSecimleriAktif)
        {
            bekleyenSeviyeSecimiSayisi = Mathf.Max(
                0,
                bekleyenSeviyeSecimiSayisi - 1
            );

            if (bekleyenSeviyeSecimiSayisi > 0)
            {
                if (sonrakiSecimBekleme > 0f)
                {
                    yield return new WaitForSecondsRealtime(
                        sonrakiSecimBekleme
                    );
                }

                panelKapatmaAnimasyonuOynuyor = false;

                SecimPaneliniAcVeKartlariDoldur();

                yield break;
            }

            dalgaSonuSecimleriAktif = false;

            panelKapatmaAnimasyonuOynuyor = false;

            WaveManager waveManager =
                FindFirstObjectByType<WaveManager>();

            if (waveManager != null)
            {
                waveManager.SeviyeSecimleriTamamlandi();
            }
            else
            {
                bool magazaAcik =
                    shopPanel != null &&
                    shopPanel.activeInHierarchy;

                Time.timeScale = magazaAcik ? 0f : 1f;
            }

            yield break;
        }

        panelKapatmaAnimasyonuOynuyor = false;

        bool normalMagazaAcik =
            shopPanel != null &&
            shopPanel.activeInHierarchy;

        if (!normalMagazaAcik)
            Time.timeScale = 1f;
    }
}