
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SurvivorGuilt : MonoBehaviour
{
    private LineRenderer lr;
    private Material mat;

    private readonly Color golgeSiyahGri = new Color(0.24f, 0.20f, 0.22f, 1f);
    private readonly Color kanKizili = new Color(0.82f, 0.12f, 0.16f, 1f);
    private readonly Color yilanBasiKoz = new Color(1.0f, 0.28f, 0.18f, 1f);
    private readonly Color lanetIsaretRengi = new Color(1.0f, 0.62f, 0.62f, 1f);

    private readonly Dictionary<SpriteRenderer, Color> eskiRenkler =
        new Dictionary<SpriteRenderer, Color>();

    private bool temizlendi;

    public void Kurulum(Material zincirMateryali)
    {
        if (lr != null)
            return;

        lr = gameObject.AddComponent<LineRenderer>();

        lr.startWidth = 0.90f;
        lr.endWidth = 0.65f;
        lr.numCornerVertices = 4;
        lr.numCapVertices = 3;
        lr.useWorldSpace = true;
        lr.positionCount = 0;
        lr.sortingOrder = 13;

        if (zincirMateryali != null)
        {
            mat = new Material(zincirMateryali);
            lr.material = mat;
            lr.textureMode = LineTextureMode.Tile;
        }
        else
        {
            Shader s = Shader.Find("Sprites/Default");

            if (s != null)
            {
                mat = new Material(s);
                lr.material = mat;
            }
        }

        lr.startColor = golgeSiyahGri;
        lr.endColor = kanKizili;
    }

    public void YilanBaginiBaslat(
        Transform baslangic,
        List<Transform> hedefler,
        Sprite[] kareler,
        float temelHasar,
        float sicramaSuresi,
        float bagKalmaSuresi,
        PlayerMovement playerMovement = null)
    {
        if (hedefler == null || hedefler.Count == 0)
        {
            Destroy(gameObject);
            return;
        }

        StartCoroutine(
            YilanZincirSekansi(
                baslangic,
                hedefler,
                kareler,
                temelHasar,
                sicramaSuresi,
                bagKalmaSuresi,
                playerMovement));
    }

    private IEnumerator YilanZincirSekansi(
        Transform baslangic,
        List<Transform> hedefler,
        Sprite[] kareler,
        float temelHasar,
        float sicramaSuresi,
        float bagKalmaSuresi,
        PlayerMovement playerMovement)
    {
        float toplamGecen = 0f;
        float kareHizi = 14f;
        int segmentAltNoktaSayisi = 10;

        float guvenliSicrama = Mathf.Max(0.02f, sicramaSuresi);

        List<Transform> baglananlar = new List<Transform>();
        HashSet<int> islenenHedefler = new HashSet<int>();

        for (int hIndex = 0; hIndex < hedefler.Count; hIndex++)
        {
            Transform mevcutHedef = hedefler[hIndex];

            if (!HedefGecerliMi(mevcutHedef))
                continue;

            int hedefID = mevcutHedef.gameObject.GetInstanceID();

            if (!islenenHedefler.Add(hedefID))
                continue;

            float segmentGecen = 0f;

            while (segmentGecen < guvenliSicrama)
            {
                if (!HedefGecerliMi(mevcutHedef))
                    break;

                if (Time.timeScale > 0f)
                {
                    segmentGecen += Time.deltaTime;
                    toplamGecen += Time.deltaTime;
                }

                float ilerleme =
                    Mathf.Clamp01(segmentGecen / guvenliSicrama);

                SpriteKaresiGuncelle(toplamGecen, kareHizi, kareler);

                KavisliYilaniCiz(
                    baslangic,
                    baglananlar,
                    mevcutHedef,
                    ilerleme,
                    toplamGecen,
                    segmentAltNoktaSayisi,
                    1f);

                yield return null;
            }

            if (!HedefGecerliMi(mevcutHedef))
                continue;

            baglananlar.Add(mevcutHedef);

            HedefiIsaretle(mevcutHedef);

            bool sonHalkaMi =
                hIndex == hedefler.Count - 1 &&
                hedefler.Count > 1;

            float hamHasar =
                sonHalkaMi ? temelHasar * 1.35f : temelHasar;

            float vurusHasari =
                playerMovement != null
                    ? playerMovement.HesaplaHasar(hamHasar)
                    : hamHasar;

            Vector3 kaynakPos =
                baglananlar.Count == 1 && baslangic != null
                    ? baslangic.position
                    : baglananlar.Count >= 2
                        ? baglananlar[baglananlar.Count - 2].position
                        : transform.position;

            HasarVer(mevcutHedef, vurusHasari, kaynakPos);
        }

        float bagGecen = 0f;
        float cekimSayaci = 0f;

        float guvenliBagSuresi =
            Mathf.Max(0.05f, bagKalmaSuresi);

        while (bagGecen < guvenliBagSuresi &&
               baglananlar.Count > 0)
        {
            if (Time.timeScale > 0f)
            {
                bagGecen += Time.deltaTime;
                toplamGecen += Time.deltaTime;
                cekimSayaci += Time.deltaTime;
            }

            float oran =
                Mathf.Clamp01(bagGecen / guvenliBagSuresi);

            float alfa =
                oran < 0.65f
                    ? 1f
                    : Mathf.Lerp(1f, 0f, (oran - 0.65f) / 0.35f);

            SpriteKaresiGuncelle(toplamGecen, kareHizi, kareler);

            KavisliYilaniCiz(
                baslangic,
                baglananlar,
                null,
                1f,
                toplamGecen,
                segmentAltNoktaSayisi,
                alfa);

            if (cekimSayaci >= 0.25f)
            {
                cekimSayaci = 0f;
                HedefleriBirbirineCek(baglananlar);
            }

            yield return null;
        }

        TemizligiYap();
        Destroy(gameObject);
    }

    bool HedefGecerliMi(Transform t)
    {
        return t != null && t.gameObject.activeInHierarchy;
    }

    void KavisliYilaniCiz(
        Transform baslangic,
        List<Transform> tamamlananlar,
        Transform aktifHedef,
        float aktifIlerleme,
        float zaman,
        int altNoktaSayisi,
        float alfa)
    {
        if (lr == null)
            return;

        List<Vector3> dugumler = new List<Vector3>();

        if (baslangic != null && baslangic.gameObject.activeInHierarchy)
        {
            dugumler.Add(
                baslangic.position + new Vector3(0f, 0.15f, 0f));
        }

        for (int i = 0; i < tamamlananlar.Count; i++)
        {
            Transform t = tamamlananlar[i];

            if (HedefGecerliMi(t))
            {
                dugumler.Add(
                    t.position + new Vector3(0f, 0.15f, 0f));
            }
        }

        if (HedefGecerliMi(aktifHedef) && dugumler.Count > 0)
        {
            Vector3 sonDugum = dugumler[dugumler.Count - 1];

            Vector3 hedefPos =
                aktifHedef.position + new Vector3(0f, 0.15f, 0f);

            float yumusakT =
                aktifIlerleme * aktifIlerleme *
                (3f - 2f * aktifIlerleme);

            dugumler.Add(
                Vector3.Lerp(sonDugum, hedefPos, yumusakT));
        }

        if (dugumler.Count < 2)
        {
            lr.positionCount = 0;
            return;
        }

        List<Vector3> kavisliNoktalar = new List<Vector3>();

        int guvenliAltNokta = Mathf.Max(2, altNoktaSayisi);

        for (int s = 0; s < dugumler.Count - 1; s++)
        {
            Vector3 p0 = dugumler[s];
            Vector3 p1 = dugumler[s + 1];

            Vector2 fark = p1 - p0;

            float mesafe = fark.magnitude;

            Vector2 dik =
                mesafe > 0.001f
                    ? Vector2.Perpendicular(fark / mesafe)
                    : Vector2.up;

            float kavisGenligi =
                Mathf.Clamp(mesafe * 0.16f, 0.15f, 0.55f);

            float yonIsareti = s % 2 == 0 ? 1f : -1f;

            for (int k = 0; k < guvenliAltNokta; k++)
            {
                float t = (float)k / guvenliAltNokta;

                Vector3 duzNokta = Vector3.Lerp(p0, p1, t);

                float zarf = Mathf.Sin(t * Mathf.PI);

                float dalga =
                    Mathf.Sin(t * Mathf.PI * 1.5f - zaman * 10f + s) *
                    kavisGenligi *
                    yonIsareti *
                    zarf;

                kavisliNoktalar.Add(
                    duzNokta + (Vector3)(dik * dalga));
            }
        }

        kavisliNoktalar.Add(dugumler[dugumler.Count - 1]);

        lr.positionCount = kavisliNoktalar.Count;

        for (int i = 0; i < kavisliNoktalar.Count; i++)
            lr.SetPosition(i, kavisliNoktalar[i]);

        Color cBas = golgeSiyahGri;

        Color cUc =
            aktifHedef != null ? yilanBasiKoz : kanKizili;

        cBas.a = alfa;
        cUc.a = alfa;

        lr.startColor = cBas;
        lr.endColor = cUc;
    }

    void SpriteKaresiGuncelle(
        float zaman,
        float kareHizi,
        Sprite[] kareler)
    {
        if (mat == null ||
            kareler == null ||
            kareler.Length == 0)
        {
            return;
        }

        int kareIndex =
            Mathf.FloorToInt(zaman * kareHizi) % kareler.Length;

        Sprite aktifKare = kareler[kareIndex];

        if (aktifKare == null || aktifKare.texture == null)
            return;

        Texture2D tex = aktifKare.texture;

        Rect rect;

        try
        {
            rect = aktifKare.textureRect;
        }
        catch (UnityException)
        {
            // Sýký paketlenmiþ sprite atlaslarýnda textureRect alýnamayabilir.
            mat.mainTexture = tex;
            mat.mainTextureScale = Vector2.one;
            mat.mainTextureOffset = Vector2.zero;
            return;
        }

        mat.mainTexture = tex;

        mat.mainTextureScale = new Vector2(
            rect.width / tex.width,
            rect.height / tex.height);

        mat.mainTextureOffset = new Vector2(
            rect.x / tex.width,
            rect.y / tex.height);
    }

    void HedefiIsaretle(Transform t)
    {
        if (!HedefGecerliMi(t))
            return;

        SpriteRenderer[] renderers =
            t.GetComponentsInChildren<SpriteRenderer>();

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];

            if (sr == null || eskiRenkler.ContainsKey(sr))
                continue;

            eskiRenkler.Add(sr, sr.color);
            sr.color = lanetIsaretRengi;
        }
    }

    void IsaretleriTemizle()
    {
        foreach (var pair in eskiRenkler)
        {
            if (pair.Key != null)
                pair.Key.color = pair.Value;
        }

        eskiRenkler.Clear();
    }

    void HedefleriBirbirineCek(List<Transform> hedefler)
    {
        Vector3 ortakMerkez = Vector3.zero;
        int sayac = 0;

        for (int i = 0; i < hedefler.Count; i++)
        {
            Transform t = hedefler[i];

            if (HedefGecerliMi(t))
            {
                ortakMerkez += t.position;
                sayac++;
            }
        }

        if (sayac < 2)
            return;

        ortakMerkez /= sayac;

        for (int i = 0; i < hedefler.Count; i++)
        {
            Transform t = hedefler[i];

            if (!HedefGecerliMi(t))
                continue;

            Vector2 fark =
                (Vector2)ortakMerkez - (Vector2)t.position;

            if (fark.sqrMagnitude > 0.0001f)
            {
                t.position +=
                    (Vector3)(fark.normalized * 0.20f);
            }
        }
    }

    void HasarVer(
        Transform dusman,
        float miktar,
        Vector3 kaynakPozisyon)
    {
        if (!HedefGecerliMi(dusman))
            return;

        Vector2 fark =
            (Vector2)dusman.position - (Vector2)kaynakPozisyon;

        Vector2 vurusYonu =
            fark.sqrMagnitude > 0.0001f
                ? fark.normalized
                : Vector2.right;

        Vector2 itme = vurusYonu * 2.2f;

        IDamageable d =
            dusman.GetComponentInParent<IDamageable>() ??
            dusman.GetComponent<IDamageable>() ??
            dusman.GetComponentInChildren<IDamageable>();

        if (d != null)
        {
            d.TakeDamage(miktar, itme);
            return;
        }

        DashEnemyAI dash =
            dusman.GetComponentInParent<DashEnemyAI>() ??
            dusman.GetComponent<DashEnemyAI>() ??
            dusman.GetComponentInChildren<DashEnemyAI>();

        if (dash != null)
        {
            dash.TakeDamage(miktar, itme);
            return;
        }

        Enemy yarasa =
            dusman.GetComponentInParent<Enemy>() ??
            dusman.GetComponent<Enemy>() ??
            dusman.GetComponentInChildren<Enemy>();

        if (yarasa != null)
        {
            yarasa.TakeDamage(miktar, itme);
            return;
        }

        OkcuAI okcu =
            dusman.GetComponentInParent<OkcuAI>() ??
            dusman.GetComponent<OkcuAI>() ??
            dusman.GetComponentInChildren<OkcuAI>();

        if (okcu != null)
            okcu.TakeDamage(miktar);
    }

    void TemizligiYap()
    {
        if (temizlendi)
            return;

        temizlendi = true;

        IsaretleriTemizle();

        if (mat != null)
        {
            Destroy(mat);
            mat = null;
        }
    }

    private void OnDestroy()
    {
        TemizligiYap();
    }
}
