using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Хранит деньги игрока и каталог всех продуктов.
/// Каталог нужен покупателю, чтобы выбирать товары для заказа.
/// </summary>
public class GameManager : MonoBehaviour
{
    // Статическая ссылка на менеджер.
    // Другие скрипты могут обращаться к нему так: GameManager.Instance
    // без постоянного поиска объекта по сцене.
    public static GameManager Instance { get; private set; }

    [Header("Экономика")]
    [Tooltip("Сколько денег у игрока на старте игры.")]
    [SerializeField, Min(0f)] private float startingMoney = 100f;

    [Tooltip("Необязательный текст в UI для показа денег. Можно оставить пустым.")]
    [SerializeField] private TMP_Text moneyText;

    [Header("Жизни")]
    [Tooltip("Сколько жизней у игрока на старте.")]
    [SerializeField, Min(1)] private int startingLives = 3;

    [Tooltip("Текст в UI для показа жизней.")]
    [SerializeField] private TMP_Text livesText;

    [Tooltip("Объект с надписью «Игра окончена», включается при 0 жизней.")]
    [SerializeField] private GameObject gameOverRoot;

    [Header("Каталог продуктов")]
    [Tooltip("Продукты, из которых покупатель выбирает заказ. Лучше добавлять сюда префабы.")]
    [SerializeField] private List<Product> productCatalog = new List<Product>();

    [Tooltip("Общая конфигурация игры. Если назначена — стартовые деньги и жизни берутся из неё.")]
    [SerializeField] private GameConfig config;

    /// <summary>Текущее количество денег.</summary>
    public float Money { get; private set; }

    /// <summary>Текущее количество жизней.</summary>
    public int Lives { get; private set; }

    /// <summary>true, если жизней не осталось.</summary>
    public bool IsGameOver => Lives <= 0;

    /// <summary>Событие: число жизней изменилось.</summary>
    public event System.Action LivesChanged;

    /// <summary>Каталог доступен другим скриптам только для чтения.</summary>
    public IReadOnlyList<Product> ProductCatalog => productCatalog;

    private void Awake()
    {
        // Awake выполняется раньше Start.
        // Значит, Instance уже будет готов, когда покупатель создаст первый заказ.
        Instance = this;

        // Выдаём стартовые деньги и жизни, сразу обновляем UI.
        Money = config != null ? config.startingMoney : startingMoney;
        UpdateMoneyText();

        Lives = config != null ? config.startingLives : startingLives;
        UpdateLivesText();

        if (gameOverRoot != null) gameOverRoot.SetActive(false);
    }

    /// <summary>
    /// Отнять жизни. При 0 игра заканчивается.
    /// Вызывается кассой и менеджером покупателей.
    /// </summary>
    public void LoseLife(int amount = 1)
    {
        if (IsGameOver) return;

        Lives = Mathf.Max(0, Lives - amount);
        UpdateLivesText();
        LivesChanged?.Invoke();

        // Сообщаем смене, что была ошибка.
        if (ShiftManager.Instance != null) ShiftManager.Instance.NotifyMistake();

        if (IsGameOver)
        {
            if (gameOverRoot != null) gameOverRoot.SetActive(true);
            Debug.Log("[Игра] Жизни закончились — игра окончена.");
        }
    }

    /// <summary>Начислить деньги. Вызывается кассой после продажи.</summary>
    public void AddMoney(float amount)
    {
        Money += amount;
        UpdateMoneyText();
    }

    /// <summary>
    /// Списать деньги. Возвращает false, если суммы не хватает.
    /// Вызывается монитором при заказе коробки.
    /// </summary>
    public bool SpendMoney(float amount)
    {
        if (amount < 0f || Money < amount) return false;

        Money -= amount;
        UpdateMoneyText();
        return true;
    }

    // Обновляет текст денег в UI, если текст назначен в инспекторе.
    private void UpdateMoneyText()
    {
        if (moneyText != null)
            moneyText.text = $"Деньги: {Money:0} руб.";
    }

    // Обновляет текст жизней в UI.
    private void UpdateLivesText()
    {
        if (livesText == null) return;

        livesText.text = $"Жизни: {Lives}";
        livesText.color = Lives <= 1 ? new Color(1f, 0.35f, 0.35f) : Color.white;
    }
}
