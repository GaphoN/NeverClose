using UnityEngine;

/// <summary>Степень готовности корн-дога.</summary>
public enum CornDogState
{
    Raw,
    Ready,
    Burnt
}

/// <summary>
/// Корн-дог — продукт, который готовится во фритюре.
/// Состояние меняется по времени, а название продукта — вместе с ним,
/// поэтому неготовый корн-дог не подходит под заказ покупателя.
/// </summary>
public class CornDog : Product
{
    [Header("Приготовление")]
    [Tooltip("Сколько секунд жарится до готовности.")]
    [SerializeField, Min(0.1f)] private float timeToReady = 7f;

    [Tooltip("Сколько секунд после готовности держится до подгорания.")]
    [SerializeField, Min(0.1f)] private float burntWindow = 7f;

    [Tooltip("Текущее состояние. Для префаба из морозилки — Raw.")]
    [SerializeField] private CornDogState state = CornDogState.Raw;

    [Header("Названия по состоянию")]
    [SerializeField] private string rawName = "Корн-дог (сырой)";
    [SerializeField] private string readyName = "Корн-дог";
    [SerializeField] private string burntName = "Корн-дог (сгоревший)";

    [Header("Модели по состоянию")]
    [Tooltip("Сырой корн-дог (из морозилки).")]
    [SerializeField] private GameObject rawVisual;

    [Tooltip("Готовый корн-дог.")]
    [SerializeField] private GameObject readyVisual;

    [Tooltip("Перегоревший корн-дог.")]
    [SerializeField] private GameObject burntVisual;

    [Header("Резервный цвет")]
    [Tooltip("Используется, только если модели по состояниям не назначены.")]
    [SerializeField] private Renderer bodyRenderer;

    [SerializeField] private Color rawColor = new Color(0.93f, 0.88f, 0.68f);
    [SerializeField] private Color readyColor = new Color(0.87f, 0.58f, 0.18f);
    [SerializeField] private Color burntColor = new Color(0.24f, 0.13f, 0.08f);

    private float cookTimer;

    /// <summary>Текущее состояние.</summary>
    public CornDogState State => state;

    /// <summary>true, если корн-дог готов и его можно продать.</summary>
    public bool IsReady => state == CornDogState.Ready;

    private void Awake()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
        ApplyState();
    }

    /// <summary>
    /// Настроить время прожарки и окно до подгорания.
    /// Обучение делает окно очень большим, чтобы корн-дог не сгорел,
    /// пока игрок читает подсказку.
    /// </summary>
    public void SetCookWindow(float readySeconds, float burntSeconds)
    {
        timeToReady = Mathf.Max(0.1f, readySeconds);
        burntWindow = Mathf.Max(0.1f, burntSeconds);
    }

    /// <summary>Вернуть корн-дог в сырое состояние (кладём во фритюр).</summary>
    public void ResetCook()
    {
        cookTimer = 0f;
        state = CornDogState.Raw;
        ApplyState();
    }

    /// <summary>Продвинуть готовку на секунды dt.</summary>
    public void AdvanceCook(float deltaTime)
    {
        if (state == CornDogState.Burnt) return;

        cookTimer += deltaTime;

        if (state == CornDogState.Raw && cookTimer >= timeToReady)
        {
            state = CornDogState.Ready;
            ApplyState();
        }
        else if (state == CornDogState.Ready && cookTimer >= timeToReady + burntWindow)
        {
            state = CornDogState.Burnt;
            ApplyState();
        }
    }

    protected override void ApplyDefaults()
    {
        productName = "Корн-дог";
        basePrice = 150f;
    }

    // Название и внешний вид зависят от состояния.
    private void ApplyState()
    {
        productName = state == CornDogState.Ready ? readyName
            : state == CornDogState.Burnt ? burntName
            : rawName;

        // Основной путь: три готовые модели, показываем нужную.
        if (rawVisual != null || readyVisual != null || burntVisual != null)
        {
            if (rawVisual != null) rawVisual.SetActive(state == CornDogState.Raw);
            if (readyVisual != null) readyVisual.SetActive(state == CornDogState.Ready);
            if (burntVisual != null) burntVisual.SetActive(state == CornDogState.Burnt);
            return;
        }

        // Резервный путь для старых префабов без моделей: красим один меш.
        if (bodyRenderer == null) return;

        Color color = state == CornDogState.Ready ? readyColor
            : state == CornDogState.Burnt ? burntColor
            : rawColor;

        Material material = bodyRenderer.material;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else material.color = color;
    }

    private void Reset() => ApplyDefaults();
}
