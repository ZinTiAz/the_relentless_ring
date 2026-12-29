
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshPro))]
public class FloatingText : MonoBehaviour
{
    [Header("Hareket & Süre")]
    public float yokOlmaSuresi = 0.85f;
    public float yukselmeHizi = 0.9f;
    public float yerCekimiYavastlatma = 2.4f;
    public float yataySavrulma = 0.55f;
    public float yataySonumleme = 4.5f;

    [Header("Birleþtirme")]
    public bool yakinSayilariBirlestir = true;
    public float birlestirmeYaricapi = 0.65f;
    public float birlestirmeSuresi = 0.16f;

    [Header("Görsel Vurgu")]
    public int buyukHasarEsigi = 30;
    public bool kritikUnlemEkle = true;
    public Color normalRenk = Color.white;
    public Color buyukHasarRengi = new Color(1f, 0.82f, 0.25f, 1f);
    public Color konturRengi = new Color(0.05f, 0.05f, 0.08f, 0.95f);

    [Range(0f, 0.6f)]
    public float konturKalinligi = 0.22f;

    public int sortingOrder = 50;

    private static readonly List<FloatingText> aktifYazilar =
        new List<FloatingText>();

    private TextMeshPro textMesh;

    private Color hedefRenk;
    private Vector3 temelScale;
    private Vector2 hareketHizi;

    private int toplamHasar;
    private bool kritikMi;
    private bool kurulduMu;

    private float gecenSure;
    private float dogumZamani;
    private float guncelScaleCarpani = 0.6f;

    void Awake()
    {
        textMesh = GetComponent<TextMeshPro>();

        temelScale = transform.localScale;

        if (temelScale.z == 0f)
            temelScale.z = 1f;

        if (textMesh != null)
        {
            MeshRenderer mr = textMesh.GetComponent<MeshRenderer>();

            if (mr != null)
                mr.sortingOrder = sortingOrder;

            textMesh.outlineColor = konturRengi;
            textMesh.outlineWidth = konturKalinligi;
        }
    }

    void OnEnable()
    {
        if (!SettingsManager.HasarSayilariAcik)
        {
            gameObject.SetActive(false);
            return;
        }

        if (!aktifYazilar.Contains(this))
            aktifYazilar.Add(this);
    }

    void OnDisable()
    {
        aktifYazilar.Remove(this);
    }

    void OnDestroy()
    {
        aktifYazilar.Remove(this);
    }

    public void Kurulum(int hasarMiktari)
    {
        int eklenecek = Mathf.Max(0, hasarMiktari);

        dogumZamani = Time.time;
        gecenSure = 0f;
        kurulduMu = true;

        if (yakinSayilariBirlestir)
        {
            FloatingText hedefYazi =
                YakindakiYaziyiBul(transform.position);

            if (hedefYazi != null)
            {
                hedefYazi.HasarEkleVeTazele(eklenecek);
                Destroy(gameObject);
                return;
            }
        }

        toplamHasar = eklenecek;
        kritikMi = toplamHasar >= buyukHasarEsigi;

        float yatayHiz =
            Random.Range(-yataySavrulma, yataySavrulma);

        hareketHizi = new Vector2(yatayHiz, yukselmeHizi);

        hedefRenk = kritikMi ? buyukHasarRengi : normalRenk;

        guncelScaleCarpani = kritikMi ? 0.75f : 0.6f;

        MetniGuncelle();
    }

    private FloatingText YakindakiYaziyiBul(Vector3 pozisyon)
    {
        for (int i = aktifYazilar.Count - 1; i >= 0; i--)
        {
            FloatingText diger = aktifYazilar[i];

            if (diger == null ||
                diger == this ||
                !diger.gameObject.activeInHierarchy ||
                !diger.kurulduMu)
            {
                continue;
            }

            if (Time.time - diger.dogumZamani <= birlestirmeSuresi &&
                Vector2.Distance(
                    diger.transform.position,
                    pozisyon
                ) <= birlestirmeYaricapi)
            {
                return diger;
            }
        }

        return null;
    }

    public void HasarEkleVeTazele(int ekHasar)
    {
        toplamHasar += Mathf.Max(0, ekHasar);

        kritikMi = toplamHasar >= buyukHasarEsigi;
        hedefRenk = kritikMi ? buyukHasarRengi : normalRenk;

        gecenSure = 0f;
        dogumZamani = Time.time;

        hareketHizi.y = Mathf.Max(
            hareketHizi.y,
            yukselmeHizi * 0.85f
        );

        guncelScaleCarpani = kritikMi ? 0.85f : 0.72f;

        MetniGuncelle();
    }

    private void MetniGuncelle()
    {
        if (textMesh == null)
            return;

        string yazi = toplamHasar.ToString();

        if (kritikMi && kritikUnlemEkle)
            yazi += "!";

        textMesh.text = yazi;
        textMesh.color = hedefRenk;
    }

    void Update()
    {
        if (!SettingsManager.HasarSayilariAcik)
        {
            Destroy(gameObject);
            return;
        }

        if (!kurulduMu)
            return;

        float dt = Time.deltaTime;

        gecenSure += dt;

        transform.position += (Vector3)(hareketHizi * dt);

        hareketHizi.x = Mathf.Lerp(
            hareketHizi.x,
            0f,
            yataySonumleme * dt
        );

        hareketHizi.y = Mathf.Lerp(
            hareketHizi.y,
            yukselmeHizi * 0.35f,
            yerCekimiYavastlatma * dt
        );

        float sure = Mathf.Max(0.05f, yokOlmaSuresi);
        float oran = Mathf.Clamp01(gecenSure / sure);

        float popOrani = Mathf.Clamp01(
            gecenSure / (sure * 0.18f)
        );

        float hedefScale = Mathf.Lerp(
            0.65f,
            1f,
            1f - Mathf.Pow(1f - popOrani, 2f)
        ) * guncelScaleCarpani;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            temelScale * hedefScale,
            14f * dt
        );

        if (textMesh != null)
        {
            Color renk = hedefRenk;
            renk.a = Mathf.Lerp(hedefRenk.a, 0f, oran);
            textMesh.color = renk;
        }

        if (gecenSure >= sure)
            Destroy(gameObject);
    }
}
