using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButtonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, IDeselectHandler
{
    [Header("Hedef Yazý Görseli")]
    public Image targetTextImage;

    [Header("Renk ve Ölçek Ayarlarý")]
    public Color normalColor = Color.white;
    public Color hoverColor = new Color(1f, 0.92f, 0.65f, 1f);
    public Color pressedColor = new Color(1f, 0.78f, 0.45f, 1f);
    public float hoverScale = 1.06f;
    public float smoothSpeed = 14f;

    private RectTransform targetRect;
    private Vector3 baseScale;
    private Vector3 desiredScale;
    private Color desiredColor;

    private void Awake()
    {
        if (targetTextImage == null)
            targetTextImage = GetComponent<Image>();

        if (targetTextImage != null)
        {
            targetRect = targetTextImage.rectTransform;
            baseScale = targetRect.localScale;
        }
        else
        {
            targetRect = transform as RectTransform;
            baseScale = targetRect.localScale;
        }

        ResetVisualsImmediate();
    }

    private void OnEnable()
    {
        ResetVisualsImmediate();
    }

    private void ResetVisualsImmediate()
    {
        desiredScale = baseScale;
        desiredColor = normalColor;

        if (targetRect != null)
            targetRect.localScale = baseScale;

        if (targetTextImage != null)
            targetTextImage.color = normalColor;
    }

    private void Update()
    {
        if (targetRect == null) return;

        float t = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
        targetRect.localScale = Vector3.Lerp(targetRect.localScale, desiredScale, t);

        if (targetTextImage != null)
            targetTextImage.color = Color.Lerp(targetTextImage.color, desiredColor, t);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        desiredColor = hoverColor;
        desiredScale = baseScale * hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        desiredColor = normalColor;
        desiredScale = baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        desiredColor = pressedColor;
        desiredScale = baseScale * (hoverScale * 0.97f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        desiredColor = hoverColor;
        desiredScale = baseScale * hoverScale;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        ResetVisualsImmediate();
    }
}