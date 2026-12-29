using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatRowUI : MonoBehaviour
{
    public Image iconImage;
    public TMP_Text labelText;

    public void Setup(Sprite icon, string text)
    {
        Setup(icon, text, Color.white);
    }

    public void Setup(Sprite icon, string text, Color textColor)
    {
        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.enabled = icon != null;
            iconImage.color = textColor;
        }

        if (labelText != null)
        {
            labelText.text = text;
            labelText.color = textColor;
        }
    }
}