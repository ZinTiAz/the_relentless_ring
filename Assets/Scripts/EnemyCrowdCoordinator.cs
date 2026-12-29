using System.Collections.Generic;
using UnityEngine;

public class EnemyCrowdCoordinator : MonoBehaviour
{
    public static EnemyCrowdCoordinator Instance { get; private set; }

    [Header("Kalabalýk & Ayrýþma")]
    public float ayrilmaYaricapi = 1.05f;
    public float ayrilmaGucu = 2.6f;

    [Header("Dash Kotasý (Ekran Temizliði Ýçin)")]
    [Min(1)] public int maxEsZamanliDash = 2;

    private readonly List<Component> kayitliDusmanlar = new List<Component>();
    private readonly HashSet<DashEnemyAI> aktifDashleyenler = new HashSet<DashEnemyAI>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static EnemyCrowdCoordinator GetOrCreate()
    {
        if (Instance != null) return Instance;

        GameObject go = new GameObject("EnemyCrowdCoordinator");
        Instance = go.AddComponent<EnemyCrowdCoordinator>();
        return Instance;
    }

    public void Kaydet(Component dusman)
    {
        if (dusman != null && !kayitliDusmanlar.Contains(dusman))
            kayitliDusmanlar.Add(dusman);
    }

    public void Kaldir(Component dusman)
    {
        if (dusman == null) return;
        kayitliDusmanlar.Remove(dusman);
        if (dusman is DashEnemyAI dash)
            aktifDashleyenler.Remove(dash);
    }

    public bool DashIzniAl(DashEnemyAI dash)
    {
        if (dash == null) return false;
        if (aktifDashleyenler.Contains(dash)) return true;

        aktifDashleyenler.RemoveWhere(d => d == null || !d.gameObject.activeInHierarchy);
        if (aktifDashleyenler.Count >= maxEsZamanliDash)
            return false;

        aktifDashleyenler.Add(dash);
        return true;
    }

    public void DashIzniBirak(DashEnemyAI dash)
    {
        if (dash != null)
            aktifDashleyenler.Remove(dash);
    }

    public Vector2 AyrilmaVektoruHesapla(Component kendi, Vector2 pozisyon, float ozelYaricap = -1f, float ozelGuc = -1f)
    {
        float yaricap = ozelYaricap > 0f ? ozelYaricap : ayrilmaYaricapi;
        float guc = ozelGuc > 0f ? ozelGuc : ayrilmaGucu;
        float yaricapSqr = yaricap * yaricap;

        Vector2 toplamItme = Vector2.zero;
        int komsuSayisi = 0;

        for (int i = kayitliDusmanlar.Count - 1; i >= 0; i--)
        {
            Component diger = kayitliDusmanlar[i];
            if (diger == null || diger == kendi) continue;
            if (!diger.gameObject.activeInHierarchy) continue;

            Vector2 fark = pozisyon - (Vector2)diger.transform.position;
            float mesafeSqr = fark.sqrMagnitude;

            if (mesafeSqr > 0.0001f && mesafeSqr < yaricapSqr)
            {
                float mesafe = Mathf.Sqrt(mesafeSqr);
                float oran = 1f - (mesafe / yaricap);
                toplamItme += (fark / mesafe) * (oran * oran);
                komsuSayisi++;
            }
        }

        if (komsuSayisi > 0)
            toplamItme /= komsuSayisi;

        return toplamItme * guc;
    }
}