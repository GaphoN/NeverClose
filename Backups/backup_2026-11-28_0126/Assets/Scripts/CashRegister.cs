using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Касса принимает заказ целиком. Корзина должна совпадать с заказом точно.
/// Результат показывается цветом: зелёный — заказ собран, красный — не собран.
/// Корзина очищается в любом случае: и при продаже, и при неверном заказе —
/// продукты из неё уничтожаются.
/// </summary>
public class CashRegister : MonoBehaviour
{
    [Header("Ссылки")]
    [Tooltip("Корзина. Если пусто — найдётся на сцене автоматически.")]
    [SerializeField] private Basket basket;

    [Tooltip("Менеджер покупателей. Если пусто — найдётся на сцене автоматически.")]
    [SerializeField] private CustomerManager customerManager;

    [Tooltip("Необязательный текст для сообщений кассы.")]
    [SerializeField] private TMP_Text infoText;

    [Tooltip("Окно приёма. Пока закрыто — продажа не идёт.")]
    [SerializeField] private ServiceWindow window;

    [Header("Индикация")]
    [Tooltip("Лампа, которая загорается зелёным или красным.")]
    [SerializeField] private Renderer statusLamp;

    [Tooltip("Цвет успешной продажи.")]
    [SerializeField] private Color successColor = new Color(0.20f, 0.90f, 0.35f);

    [Tooltip("Цвет ошибки.")]
    [SerializeField] private Color failureColor = new Color(0.95f, 0.20f, 0.20f);

    [Tooltip("Цвет лампы в покое.")]
    [SerializeField] private Color idleColor = new Color(0.75f, 0.75f, 0.75f);

    [Tooltip("Сколько секунд держать индикацию, сек.")]
    [SerializeField, Min(0.1f)] private float feedbackTime = 1.5f;

    private Material lampMaterial;
    private Coroutine feedbackRoutine;

    private void Awake()
    {
        if (basket == null) basket = FindAnyObjectByType<Basket>();
        if (customerManager == null) customerManager = FindAnyObjectByType<CustomerManager>();

        // material (а не sharedMaterial) создаёт отдельный экземпляр материала,
        // чтобы менять цвет только у этой лампы.
        if (statusLamp != null) lampMaterial = statusLamp.material;
    }

    /// <summary>Обслужить текущего покупателя.</summary>
    public void ServeCustomer()
    {
        // Смена закончилась — касса не работает.
        if (ShiftManager.Instance != null && ShiftManager.Instance.ShiftOver) return;

        Customer customer = customerManager != null ? customerManager.ActiveCustomer : null;

        // Покупателя нет или заказ уже выполнен — молча выходим.
        if (customer == null || !customer.HasOrder) return;

        // Окно закрыто — торговать нельзя, покупатель ждёт.
        if (window != null && !window.IsOpen)
        {
            ShowFeedback("Окно закрыто.", false);
            return;
        }

        // Звук кассы (ускоренный) — на каждое использование кассы.
        if (SoundManager.Instance != null) SoundManager.Instance.PlayCashRegister();

        if (basket == null || basket.Items.Count == 0)
        {
            // Пустой заказ — тоже ошибка: жизнь снимается.
            if (GameManager.Instance != null) GameManager.Instance.LoseLife();
            ShowFeedback("Корзина пуста. −1 жизнь. Покупатель ушёл.", false);
            if (customerManager != null) customerManager.NotifyServed();
            return;
        }

        // Сначала проверяем совпадение, чтобы сообщить, что не так.
        if (!customer.CheckOrder(basket.Items, out string problems))
        {
            // Неверный заказ: жизнь снимается, товары уничтожаются вместе с корзиной.
            basket.Clear();
            if (GameManager.Instance != null) GameManager.Instance.LoseLife();
            ShowFeedback($"Неверный заказ: {problems}. −1 жизнь", false);
            if (customerManager != null) customerManager.NotifyServed();
            return;
        }

        // Сюда покупатель запишет продукты, которые согласился купить.
        var sold = new List<Product>();

        if (!customer.TrySell(basket.Items, sold))
        {
            basket.Clear();
            if (GameManager.Instance != null) GameManager.Instance.LoseLife();
            ShowFeedback("Неверный заказ. −1 жизнь", false);
            if (customerManager != null) customerManager.NotifyServed();
            return;
        }

        float money = 0f;

        foreach (Product product in sold)
        {
            if (product != null) money += product.Price;
        }

        // Покупатель забирает всю корзину — она очищается.
        basket.Clear();

        if (GameManager.Instance != null)
            GameManager.Instance.AddMoney(money);

        // Странный заказ (сырой/пережаренный корн-дог или несуществующий товар):
        // покупатель довольствовался, но игрок всё равно теряет жизнь.
        // Сообщения об успешном заказе не показываем текстом — только лампа,
        // чтобы не перекрывать реплики покупателей.
        if (customer.IsStrangeOrder)
        {
            if (GameManager.Instance != null) GameManager.Instance.LoseLife();
            FlashLamp(false);
        }
        else
        {
            FlashLamp(true);

            // Успешный обычный заказ — засчитываем смене (и её реплики).
            if (ShiftManager.Instance != null) ShiftManager.Instance.NotifyServed();
        }

        if (customerManager != null)
            customerManager.NotifyServed();
    }

    /// <summary>Подсветить лампу без текста: успешная продажа или ошибка.</summary>
    public void FlashLamp(bool success)
    {
        if (lampMaterial != null)
            lampMaterial.color = success ? successColor : failureColor;

        if (!isActiveAndEnabled) return;

        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(ResetFeedback());
    }

    /// <summary>
    /// Показать сообщение и подсветить лампу. Используется кассой и монитором заказа.
    /// </summary>
    public void ShowFeedback(string message, bool success)
    {
        Color color = success ? successColor : failureColor;

        if (infoText != null)
        {
            infoText.text = message;
            infoText.color = color;
        }

        if (lampMaterial != null)
            lampMaterial.color = color;

        Debug.Log("[Касса] " + message);

        if (!isActiveAndEnabled) return;

        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(ResetFeedback());
    }

    private IEnumerator ResetFeedback()
    {
        yield return new WaitForSeconds(feedbackTime);

        // Сообщение должно исчезнуть, а не просто сменить цвет.
        if (infoText != null)
        {
            infoText.text = string.Empty;
            infoText.color = Color.white;
        }

        if (lampMaterial != null) lampMaterial.color = idleColor;

        feedbackRoutine = null;
    }
}
