using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Спавнит покупателей по одному: новый появляется вдали, подходит к окну,
/// заказывает, ждёт ограниченное время, затем уходит и уничтожается.
/// Шанс «странного» заказа растёт по фазам смены.
/// </summary>
public class CustomerManager : MonoBehaviour
{
    [Tooltip("Общая конфигурация игры. Если назначена — параметры покупателей берутся из неё.")]
    [SerializeField] private GameConfig config;

    [Header("Покупатели")]
    [Tooltip("Обычные посетители: мальчик, женщина в красном, мужчина.")]
    [SerializeField] private List<Customer> normalCustomerPrefabs = new List<Customer>();

    [Tooltip("Странные посетители: девочка, колобок, женщина, высокая женщина.")]
    [SerializeField] private List<Customer> strangeCustomerPrefabs = new List<Customer>();

    [Tooltip("Точка появления покупателя (вдали).")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Точка у окна, где покупатель заказывает.")]
    [SerializeField] private Transform windowPoint;

    [Tooltip("Куда покупатель уходит после обслуживания.")]
    [SerializeField] private Transform leavePoint;

    [Tooltip("Скорость ходьбы, м/с.")]
    [SerializeField, Min(0.2f)] private float walkSpeed = 2.5f;

    [Tooltip("Минимальная пауза перед появлением следующего, сек.")]
    [SerializeField, Min(0f)] private float spawnDelay = 1.5f;

    [Tooltip("Случайная добавка к паузе, сек.")]
    [SerializeField, Min(0f)] private float extraRandomDelay = 1.5f;

    [Header("Резкое появление")]
    [Tooltip("Шанс, что покупатель появится внезапно, сразу у окна.")]
    [SerializeField, Range(0f, 1f)] private float suddenChance = 0.25f;

    [Tooltip("Минимальная пауза между внезапными появлениями, сек.")]
    [SerializeField, Min(0f)] private float suddenMinGap = 35f;

    [Tooltip("Раньше этого времени с начала смены внезапных появлений нет, сек.")]
    [SerializeField, Min(0f)] private float suddenFirstDelay = 20f;

    [Header("Странные заказы")]
    [Tooltip("Шаблоны странных товаров: сырой/пережаренный корн-дог, несуществующий товар.")]
    [SerializeField] private List<Product> strangeProducts = new List<Product>();

    [Tooltip("Шанс странного заказа по фазам смены.")]
    [SerializeField] private float[] strangeChanceByPhase = { 0.15f, 0.3f, 0.5f };

    [Header("Терпение и окно")]
    [Tooltip("Окно приёма: пока закрыто, покупатель уходит через leaveWhenClosedDelay.")]
    [SerializeField] private ServiceWindow window;

    [Tooltip("Сколько секунд ждать у закрытого окна, прежде чем покупатель уйдёт.")]
    [SerializeField, Min(0f)] private float leaveWhenClosedDelay = 3f;

    [Header("Ссылки")]
    [Tooltip("Табло терпения слева от окна.")]
    [SerializeField] private WindowTimer timerDisplay;

    [Tooltip("Текст списка покупок в UI.")]
    [SerializeField] private TMP_Text orderText;

    [Tooltip("Корзина для подсветки заказа.")]
    [SerializeField] private Basket basket;

    [Tooltip("Касса — через неё показываем сообщения.")]
    [SerializeField] private CashRegister cashRegister;

    /// <summary>Покупатель, который сейчас стоит у окна. null — никого нет.</summary>
    public Customer ActiveCustomer { get; private set; }

    /// <summary>Единственный экземпляр для других скриптов.</summary>
    public static CustomerManager Instance { get; private set; }

    /// <summary>Включён ли спавн новых покупателей (клавиша I).</summary>
    public bool SpawningEnabled { get; private set; } = true;

    // Предупреждения о некорректных данных — по одному разу.
    private bool warnedNoPrefabs;
    private bool warnedNoCatalog;

    // Последний выданный префаб, чтобы не повторять его дважды подряд.
    private Customer lastPrefab;

    // Время последнего внезапного появления.
    private float lastSuddenTime = -999f;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    private void Update()
    {
        // I — включить/выключить спавн покупателей.
        if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame)
            ToggleSpawning();
    }

    /// <summary>Включить/выключить спавн покупателей (клавиша I).</summary>
    public void ToggleSpawning()
    {
        SpawningEnabled = !SpawningEnabled;

        string message = SpawningEnabled ? "Спавн посетителей: включён" : "Спавн посетителей: выключен";
        Debug.Log("[Покупатели] " + message);

        if (ShiftManager.Instance != null) ShiftManager.Instance.Say(message);
    }

    /// <summary>Выключить спавн новых покупателей без сообщения (конец смены).</summary>
    public void StopSpawning()
    {
        SpawningEnabled = false;
    }

    /// <summary>Заказ закрыт (продажа или уход): покупатель пошёл на выход.</summary>
    public void NotifyServed()
    {
        ActiveCustomer = null;
    }

    /// <summary>
    /// Назначить покупателя у окна вручную. Использует обучение:
    /// там покупателей ставит сценарий, а не случайный спавн.
    /// </summary>
    public void SetActiveCustomer(Customer customer)
    {
        ActiveCustomer = customer;
    }

    private bool Stopped
    {
        get
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return true;
            if (ShiftManager.Instance != null && ShiftManager.Instance.ShiftOver) return true;
            return false;
        }
    }

    // Значения из конфига, иначе — свои из инспектора.
    private float SpawnDelay => config != null ? config.spawnDelay : spawnDelay;
    private float ExtraDelay => config != null ? config.extraRandomDelay : extraRandomDelay;
    private float WalkSpeed => config != null ? config.walkSpeed : walkSpeed;
    private float LeaveWhenClosed => config != null ? config.leaveWhenClosedDelay : leaveWhenClosedDelay;

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            if (Stopped) break;

            // Спавн выключен клавишей I — ждём, никого не зовём.
            while (!SpawningEnabled && !Stopped) yield return null;
            if (Stopped) break;

            yield return new WaitForSeconds(SpawnDelay + Random.Range(0f, ExtraDelay));

            if (Stopped) break;
            if (!SpawningEnabled) continue;

            // Граничный случай: нет префабов — покупатели не выходят.
            int totalPrefabs = (normalCustomerPrefabs != null ? normalCustomerPrefabs.Count : 0)
                + (strangeCustomerPrefabs != null ? strangeCustomerPrefabs.Count : 0);

            if (totalPrefabs == 0)
            {
                if (!warnedNoPrefabs)
                {
                    warnedNoPrefabs = true;
                    Debug.LogWarning("[Покупатели] Списки префабов пусты — покупатели не появляются.");
                }
                continue;
            }

            // Граничный случай: нет каталога — заказ собрать не из чего.
            if (GameManager.Instance == null || GameManager.Instance.ProductCatalog.Count == 0)
            {
                if (!warnedNoCatalog)
                {
                    warnedNoCatalog = true;
                    Debug.LogWarning("[Покупатели] Каталог продуктов пуст — покупатели не появляются.");
                }
                continue;
            }

            // Странный ли это посетитель и что он попросит — решаем до выхода,
            // чтобы внешний вид совпадал с заказом.
            Product strangeProduct = null;
            bool strangeCustomer = RollStrangeOrder(out strangeProduct);

            Customer prefab = PickCustomerPrefab(strangeCustomer);
            if (prefab == null) continue;

            Vector3 spawn = spawnPoint != null ? spawnPoint.position : new Vector3(2.5f, 1f, 9f);
            Vector3 windowPosition = windowPoint != null ? windowPoint.position : new Vector3(0f, 1f, 5.6f);
            Vector3 leave = leavePoint != null ? leavePoint.position : spawn + new Vector3(2f, 0f, 1f);

            Vector3 look = windowPosition - spawn;
            look.y = 0f;

            // Иногда покупатель появляется резко, сразу у окна, со звуком.
            bool sudden = RollSuddenAppearance();

            Customer customer = Instantiate(prefab, sudden ? windowPosition : spawn,
                look.sqrMagnitude > 0.001f ? Quaternion.LookRotation(look) : Quaternion.identity);

            customer.Setup(orderText, basket);

            // Терпение из конфига (если он назначен).
            if (config != null) customer.SetPatience(config.patienceSeconds);

            if (sudden)
            {
                if (SoundManager.Instance != null) SoundManager.Instance.PlaySuddenAppearance();
                Debug.Log("[Покупатели] Покупатель появился внезапно.");
            }
            else
            {
                yield return customer.WalkTo(windowPosition, WalkSpeed);
            }

            // У окна разворачиваемся лицом к кассе, а не по последнему
            // направлению дороги.
            customer.transform.rotation = Quaternion.LookRotation(Vector3.back);
            customer.SetWindowPose(true);

            // Подошёл — заказывает и ждёт.
            ActiveCustomer = customer;
            customer.StartNewOrder(strangeProduct != null
                ? new List<Product> { strangeProduct }
                : null, strange: strangeProduct != null);

            if (customer.IsStrangeOrder && ShiftManager.Instance != null)
                ShiftManager.Instance.NotifyStrangeArrived();

            // Граничный случай: заказ не собрался (пустой набор данных) —
            // покупатель уходит без штрафа, состояние игры не рушится.
            if (!customer.HasOrder)
            {
                ActiveCustomer = null;
                Feedback("Покупатель пришёл без заказа и ушёл.");
                customer.SetWindowPose(false);
                yield return customer.WalkTo(leave, WalkSpeed);
                Destroy(customer.gameObject);
                continue;
            }

            float patience = customer.PatienceSeconds;
            float remaining = patience;
            float closedTimer = 0f;
            bool timedOut = false;
            bool leftByClosedWindow = false;
            bool shiftStopped = false;

            if (timerDisplay != null)
            {
                timerDisplay.SetVisible(true);
                timerDisplay.Show(remaining, patience);
            }

            while (ActiveCustomer == customer)
            {
                // Смена закончилась — покупатель уходит без штрафа.
                if (Stopped)
                {
                    shiftStopped = true;
                    break;
                }

                bool windowClosed = window != null && !window.IsOpen;

                if (windowClosed)
                {
                    // Окно закрыто: терпение не тратится, но покупатель скоро уйдёт.
                    closedTimer += Time.deltaTime;

                    if (closedTimer >= LeaveWhenClosed)
                    {
                        leftByClosedWindow = true;
                        break;
                    }
                }
                else
                {
                    closedTimer = 0f;
                    remaining -= Time.deltaTime;

                    if (remaining <= 0f)
                    {
                        timedOut = true;
                        break;
                    }
                }

                if (timerDisplay != null) timerDisplay.Show(remaining, patience);
                yield return null;
            }

            if (timerDisplay != null) timerDisplay.SetVisible(false);

            // Покупателя больше у окна нет.
            ActiveCustomer = null;

            if (timedOut)
            {
                if (GameManager.Instance != null) GameManager.Instance.LoseLife();
                Feedback("Время вышло! −1 жизнь");
            }
            else if (leftByClosedWindow && customer.IsStrangeOrder)
            {
                // Странного покупателя так и надо прогонять — без штрафа.
                if (ShiftManager.Instance != null) ShiftManager.Instance.NotifyStrangeDismissed();
                Feedback("Странный покупатель ушёл.");
            }
            else if (leftByClosedWindow)
            {
                // Обычного покупателя прогнали через закрытое окно — штраф.
                if (GameManager.Instance != null) GameManager.Instance.LoseLife();
                Feedback("Окно закрыто перед покупателем! −1 жизнь");
            }
            else if (shiftStopped)
            {
                Feedback("Смена окончена — покупатель ушёл.");
            }

            customer.SetWindowPose(false);
            yield return customer.WalkTo(leave, WalkSpeed);
            Destroy(customer.gameObject);
        }

        Debug.Log("[Покупатели] Смена окончена — спавн остановлен.");
    }

    // Иногда покупатель появляется резко, сразу у окна, со звуком.
    private bool RollSuddenAppearance()
    {
        if (suddenChance <= 0f) return false;

        float elapsed = ShiftManager.Instance != null ? ShiftManager.Instance.TimeWorked : Time.time;
        if (elapsed < suddenFirstDelay) return false;
        if (Time.time - lastSuddenTime < suddenMinGap) return false;
        if (Random.value >= suddenChance) return false;

        lastSuddenTime = Time.time;
        return true;
    }

    // Странный ли посетитель и что он попросит. Шанс растёт по фазам.
    private bool RollStrangeOrder(out Product strangeProduct)
    {
        strangeProduct = null;

        if (strangeProducts == null || strangeProducts.Count == 0) return false;
        if (strangeCustomerPrefabs == null || strangeCustomerPrefabs.Count == 0) return false;

        float chance = 0.3f;

        if (config != null)
        {
            ShiftPhase phase = config.PhaseByIndex(ShiftManager.Instance != null ? ShiftManager.Instance.Phase : 0);
            if (phase != null) chance = phase.strangeChance;
        }
        else if (strangeChanceByPhase != null && strangeChanceByPhase.Length > 0)
        {
            int phase = ShiftManager.Instance != null ? ShiftManager.Instance.Phase : 0;
            chance = strangeChanceByPhase[Mathf.Clamp(phase, 0, strangeChanceByPhase.Length - 1)];
        }

        if (Random.value >= chance) return false;

        strangeProduct = strangeProducts[Random.Range(0, strangeProducts.Count)];
        return strangeProduct != null;
    }

    // Выбрать префаб из обычного или странного набора (с запасным вариантом).
    // Стараемся не выпускать одного и того же два раза подряд.
    private Customer PickCustomerPrefab(bool strange)
    {
        List<Customer> pool = strange ? strangeCustomerPrefabs : normalCustomerPrefabs;

        if (pool == null || pool.Count == 0)
            pool = strange ? normalCustomerPrefabs : strangeCustomerPrefabs;

        if (pool == null || pool.Count == 0) return null;
        if (pool.Count == 1) { lastPrefab = pool[0]; return lastPrefab; }

        for (int attempt = 0; attempt < 8; attempt++)
        {
            Customer pick = pool[Random.Range(0, pool.Count)];
            if (pick != lastPrefab)
            {
                lastPrefab = pick;
                return pick;
            }
        }

        lastPrefab = pool[Random.Range(0, pool.Count)];
        return lastPrefab;
    }

    private void Feedback(string message)
    {
        if (cashRegister != null) cashRegister.ShowFeedback(message, false);
        else Debug.Log("[Покупатель] " + message);
    }
}
