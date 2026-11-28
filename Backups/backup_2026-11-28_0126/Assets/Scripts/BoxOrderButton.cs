using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI-кнопка на мониторе: заказывает коробку конкретного продукта.
/// Работает через стандартный UnityEngine.UI.Button (onClick).
/// </summary>
[RequireComponent(typeof(Button))]
public class BoxOrderButton : MonoBehaviour
{
    [Tooltip("Монитор, который выполняет заказ.")]
    [SerializeField] private OrderTerminal terminal;

    [Tooltip("Префаб продукта в коробке.")]
    [SerializeField] private Product productPrefab;

    [Tooltip("Сколько продуктов в коробке.")]
    [SerializeField, Min(1)] private int boxSize = 4;

    [Tooltip("Цена коробки.")]
    [SerializeField, Min(0f)] private float boxPrice = 300f;

    [Tooltip("Текст на кнопке.")]
    [SerializeField] private TMP_Text label;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (button != null)
            button.onClick.AddListener(Order);

        UpdateLabel();
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(Order);
    }

    private void OnValidate()
    {
        UpdateLabel();
    }

    /// <summary>Нажатие на кнопку — заказ коробки.</summary>
    public void Order()
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayClick();

        if (terminal != null)
            terminal.OrderBox(productPrefab, boxSize, boxPrice);
    }

    private void UpdateLabel()
    {
        if (label == null || productPrefab == null) return;

        label.text = $"{productPrefab.ProductName} ×{boxSize}\n{boxPrice:0} руб.";
    }
}
