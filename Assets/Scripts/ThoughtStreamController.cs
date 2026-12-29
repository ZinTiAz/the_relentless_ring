using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class ThoughtStreamController : MonoBehaviour
{
    [Header("Düþünce Katmanlarý")]
    [SerializeField]
    private RectTransform[] thoughtColumns =
        new RectTransform[4];

    [Header("Ýlk 3 Saniye - Düþünce Seli")]
    [SerializeField] private float ilkDalgaSuresi = 3f;

    [SerializeField] private float hizliMinAralik = 0.10f;
    [SerializeField] private float hizliMaxAralik = 0.18f;

    [SerializeField] private float hizliMinHiz = 380f;
    [SerializeField] private float hizliMaxHiz = 620f;

    [SerializeField, Range(1, 5)]
    private int ilkBaslangicYazisi = 3;

    [Header("Normal Akýþ")]
    [SerializeField] private float normalMinAralik = 0.45f;
    [SerializeField] private float normalMaxAralik = 0.80f;

    [SerializeField] private float normalMinHiz = 100f;
    [SerializeField] private float normalMaxHiz = 170f;

    [Header("Yazý Görünümü")]
    [SerializeField] private TMP_FontAsset fontAsset;

    [SerializeField] private float minimumFontBoyutu = 17f;
    [SerializeField] private float maksimumFontBoyutu = 23f;

    [SerializeField] private float minimumOpaklik = 0.14f;
    [SerializeField] private float maksimumOpaklik = 0.30f;

    [SerializeField] private float yaziYuksekligi = 58f;
    [SerializeField] private float yatayBosluk = 16f;

    [SerializeField] private float maksimumIlkAci = 3f;

    [Header("Tabanda Birikme")]
    [SerializeField] private float tabanYiginYuksekligi = 180f;

    [SerializeField] private int maksimumYiginYazisi = 24;

    [SerializeField] private float maksimumYiginAcisi = 10f;

    [SerializeField] private float yiginOpaklikCarpani = 0.72f;

    [SerializeField] private float yereOturmaHizi = 550f;

    [Header("Solma")]
    [SerializeField] private float solmaMesafesi = 80f;

    [Header("Yazý Bozulmasý")]
    [SerializeField] private bool hafifBozulma = true;

    [SerializeField] private float bozulmaSikligi = 1.2f;

    [SerializeField] private float maksimumBozulmaOfseti = 5f;

    [Header("Dijital Parazitler")]
    [SerializeField] private bool parazitEfektleri = true;

    [SerializeField] private float minimumParazitAraligi = 0.45f;

    [SerializeField] private float maksimumParazitAraligi = 1.2f;

    [SerializeField] private int maksimumParazitSayisi = 5;

    [SerializeField] private float parazitOmru = 0.14f;

    [Header("Performans")]
    [SerializeField] private int maksimumEsZamanliDusenYazi = 72;

    private class ThoughtLine
    {
        public RectTransform rect;
        public TextMeshProUGUI text;
        public RectTransform column;

        public int columnIndex;

        public float hiz;
        public float opaklik;
        public float baslangicX;

        public float bozulmaSayaci;
        public float bozulmaOfseti;

        public bool bozulabilir;
        public bool tabanaYerlesti;
        public bool yereOturuyor;
        public bool bozukMetinAktif;

        public string orijinalMetin;

        public Vector2 hedefPozisyon;
        public float hedefRotasyon;

        public Color temelRenk;
    }

    private class GlitchBar
    {
        public RectTransform rect;
        public Image image;

        public float kalanSure;
        public float toplamSure;

        public float hiz;
        public float baslangicOpaklik;
    }

    private readonly List<ThoughtLine> aktifYazilar = new();
    private readonly List<GlitchBar> parazitCizgileri = new();

    private List<ThoughtLine>[] tabanYiginlari;

    private float[] yeniYaziZamanlari;

    private float gecenSure;
    private float parazitSayaci;

    private int aktifDusenYaziSayisi;

    private string sonDusunce;

    // ------------------------------------------------
    // DÜÞÜNCE HAVUZU
    // ------------------------------------------------

    private static readonly string[] dusunceler =
    {
        // Yorgunluk
        "Yine mi...",
        "Çok yoruldum.",
        "Biraz sessizlik...",
        "Artýk hissetmiyorum.",
        "Durmak istiyorum.",
        "Bir dakika daha.",
        "Nefes almayý unutmuþum.",
        "Her þey birbirine benziyor.",
        "Gözlerimi kapatsam...",
        "Ne zaman bitecek?",
        "Buna alýþýyor muyum?",
        "Eskiden daha kolaydý.",
        "Kendimi bile taþýyamýyorum.",
        "Yorulmak için bile çok geç.",

        // Umutsuzluk
        "Ne fark eder ki?",
        "Zaten ne deðiþecek?",
        "Bunun bir anlamý var mý?",
        "Belki de yok.",
        "Boþ ver.",
        "Artýk þaþýrmýyorum.",
        "Her þey tekrar ediyor.",
        "Sonu ayný olacak.",
        "Neden hâlâ uðraþýyorum?",
        "Umut etmek yorucu.",
        "Korkmam mý gerekiyor?",
        "Korkmuyorum.",
        "Sadece devam et.",
        "Belki de alýþtým.",
        "Umurumda deðil...",
        "Ya da atlatamayýz.",
        "Fark etmez.",

        // Hayatta kalma
        "Henüz deðil.",
        "Daha ölmedim.",
        "Ayaða kalk.",
        "Hareket et.",
        "Sakýn durma.",
        "Bir yol bul.",
        "Biraz daha dayan.",
        "Önce hayatta kal.",
        "Arkana bakma.",
        "Dikkatini kaybetme.",
        "Hâlâ bir þans var.",
        "Daha dikkatli olmalýyým.",
        "Bir sonraki darbeyi atlat.",
        "Sadece bir dalga daha.",
        "Buradan çýkmalýyým.",
        "Henüz pes etmedim.",

        // Maðara ve yalnýzlýk
        "Burada ne kadar zamandýr varým?",
        "Dýþarýsý nasýldý?",
        "Gökyüzünü hatýrlýyor muyum?",
        "Burada hiç güneþ doðmuyor.",
        "Duvarlar bile susmuyor.",
        "Ayak seslerim...",
        "Benden baþka kimse yok.",
        "Birileri beni duyuyor mu?",
        "Bu karanlýk hiç bitmeyecek mi?",
        "Nereye düþmüþtüm ben?",
        "Burasý gerçek mi?",
        "Çýkýþ nerede?",
        "Duvarlar gittikçe yaklaþýyor.",
        "Keþke dýþarýda olsaydým.",
        "Buraya ait deðilim.",
        "Ama baþka gidecek yerim de yok.",

        // Yüzük ve kan
        "Yine o yüzük...",
        "Beni neden seçti?",
        "Bu þey büyüyor.",
        "Kaný hissedebiliyorum.",
        "Ne istiyor benden?",
        "Her seferinde biraz daha güçlü.",
        "Bedeli ne olacak?",
        "Elimden çýkmýyor.",
        "Beni býrakmayacak.",
        "Bu yüzük benim deðil.",
        "Kan nereye gidiyor?",
        "Daha fazlasýný istiyor.",
        "Sanki beni dinliyor.",
        "Bazen hareket ettiðini hissediyorum.",
        "Ona güvenmeli miyim?",
        "Güçleniyorum ama...",
        "Bunun karþýlýðýnda ne kaybediyorum?",
        "Yüzük hiç yorulmuyor.",

        // Mücadele
        "Yine geliyorlar.",
        "Kaç tane kaldý?",
        "Bitmek bilmiyorlar.",
        "Hepsi ayný görünüyor.",
        "Arkadan!",
        "Bir anlýk dikkatsizlik yeter.",
        "Neden beni býrakmýyorlar?",
        "Biraz daha güçlü olmalýyým.",
        "Geri çekil.",
        "Þimdi deðil.",
        "Bir tane daha...",
        "Sessiz olun.",
        "Bitirin artýk.",

        // Kendini sorgulama
        "Ben kimdim?",
        "Öncesinde ne yapýyordum?",
        "Buraya nasýl geldim?",
        "Bir þeyleri unutuyorum.",
        "Eski hayatým...",
        "Gerçekten yaþamýþ mýydým?",
        "Beni bekleyen biri var mý?",
        "Adýmý bile unutursam?",
        "Kendime yabancýlaþýyorum.",
        "Deðiþen ben miyim?",
        "Yoksa hep böyle miydim?",
        "Bunu ben mi seçtim?",
        "Neden hatýrlayamýyorum?",
        "Hâlâ ben miyim?",

        // Yükseltme seçimi
        "Hangisi beni biraz daha ayakta tutar?",
        "Bir þeylerin deðiþmesi gerekiyor.",
        "Daha güçlü olmak zorundayým.",
        "Bu yeterli olacak mý?",
        "Doðru seçim mi?",
        "Birini seç. Fazla düþünme.",
        "Her þeyin bir bedeli var.",
        "Biraz daha dayanabilirim.",
        "Buna ihtiyacým var.",
        "Belki bu kez iþe yarar.",
        "Daha hýzlý olmalýyým.",
        "Bir darbe daha kaldýrabilmeliyim.",
        "Kaçmak için güce ihtiyacým var.",
        "Ne kadar güç yeterli?",
        "Hiçbiri yeterli görünmüyor.",
        "Seçmek zorundayým.",
        "Daha iyi bir seçenek yok mu?",

        // Kýsa düþünceler
        "...yine.",
        "Neden?",
        "Sessizlik.",
        "Çok karanlýk.",
        "Bir ses duydum.",
        "Yaklaþýyorlar.",
        "Hayýr.",
        "Yeter.",
        "Biraz daha.",
        "Unuttum.",
        "Boþluk.",
        "Nefes...",
        "Kan.",
        "Yüzük.",
        "Tekrar.",
        "Hâlâ buradayým.",
        "Ne zaman?",
        "Keþke...",
        "Devam et."
    };

    // ------------------------------------------------
    // RENK PALETÝ
    // ------------------------------------------------

    private static readonly Color[] renkPaleti =
    {
        new Color32(195, 75, 101, 255),
        new Color32(156, 54, 78, 255),
        new Color32(210, 112, 133, 255),
        new Color32(118, 55, 75, 255),
        new Color32(190, 132, 146, 255),
        new Color32(139, 77, 96, 255),
        new Color32(103, 44, 65, 255),
        new Color32(215, 177, 181, 255)
    };

    // ------------------------------------------------
    // AWAKE
    // ------------------------------------------------

    private void Awake()
    {
        if (GetComponent<RectMask2D>() == null)
            gameObject.AddComponent<RectMask2D>();
    }

    // ------------------------------------------------
    // PANEL AÇILDIÐINDA
    // ------------------------------------------------

    private void OnEnable()
    {
        gecenSure = 0f;
        aktifDusenYaziSayisi = 0;
        sonDusunce = null;

        aktifYazilar.Clear();
        parazitCizgileri.Clear();

        Canvas.ForceUpdateCanvases();

        SutunlariHazirla();

        Canvas.ForceUpdateCanvases();

        if (thoughtColumns == null || thoughtColumns.Length == 0)
            return;

        yeniYaziZamanlari = new float[thoughtColumns.Length];

        tabanYiginlari = new List<ThoughtLine>[thoughtColumns.Length];

        parazitSayaci = Random.Range(0.15f, 0.35f);

        for (int i = 0; i < thoughtColumns.Length; i++)
        {
            tabanYiginlari[i] = new List<ThoughtLine>();

            if (thoughtColumns[i] == null)
                continue;

            // Ýlk üç yazý yukarýdan gelecek þekilde hazýrlanýr.
            for (int j = 0; j < ilkBaslangicYazisi; j++)
            {
                float baslangicY = 35f +
                    j * Random.Range(100f, 190f);

                YeniDusunceOlustur(i, baslangicY, true);
            }

            yeniYaziZamanlari[i] = Random.Range(0.02f, 0.12f);
        }
    }

    // ------------------------------------------------
    // DÖRT KATMANI EKRANA YAY
    // ------------------------------------------------

    private void SutunlariHazirla()
    {
        if (thoughtColumns == null)
            return;

        for (int i = 0; i < thoughtColumns.Length; i++)
        {
            if (thoughtColumns[i] == null)
            {
                Transform bulunan = transform.Find(
                    $"ThoughtColumn_{i + 1}"
                );

                if (bulunan != null)
                {
                    thoughtColumns[i] =
                        bulunan.GetComponent<RectTransform>();
                }
            }

            RectTransform katman = thoughtColumns[i];

            if (katman == null)
                continue;

            // Her katman artýk ekranýn tamamýný kaplar.
            // Dört ayrý dikey sütun görüntüsü oluþmaz.
            katman.anchorMin = Vector2.zero;
            katman.anchorMax = Vector2.one;

            katman.offsetMin = Vector2.zero;
            katman.offsetMax = Vector2.zero;

            katman.pivot = new Vector2(0.5f, 0.5f);

            katman.anchoredPosition = Vector2.zero;
            katman.localScale = Vector3.one;
            katman.localRotation = Quaternion.identity;
        }
    }

    // ------------------------------------------------
    // UPDATE
    // ------------------------------------------------

    private void Update()
    {
        float delta = Time.unscaledDeltaTime;

        if (thoughtColumns == null ||
            yeniYaziZamanlari == null)
        {
            return;
        }

        gecenSure += delta;

        bool hizliAkis = gecenSure < ilkDalgaSuresi;

        for (int i = 0; i < thoughtColumns.Length; i++)
        {
            if (thoughtColumns[i] == null ||
                !thoughtColumns[i].gameObject.activeInHierarchy)
            {
                continue;
            }

            yeniYaziZamanlari[i] -= delta;

            if (yeniYaziZamanlari[i] <= 0f)
            {
                if (aktifDusenYaziSayisi < maksimumEsZamanliDusenYazi)
                {
                    YeniDusunceOlustur(i, null, hizliAkis);
                }

                yeniYaziZamanlari[i] = hizliAkis
                    ? Random.Range(hizliMinAralik, hizliMaxAralik)
                    : Random.Range(normalMinAralik, normalMaxAralik);
            }
        }

        YazilariHareketEttir(delta);
        ParazitleriGuncelle(delta);
    }

    // ------------------------------------------------
    // YENÝ DÜÞÜNCE OLUÞTUR
    // ------------------------------------------------

    private void YeniDusunceOlustur(
        int katmanIndex,
        float? baslangicY = null,
        bool hizliAkis = false
    )
    {
        if (thoughtColumns == null ||
            katmanIndex < 0 ||
            katmanIndex >= thoughtColumns.Length)
        {
            return;
        }

        if (aktifDusenYaziSayisi >= maksimumEsZamanliDusenYazi)
            return;

        RectTransform katman = thoughtColumns[katmanIndex];

        if (katman == null)
            return;

        float ekranGenisligi = katman.rect.width;

        if (ekranGenisligi <= 0f)
            ekranGenisligi = Screen.width;

        string dusunce = RastgeleDusunceAl();
        string onEk = OnEkOlustur();

        if (Random.value < 0.15f && dusunce.Length > 12)
        {
            int uzunluk = Random.Range(8, dusunce.Length);
            dusunce = dusunce.Substring(0, uzunluk) + "...";
        }

        GameObject obje = new GameObject(
            "ThoughtLine",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        obje.transform.SetParent(katman, false);

        RectTransform rect = obje.GetComponent<RectTransform>();

        // Yazý tüm ekran geniþliðinde serbest konumlanýr.
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);

        // Her yazýnýn geniþliði farklý.
        float minGenislik = Mathf.Min(
            160f,
            ekranGenisligi * 0.30f
        );

        float maxGenislik = Mathf.Max(
            minGenislik,
            ekranGenisligi * 0.72f
        );

        float yaziGenisligi = Random.Range(
            minGenislik,
            maxGenislik
        );

        // Ekranýn saðýndan ve solundan taþmayý engelle.
        yaziGenisligi = Mathf.Min(
            yaziGenisligi,
            Mathf.Max(80f, ekranGenisligi - yatayBosluk * 2f)
        );

        rect.sizeDelta = new Vector2(
            yaziGenisligi,
            yaziYuksekligi
        );

        float maxX = Mathf.Max(
            0f,
            ekranGenisligi * 0.5f -
            yaziGenisligi * 0.5f -
            yatayBosluk
        );

        float x = Random.Range(-maxX, maxX);

        float y = baslangicY.HasValue
            ? baslangicY.Value
            : Random.Range(20f, 100f);

        rect.anchoredPosition = new Vector2(x, y);

        float ilkAci = Random.Range(
            -maksimumIlkAci,
            maksimumIlkAci
        );

        rect.localRotation = Quaternion.Euler(
            0f,
            0f,
            ilkAci
        );

        TextMeshProUGUI text =
            obje.GetComponent<TextMeshProUGUI>();

        if (fontAsset != null)
            text.font = fontAsset;

        text.text = onEk + dusunce;

        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;

        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;
        text.richText = false;
        text.margin = Vector4.zero;

        text.fontSize = Random.Range(
            minimumFontBoyutu,
            maksimumFontBoyutu
        );

        float stilSans = Random.value;

        if (stilSans < 0.18f)
            text.fontStyle = FontStyles.Italic;
        else if (stilSans < 0.25f)
            text.fontStyle = FontStyles.Bold;
        else
            text.fontStyle = FontStyles.Normal;

        // Metnin gerçek yüksekliðini hesapla.
        text.ForceMeshUpdate();

        Vector2 tercihEdilenBoyut = text.GetPreferredValues(
            text.text,
            yaziGenisligi,
            0f
        );

        float gercekYukseklik = Mathf.Clamp(
            tercihEdilenBoyut.y + 8f,
            yaziYuksekligi,
            yaziYuksekligi * 2.5f
        );

        rect.sizeDelta = new Vector2(
            yaziGenisligi,
            gercekYukseklik
        );

        Color renk = renkPaleti[
            Random.Range(0, renkPaleti.Length)
        ];

        float opaklik = Random.Range(
            minimumOpaklik,
            maksimumOpaklik
        );

        renk.a = opaklik;

        text.color = renk;

        ThoughtLine line = new ThoughtLine();

        line.rect = rect;
        line.text = text;
        line.column = katman;

        line.columnIndex = katmanIndex;

        line.opaklik = opaklik;
        line.baslangicX = x;

        line.hiz = hizliAkis
            ? Random.Range(hizliMinHiz, hizliMaxHiz)
            : Random.Range(normalMinHiz, normalMaxHiz);

        line.bozulabilir =
            hafifBozulma && Random.value < 0.45f;

        line.orijinalMetin = text.text;
        line.temelRenk = renk;

        aktifYazilar.Add(line);
        aktifDusenYaziSayisi++;
    }

    // ------------------------------------------------
    // RASTGELE DÜÞÜNCE
    // ------------------------------------------------

    private string RastgeleDusunceAl()
    {
        int index = Random.Range(0, dusunceler.Length);

        string secilen = dusunceler[index];

        int deneme = 0;

        while (secilen == sonDusunce && deneme < 10)
        {
            index = Random.Range(0, dusunceler.Length);
            secilen = dusunceler[index];

            deneme++;
        }

        sonDusunce = secilen;

        return secilen;
    }

    // ------------------------------------------------
    // TERMÝNAL ÖNEKLERÝ
    // ------------------------------------------------

    private string OnEkOlustur()
    {
        string[] onEkler =
        {
            "> ",
            "// ",
            "... ",
            "[MEM] ",
            "[LOST] ",
            "0x ",
            "ERR_",
            "NULL ",
            ">> ",
            "[??] ",
            "0101 ",
            ">>_ "
        };

        return onEkler[
            Random.Range(0, onEkler.Length)
        ];
    }

    // ------------------------------------------------
    // BOZUK METÝN
    // ------------------------------------------------

    private string BozukMetinOlustur(string metin)
    {
        if (string.IsNullOrEmpty(metin) || metin.Length < 3)
            return metin;

        char[] karakterler = metin.ToCharArray();

        char[] bozukKarakterler =
        {
            '#', '/', '?', '0', '1', '_', '*'
        };

        int index = Random.Range(0, karakterler.Length);

        if (karakterler[index] != ' ')
        {
            karakterler[index] = bozukKarakterler[
                Random.Range(0, bozukKarakterler.Length)
            ];
        }

        return new string(karakterler);
    }

    // ------------------------------------------------
    // YAZILARI HAREKET ETTÝR
    // ------------------------------------------------

    private void YazilariHareketEttir(float delta)
    {
        for (int i = aktifYazilar.Count - 1; i >= 0; i--)
        {
            ThoughtLine line = aktifYazilar[i];

            if (line.rect == null ||
                line.text == null ||
                line.column == null)
            {
                if (aktifDusenYaziSayisi > 0 &&
                    !line.tabanaYerlesti)
                {
                    aktifDusenYaziSayisi--;
                }

                aktifYazilar.RemoveAt(i);
                continue;
            }

            if (line.tabanaYerlesti)
                continue;

            Vector2 pozisyon = line.rect.anchoredPosition;

            // Bozulma süresi.
            if (line.bozulabilir)
            {
                line.bozulmaSayaci -= delta;

                if (line.bozulmaSayaci <= 0f)
                {
                    if (line.bozukMetinAktif)
                    {
                        line.text.text = line.orijinalMetin;
                        line.text.ForceMeshUpdate();

                        line.bozukMetinAktif = false;
                    }

                    if (Random.value < delta * bozulmaSikligi)
                    {
                        line.bozulmaSayaci =
                            Random.Range(0.04f, 0.12f);

                        if (Random.value < 0.30f)
                        {
                            line.text.text =
                                BozukMetinOlustur(line.orijinalMetin);

                            line.text.ForceMeshUpdate();

                            line.bozukMetinAktif = true;
                        }

                        line.bozulmaOfseti = Random.Range(
                            -maksimumBozulmaOfseti,
                            maksimumBozulmaOfseti
                        );
                    }
                    else
                    {
                        line.bozulmaOfseti = 0f;
                    }
                }
            }

            // Aþaðý doðru düþ.
            pozisyon.y -= line.hiz * delta;

            float sutunYuksekligi = line.column.rect.height;
            float yaziYuksekligiGercek = line.rect.rect.height;

            // Yazý taban bölgesine ulaþtý mý?
            float tabanEsigi =
                -sutunYuksekligi +
                tabanYiginYuksekligi +
                yaziYuksekligiGercek;

            if (!line.yereOturuyor &&
                pozisyon.y <= tabanEsigi)
            {
                line.yereOturuyor = true;

                float ekranGenisligi = line.column.rect.width;

                float maxX = Mathf.Max(
                    0f,
                    ekranGenisligi * 0.5f -
                    line.rect.rect.width * 0.5f -
                    yatayBosluk
                );

                float hedefX = Random.Range(-maxX, maxX);

                float yiginOfseti = Random.Range(
                    8f,
                    tabanYiginYuksekligi
                );

                float hedefY =
                    -sutunYuksekligi +
                    yiginOfseti +
                    yaziYuksekligiGercek;

                // Bazý yazýlar birbirinin üzerine binecek.
                if (Random.value < 0.45f)
                {
                    hedefY += Random.Range(-18f, 18f);
                }

                line.hedefPozisyon = new Vector2(
                    hedefX,
                    hedefY
                );

                line.hedefRotasyon = Random.Range(
                    -maksimumYiginAcisi,
                    maksimumYiginAcisi
                );

                if (Random.value < 0.20f)
                {
                    line.hedefRotasyon *= 1.7f;
                }
            }

            if (line.yereOturuyor)
            {
                line.rect.anchoredPosition = Vector2.MoveTowards(
                    line.rect.anchoredPosition,
                    line.hedefPozisyon,
                    yereOturmaHizi * delta
                );

                Quaternion hedefRotasyon = Quaternion.Euler(
                    0f,
                    0f,
                    line.hedefRotasyon
                );

                line.rect.localRotation = Quaternion.RotateTowards(
                    line.rect.localRotation,
                    hedefRotasyon,
                    180f * delta
                );

                float pozisyonFarki = Vector2.Distance(
                    line.rect.anchoredPosition,
                    line.hedefPozisyon
                );

                float aciFarki = Quaternion.Angle(
                    line.rect.localRotation,
                    hedefRotasyon
                );

                if (pozisyonFarki < 2f && aciFarki < 1f)
                {
                    line.rect.anchoredPosition = line.hedefPozisyon;
                    line.rect.localRotation = hedefRotasyon;

                    SatiriTabanaYerleþtir(line);
                }
            }
            else
            {
                line.rect.anchoredPosition = new Vector2(
                    line.baslangicX + line.bozulmaOfseti,
                    pozisyon.y
                );

                // Üstten girerken kademeli görünme.
                float fadeIn = Mathf.Clamp01(
                    1f - Mathf.Max(0f, pozisyon.y) / solmaMesafesi
                );

                Color renk = line.temelRenk;
                renk.a = line.opaklik * fadeIn;

                if (line.bozulmaSayaci > 0f)
                    renk.a *= 0.65f;

                line.text.color = renk;
            }
        }
    }

    // ------------------------------------------------
    // TABANA YERLEÞTÝR
    // ------------------------------------------------

    private void SatiriTabanaYerleþtir(ThoughtLine line)
    {
        if (line.tabanaYerlesti)
            return;

        line.tabanaYerlesti = true;
        line.yereOturuyor = false;

        aktifDusenYaziSayisi = Mathf.Max(
            0,
            aktifDusenYaziSayisi - 1
        );

        if (line.bozukMetinAktif)
        {
            line.text.text = line.orijinalMetin;
            line.text.ForceMeshUpdate();

            line.bozukMetinAktif = false;
        }

        Color renk = line.temelRenk;
        renk.a *= yiginOpaklikCarpani;

        line.text.color = renk;

        List<ThoughtLine> yigin =
            tabanYiginlari[line.columnIndex];

        yigin.Add(line);

        // Her katmanda belirli sayýda birikmiþ yazý tutulur.
        while (yigin.Count > maksimumYiginYazisi)
        {
            ThoughtLine eski = yigin[0];

            yigin.RemoveAt(0);
            aktifYazilar.Remove(eski);

            if (eski.rect != null)
                Destroy(eski.rect.gameObject);
        }
    }

    // ------------------------------------------------
    // DÝJÝTAL PARAZÝT OLUÞTUR
    // ------------------------------------------------

    private void YeniParazitOlustur()
    {
        if (!parazitEfektleri)
            return;

        if (parazitCizgileri.Count >= maksimumParazitSayisi)
            return;

        RectTransform anaRect = GetComponent<RectTransform>();

        if (anaRect == null)
            return;

        GameObject obje = new GameObject(
            "SignalGlitch",
            typeof(RectTransform),
            typeof(Image)
        );

        obje.transform.SetParent(transform, false);

        RectTransform rect = obje.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.sizeDelta = new Vector2(
            Random.Range(60f, 300f),
            Random.Range(1.5f, 4f)
        );

        rect.anchoredPosition = new Vector2(
            Random.Range(
                -anaRect.rect.width * 0.45f,
                anaRect.rect.width * 0.45f
            ),
            Random.Range(
                -anaRect.rect.height * 0.45f,
                anaRect.rect.height * 0.45f
            )
        );

        // Dijital parazitler yazýlarýn gerisinde kalsýn.
        rect.SetAsFirstSibling();

        Image image = obje.GetComponent<Image>();

        Color parazitRengi = Random.value < 0.5f
            ? new Color32(190, 42, 74, 255)
            : new Color32(220, 105, 125, 255);

        float opaklik = Random.Range(0.10f, 0.24f);
        parazitRengi.a = opaklik;

        image.color = parazitRengi;
        image.raycastTarget = false;

        GlitchBar bar = new GlitchBar();

        bar.rect = rect;
        bar.image = image;

        bar.toplamSure = parazitOmru;
        bar.kalanSure = parazitOmru;

        bar.hiz = Random.Range(-350f, 350f);
        bar.baslangicOpaklik = opaklik;

        parazitCizgileri.Add(bar);
    }

    // ------------------------------------------------
    // PARAZÝTLERÝ GÜNCELLE
    // ------------------------------------------------

    private void ParazitleriGuncelle(float delta)
    {
        if (!parazitEfektleri)
            return;

        parazitSayaci -= delta;

        if (parazitSayaci <= 0f)
        {
            if (Random.value < 0.75f)
                YeniParazitOlustur();

            parazitSayaci = Random.Range(
                minimumParazitAraligi,
                maksimumParazitAraligi
            );
        }

        for (int i = parazitCizgileri.Count - 1; i >= 0; i--)
        {
            GlitchBar bar = parazitCizgileri[i];

            if (bar.rect == null || bar.image == null)
            {
                parazitCizgileri.RemoveAt(i);
                continue;
            }

            bar.kalanSure -= delta;

            Vector2 pozisyon = bar.rect.anchoredPosition;
            pozisyon.x += bar.hiz * delta;

            bar.rect.anchoredPosition = pozisyon;

            float alpha = Mathf.Clamp01(
                bar.kalanSure / bar.toplamSure
            );

            Color renk = bar.image.color;
            renk.a = bar.baslangicOpaklik * alpha;

            bar.image.color = renk;

            if (bar.kalanSure <= 0f)
            {
                Destroy(bar.rect.gameObject);
                parazitCizgileri.RemoveAt(i);
            }
        }
    }

    // ------------------------------------------------
    // PANEL KAPANINCA TEMÝZLE
    // ------------------------------------------------

    private void OnDisable()
    {
        for (int i = 0; i < aktifYazilar.Count; i++)
        {
            if (aktifYazilar[i].rect != null)
                Destroy(aktifYazilar[i].rect.gameObject);
        }

        aktifYazilar.Clear();

        for (int i = 0; i < parazitCizgileri.Count; i++)
        {
            if (parazitCizgileri[i].rect != null)
                Destroy(parazitCizgileri[i].rect.gameObject);
        }

        parazitCizgileri.Clear();

        if (tabanYiginlari != null)
        {
            for (int i = 0; i < tabanYiginlari.Length; i++)
            {
                tabanYiginlari[i]?.Clear();
            }
        }

        yeniYaziZamanlari = null;
        tabanYiginlari = null;

        aktifDusenYaziSayisi = 0;
        gecenSure = 0f;
    }
}