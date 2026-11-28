using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// Покупатель: создаёт заказ из каталога и принимает его только целиком.
/// Корзина должна ровно соответствовать заказу — и по составу, и по количеству.
/// Недостача или лишние товары — отказ (красный).
/// Покупателя создаёт CustomerManager: спавн, дорога к окну и уход — там.
/// </summary>
public class Customer : MonoBehaviour
{
    [Header("Заказ")]
    [Tooltip("Минимальное количество позиций в заказе.")]
    [SerializeField, Min(1)] private int minItems = 1;

    [Tooltip("Максимальное количество позиций в заказе.")]
    [SerializeField, Min(1)] private int maxItems = 2;

    [Tooltip("Сколько секунд покупатель готов ждать заказ.")]
    [SerializeField, Min(1f)] private float patienceSeconds = 30f;

    [Tooltip("Необязательный текст в UI для списка покупок. Назначает менеджер.")]
    [SerializeField] private TMP_Text orderText;

    [Header("Внешний вид")]
    [Tooltip("Меш покупателя, который красится в Body Color.")]
    [SerializeField] private Renderer bodyRenderer;

    [Tooltip("Цвет покупателя. Белый — оставить материал как есть.")]
    [SerializeField] private Color bodyColor = Color.white;

    [Header("Корзина")]
    [Tooltip("Корзина для подсветки статуса заказа. Назначает менеджер.")]
    [SerializeField] private Basket basket;

    [Header("Поза у окна")]
    [Tooltip("Наклон вперёд у окна в градусах. 0 — без наклона (обычные посетители).")]
    [SerializeField] private float windowLeanAngle = 0f;

    [Tooltip("Модель, которую наклоняем. Пусто — дочерний объект Model.")]
    [SerializeField] private Transform leanTarget;

    // Текущий заказ. Хранятся ссылки на продукты из каталога:
    // для проверки нужны только название и цена.
    private readonly List<Product> order = new List<Product>();

    /// <summary>true, если в заказе есть неоплаченные позиции.</summary>
    public bool HasOrder => order.Count > 0;

    /// <summary>Товары текущего заказа (только для чтения).</summary>
    public IReadOnlyList<Product> OrderItems => order;

    /// <summary>Сколько секунд покупатель ждёт заказ.</summary>
    public float PatienceSeconds => patienceSeconds;

    /// <summary>true, если заказ «странный» (сырой/пережаренный корн-дог или несуществующий товар).</summary>
    public bool IsStrangeOrder { get; private set; }

    private bool completed;

    private Coroutine leanRoutine;
    private Vector3 leanBaseEuler;
    private CustomerWalkAnimator poseAnimator;

    private void Awake()
    {
        if (basket == null) basket = FindAnyObjectByType<Basket>();

        // Красим только этот экземпляр: material создаёт отдельную копию.
        if (bodyRenderer != null && bodyColor != Color.white)
            bodyRenderer.material.color = bodyColor;

        if (leanTarget == null) leanTarget = transform.Find("Model");
        if (leanTarget != null) leanBaseEuler = leanTarget.localEulerAngles;

        poseAnimator = GetComponent<CustomerWalkAnimator>();
    }

    private void OnEnable()
    {
        SubscribeBasket();
        UpdateOrderStatus();
    }

    private void OnDisable()
    {
        UnsubscribeBasket();
    }

    /// <summary>
    /// Назначить ссылки на UI и корзину. Вызывает менеджер сразу после спавна,
    /// потому что в префабе ссылки на объекты сцены храниться не могут.
    /// </summary>
    public void Setup(TMP_Text orderTextTarget, Basket basketTarget)
    {
        UnsubscribeBasket();

        orderText = orderTextTarget;
        basket = basketTarget;

        SubscribeBasket();
        UpdateOrderStatus();
    }

    /// <summary>Задать терпение покупателя (например, из общего конфига).</summary>
    public void SetPatience(float seconds)
    {
        patienceSeconds = Mathf.Max(1f, seconds);
    }

    /// <summary>
    /// Подошёл к окну (true) или уходит (false).
    /// Высокая женщина наклоняется к окну, остальные остаются как есть.
    /// </summary>
    public void SetWindowPose(bool atWindow)
    {
        // У высокой женщины наклон делает процедурный аниматор (сгиб в поясе),
        // у остальных — старый простой наклон корпуса, если он задан.
        if (poseAnimator != null) poseAnimator.SetWindowLean(atWindow);

        if (windowLeanAngle <= 0.01f || leanTarget == null) return;

        if (leanRoutine != null) StopCoroutine(leanRoutine);
        leanRoutine = StartCoroutine(LeanRoutine(atWindow ? -windowLeanAngle : 0f));
    }

    // Плавный наклон модели вперёд/обратно.
    private IEnumerator LeanRoutine(float targetX)
    {
        float startX = leanTarget.localEulerAngles.x;
        if (startX > 180f) startX -= 360f;

        float t = 0f;
        const float duration = 1.1f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float x = Mathf.Lerp(startX, targetX, Mathf.SmoothStep(0f, 1f, t));
            leanTarget.localEulerAngles = new Vector3(x, leanBaseEuler.y, leanBaseEuler.z);
            yield return null;
        }

        leanTarget.localEulerAngles = new Vector3(targetX, leanBaseEuler.y, leanBaseEuler.z);
        leanRoutine = null;
    }

    /// <summary>
    /// Пройти к точке. Двигаемся по прямой, плавно поворачиваясь к цели.
    /// </summary>
    public IEnumerator WalkTo(Vector3 target, float speed)
    {
        target.y = transform.position.y;
        float step = Mathf.Max(0.05f, speed);

        while ((transform.position - target).sqrMagnitude > 0.0025f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, step * Time.deltaTime);

            Vector3 direction = target - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction);

            yield return null;
        }

        transform.position = target;
    }

    /// <summary>
    /// Создать новый заказ. Вызывается менеджером, когда покупатель подошёл к окну.
    /// Если передан forcedItems — заказ ровно из этих позиций (странный заказ).
    /// </summary>
    public void StartNewOrder(IReadOnlyList<Product> forcedItems = null, bool strange = false)
    {
        order.Clear();
        completed = false;

        // forcedItems без флага strange — обычный заказ, собранный вручную (обучение).
        IsStrangeOrder = forcedItems != null && strange;

        if (forcedItems != null)
        {
            foreach (Product product in forcedItems)
            {
                if (product != null) order.Add(product);
            }

            UpdateOrderStatus();
            Debug.Log($"[Покупатель] Странный заказ: {OrderToString()}");
            return;
        }

        if (GameManager.Instance == null || GameManager.Instance.ProductCatalog.Count == 0)
        {
            Debug.LogWarning("[Покупатель] Нет GameManager или каталог продуктов пуст.");
            UpdateOrderStatus();
            return;
        }

        IReadOnlyList<Product> catalog = GameManager.Instance.ProductCatalog;

        int min = Mathf.Min(minItems, maxItems);
        int max = Mathf.Max(minItems, maxItems);
        int count = Random.Range(min, max + 1);

        for (int i = 0; i < count; i++)
        {
            Product product = catalog[Random.Range(0, catalog.Count)];
            if (product != null) order.Add(product);
        }

        UpdateOrderStatus();
        Debug.Log($"[Покупатель] Заказ: {OrderToString()}");
    }

    /// <summary>
    /// Проверить корзину относительно заказа, не продавая товары.
    /// message описывает, чего не хватает или что лишнее.
    /// </summary>
    public bool CheckOrder(IReadOnlyList<Product> basketItems, out string message)
    {
        Dictionary<string, int> need = CountByName(order);
        Dictionary<string, int> have = CountByName(basketItems);

        var problems = new List<string>();

        foreach (KeyValuePair<string, int> pair in need)
        {
            int inBasket = GetCount(have, pair.Key);
            if (inBasket < pair.Value)
                problems.Add($"{pair.Key}: нужно {pair.Value}, в корзине {inBasket}");
        }

        foreach (KeyValuePair<string, int> pair in have)
        {
            int ordered = GetCount(need, pair.Key);
            if (pair.Value > ordered)
                problems.Add($"{pair.Key}: лишние {pair.Value - ordered}");
        }

        if (problems.Count == 0)
        {
            message = "всё верно";
            return true;
        }

        message = string.Join("; ", problems);
        return false;
    }

    /// <summary>
    /// Принять заказ целиком. Корзина должна совпадать с заказом точно:
    /// те же наименования и то же количество. Иначе продажа не происходит.
    /// В sold попадают все продукты корзины.
    /// </summary>
    public bool TrySell(IReadOnlyList<Product> basketItems, List<Product> sold)
    {
        sold.Clear();

        if (order.Count == 0 || basketItems == null) return false;

        if (!IsExactMatch(basketItems)) return false;

        sold.AddRange(basketItems);
        order.Clear();
        completed = true;
        UpdateOrderStatus();
        return true;
    }

    // Точное совпадение: количество и состав по наименованиям.
    private bool IsExactMatch(IReadOnlyList<Product> basketItems)
    {
        if (basketItems.Count != order.Count) return false;

        Dictionary<string, int> need = CountByName(order);
        Dictionary<string, int> have = CountByName(basketItems);

        if (need.Count != have.Count) return false;

        foreach (KeyValuePair<string, int> pair in need)
        {
            if (GetCount(have, pair.Key) != pair.Value) return false;
        }

        return true;
    }

    private void SubscribeBasket()
    {
        if (basket != null) basket.Changed += OnBasketChanged;
    }

    private void UnsubscribeBasket()
    {
        if (basket != null) basket.Changed -= OnBasketChanged;
    }

    private void OnBasketChanged() => UpdateOrderStatus();

    // Показывает заказ и подсвечивает каждую позицию:
    // зелёный — в корзине достаточно, красный — не хватает.
    private void UpdateOrderStatus()
    {
        if (orderText == null) return;

        if (order.Count == 0)
        {
            orderText.text = completed
                ? "Заказ выполнен."
                : "Список покупок:\n—";
            return;
        }

        Dictionary<string, int> need = CountByName(order);
        Dictionary<string, int> have = basket != null
            ? CountByName(basket.Items)
            : new Dictionary<string, int>();

        var builder = new StringBuilder();
        builder.Append("Список покупок:\n");

        foreach (KeyValuePair<string, int> pair in need)
        {
            int inBasket = GetCount(have, pair.Key);
            bool ok = inBasket >= pair.Value;

            builder.Append("<color=").Append(ok ? "#2ecc40" : "#ff4136").Append(">")
                   .Append(pair.Key).Append(" ×").Append(pair.Value);

            if (!ok) builder.Append(" (в корзине ").Append(inBasket).Append(")");

            builder.AppendLine("</color>");
        }

        orderText.text = builder.ToString().TrimEnd();
    }

    // Превращает список заказа в строку для Console.
    private string OrderToString()
    {
        var builder = new StringBuilder();

        foreach (Product product in order)
        {
            if (product != null)
                builder.AppendLine($"{product.ProductName} — {product.Price:0} руб.");
        }

        return builder.ToString().TrimEnd();
    }

    private static Dictionary<string, int> CountByName(IReadOnlyList<Product> products)
    {
        var counts = new Dictionary<string, int>();
        if (products == null) return counts;

        foreach (Product product in products)
        {
            if (product == null) continue;

            string name = product.ProductName;
            counts[name] = GetCount(counts, name) + 1;
        }

        return counts;
    }

    private static int GetCount(Dictionary<string, int> counts, string name)
    {
        return counts.TryGetValue(name, out int value) ? value : 0;
    }
}
