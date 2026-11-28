using TMPro;
using UnityEngine;

/// <summary>
/// Табло терпения покупателя слева от окна: число секунд и шкала.
/// Показывает, сколько покупатель ещё готов ждать заказ.
/// </summary>
public class WindowTimer : MonoBehaviour
{
    [Tooltip("Число секунд.")]
    [SerializeField] private TMP_Text label;

    [Tooltip("Полоска-шкала (растягивается по X).")]
    [SerializeField] private Transform fill;

    [Tooltip("Ширина шкалы в метрах.")]
    [SerializeField, Min(0.1f)] private float barWidth = 0.9f;

    [Header("Цвета")]
    [SerializeField] private Color okColor = new Color(0.25f, 0.9f, 0.35f);
    [SerializeField] private Color warnColor = new Color(1f, 0.8f, 0.25f);
    [SerializeField] private Color dangerColor = new Color(0.95f, 0.2f, 0.2f);

    /// <summary>Показать или спрятать табло.</summary>
    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }

    /// <summary>Обновить табло: remaining из total секунд.</summary>
    public void Show(float remaining, float total)
    {
        float fraction = total > 0.01f ? Mathf.Clamp01(remaining / total) : 0f;

        if (label != null)
        {
            label.text = Mathf.CeilToInt(Mathf.Max(0f, remaining)).ToString();
            label.color = FractionColor(fraction);
        }

        if (fill != null)
        {
            Vector3 scale = fill.localScale;
            fill.localScale = new Vector3(barWidth * fraction, scale.y, scale.z);

            Vector3 position = fill.localPosition;
            fill.localPosition = new Vector3(-barWidth * 0.5f + barWidth * fraction * 0.5f, position.y, position.z);
        }
    }

    private Color FractionColor(float fraction)
    {
        if (fraction <= 0.25f) return dangerColor;
        if (fraction <= 0.5f) return warnColor;
        return okColor;
    }
}
