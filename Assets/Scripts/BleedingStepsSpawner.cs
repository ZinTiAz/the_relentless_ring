
using UnityEngine;

public class BleedingStepsSpawner : MonoBehaviour
{
    [Header("Prefab & Aralýk Ayarlarý")]
    public GameObject stepPrefab;
    public float adimMesafeAraligi = 1.6f;
    public float temelAdimHasari = 10f;
    public float yanmaSuresi = 2.6f;
    public float izBoyutCarpani = 1.0f;
    public float tabanOfsetY = -0.85f;

    private Vector3 sonIzPozisyonu;

    private Rigidbody2D rb;
    private PlayerMovement playerMovement;

    private Vector2 sonHareketYonu = Vector2.right;

    private bool sagAdimMi = true;

    private void Start()
    {
        rb = GetComponentInParent<Rigidbody2D>();

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        playerMovement =
            GetComponentInParent<PlayerMovement>();

        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();

        sonIzPozisyonu = transform.position;
    }

    private void Update()
    {
        if (Time.timeScale == 0f ||
            stepPrefab == null)
        {
            return;
        }

        Vector2 hareketVektoru = Vector2.zero;

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            hareketVektoru = rb.linearVelocity;
#else
            hareketVektoru = rb.velocity;
#endif
        }

        if (hareketVektoru.sqrMagnitude < 0.01f)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            hareketVektoru = new Vector2(h, v).normalized;
        }

        if (hareketVektoru.sqrMagnitude <= 0.05f)
            return;

        sonHareketYonu = hareketVektoru.normalized;

        float katEdilenMesafe = Vector3.Distance(
            transform.position,
            sonIzPozisyonu
        );

        if (katEdilenMesafe >= Mathf.Max(0.1f, adimMesafeAraligi))
        {
            IzBirak(sonHareketYonu);

            sonIzPozisyonu = transform.position;
        }
    }

    private void IzBirak(Vector2 yon)
    {
        if (stepPrefab == null)
            return;

        Vector2 dikYon = Vector2.Perpendicular(yon);

        float adimKaymasi = sagAdimMi
            ? 0.14f
            : -0.14f;

        sagAdimMi = !sagAdimMi;

        Vector3 ayakPozisyonu =
            transform.position +
            new Vector3(0f, tabanOfsetY, 0f) +
            (Vector3)(dikYon * adimKaymasi);

        GameObject iz = Instantiate(
            stepPrefab,
            ayakPozisyonu,
            Quaternion.identity
        );

        float aktifHasar = playerMovement != null
            ? playerMovement.HesaplaHasar(temelAdimHasari)
            : temelAdimHasari;

        BleedingStep bs =
            iz.GetComponent<BleedingStep>();

        if (bs != null)
        {
            bs.Baslat(
                aktifHasar,
                yon,
                yanmaSuresi,
                izBoyutCarpani
            );
        }
        else
        {
            Debug.LogWarning(
                "BleedingStepsSpawner: Step Prefab üzerinde BleedingStep bulunamadý."
            );

            Destroy(iz);
        }
    }

    public void SeviyeGuncelle(int seviye)
    {
        if (seviye <= 1)
        {
            temelAdimHasari = 10f;
            adimMesafeAraligi = 1.6f;
            yanmaSuresi = 2.6f;
            izBoyutCarpani = 1.0f;
        }
        else if (seviye == 2)
        {
            temelAdimHasari = 16f;
            adimMesafeAraligi = 1.45f;
            yanmaSuresi = 3.0f;
            izBoyutCarpani = 1.12f;
        }
        else
        {
            temelAdimHasari = 23f;
            adimMesafeAraligi = 1.3f;
            yanmaSuresi = 3.4f;
            izBoyutCarpani = 1.2f;
        }
    }
}
