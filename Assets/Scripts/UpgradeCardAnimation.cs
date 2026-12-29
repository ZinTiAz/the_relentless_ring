using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class UpgradeCardAnimation : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("Boyutlar")]
    [SerializeField] private float hoverScale = 1.05f;
    [SerializeField] private float selectedScale = 1.12f;

    [Header("Animasyon Hýzý")]
    [SerializeField] private float animationSpeed = 18f;

    [Header("Renkler")]
    [SerializeField]
    private Color normalColor = new Color32(33, 18, 28, 255);

    [SerializeField]
    private Color hoverColor = new Color32(73, 32, 47, 255);

    [SerializeField]
    private Color selectedColor = new Color32(112, 45, 67, 255);

    [Header("Diðer Kartlarýn Opaklýðý")]
    [Range(0.1f, 1f)]
    [SerializeField] private float dimmedAlpha = 0.35f;

    private Image cardImage;
    private CanvasGroup canvasGroup;

    private Vector3 originalScale;
    private Vector3 targetScale;

    private Color targetColor;
    private float targetAlpha = 1f;

    private bool selectionLocked;

    private void Awake()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;

        canvasGroup = GetComponent<CanvasGroup>();
        cardImage = GetComponent<Image>();

        targetColor = normalColor;

        if (cardImage != null)
            cardImage.color = normalColor;

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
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

        if (cardImage != null)
        {
            cardImage.color = Color.Lerp(
                cardImage.color,
                targetColor,
                t
            );
        }

        canvasGroup.alpha = Mathf.Lerp(
            canvasGroup.alpha,
            targetAlpha,
            t
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectionLocked)
            return;

        targetScale = originalScale * hoverScale;
        targetColor = hoverColor;
        targetAlpha = 1f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (selectionLocked)
            return;

        targetScale = originalScale;
        targetColor = normalColor;
        targetAlpha = 1f;
    }

    public void PlaySelected()
    {
        selectionLocked = true;

        targetScale = originalScale * selectedScale;
        targetColor = selectedColor;
        targetAlpha = 1f;
    }

    public void PlayDimmed()
    {
        selectionLocked = true;

        targetScale = originalScale;
        targetColor = normalColor;
        targetAlpha = dimmedAlpha;
    }

    public void ResetCard()
    {
        selectionLocked = false;

        targetScale = originalScale;
        targetColor = normalColor;
        targetAlpha = 1f;

        transform.localScale = originalScale;

        if (cardImage != null)
            cardImage.color = normalColor;

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }
}