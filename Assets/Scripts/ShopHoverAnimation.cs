using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ShopHoverAnimation : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("Boyut")]
    [SerializeField] private float hoverScale = 1.05f;

    [Header("Animasyon Hýzý")]
    [SerializeField] private float animationSpeed = 18f;

    [Header("Renk Efekti")]
    [SerializeField] private bool changeColorOnHover = false;
    [SerializeField] private Graphic targetGraphic;
    [SerializeField]
    private Color hoverColor =
        new Color32(180, 95, 120, 255);
    [Range(0f, 1f)]
    [SerializeField] private float colorBlend = 0.2f;

    private Vector3 originalScale;
    private Vector3 targetScale;

    private Color originalColor;
    private Color targetColor;

    private bool isHovered;

    private void Awake()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;

        if (targetGraphic == null)
            targetGraphic = GetComponent<Graphic>();

        if (targetGraphic != null)
        {
            originalColor = targetGraphic.color;
            targetColor = originalColor;
        }
    }

    private void Update()
    {
        float t = 1f - Mathf.Exp(
            -animationSpeed * Time.unscaledDeltaTime
        );

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            t
        );

        if (changeColorOnHover && targetGraphic != null)
        {
            targetGraphic.color = Color.Lerp(
                targetGraphic.color,
                targetColor,
                t
            );
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;

        targetScale = originalScale * hoverScale;

        if (changeColorOnHover && targetGraphic != null)
        {
            targetColor = Color.Lerp(
                originalColor,
                hoverColor,
                colorBlend
            );
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HoverEfektiniSifirla();
    }

    private void HoverEfektiniSifirla()
    {
        isHovered = false;

        targetScale = originalScale;
        targetColor = originalColor;
    }

    private void OnDisable()
    {
        HoverEfektiniSifirla();

        transform.localScale = originalScale;

        if (targetGraphic != null)
            targetGraphic.color = originalColor;
    }
}