using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Помехи на мониторе. Пока помехи есть, заказывать нельзя.
/// Починка: зажать правую кнопку мыши на мониторе и держать repairTime секунд.
/// Отпустил раньше — шкала сбрасывается.
/// </summary>
public class MonitorInterference : MonoBehaviour
{
    [Tooltip("Общая конфигурация игры. Если назначена — параметры помех берутся из неё.")]
    [SerializeField] private GameConfig config;

    [Header("Починка")]
    [Tooltip("Сколько секунд держать ПКМ для починки.")]
    [SerializeField, Min(0.5f)] private float repairTime = 4f;

    [Tooltip("Дальность луча до монитора.")]
    [SerializeField, Min(1f)] private float repairRange = 15f;

    [Tooltip("Клавиша для теста помех.")]
    [SerializeField] private Key breakKey = Key.S;

    [Header("Случайные помехи")]
    [Tooltip("Ломать монитор случайно по ходу смены.")]
    [SerializeField] private bool randomEvents = true;

    [Tooltip("Пауза до первой случайной поломки, сек.")]
    [SerializeField, Min(1f)] private float firstEventDelay = 70f;

    [Tooltip("Интервал между поломками по фазам смены (мин/макс, сек).")]
    [SerializeField] private Vector2[] eventDelayByPhase =
    {
        new Vector2(80f, 150f),
        new Vector2(45f, 90f),
        new Vector2(25f, 55f)
    };

    [Tooltip("Менеджер покупателей: не ломаем монитор при странном покупателе.")]
    [SerializeField] private CustomerManager customerManager;

    [Header("Ссылки")]
    [Tooltip("Меш экрана монитора.")]
    [SerializeField] private Renderer screenRenderer;

    [Tooltip("Объект с надписью «Помехи» и шкалой починки.")]
    [SerializeField] private GameObject noiseRoot;

    [Tooltip("Канвас с кнопками заказа (скрывается при помехах).")]
    [SerializeField] private GameObject buttonsRoot;

    [Tooltip("Полоска заполнения шкалы.")]
    [SerializeField] private Transform repairFill;

    [SerializeField, Min(0.1f)] private float barWidth = 1.6f;

    [Header("Цвета")]
    [SerializeField] private Color normalColor = new Color(0.05f, 0.07f, 0.11f);
    [SerializeField] private Color[] noiseColors = new Color[]
    {
        new Color(0.35f, 0.05f, 0.45f),
        new Color(0.15f, 0.05f, 0.30f),
        new Color(0.45f, 0.10f, 0.35f)
    };

    /// <summary>true — монитор сломан, заказ недоступен.</summary>
    public bool IsBroken { get; private set; }

    // Значения из конфига, иначе — свои из инспектора.
    private float RepairTime => config != null ? config.repairTime : repairTime;
    private float FirstEventDelay => config != null ? config.firstEventDelay : firstEventDelay;

    private float repairTimer;
    private float eventTimer;
    private Material screenMaterial;

    private void Awake()
    {
        if (screenRenderer != null) screenMaterial = screenRenderer.material;
        ApplyVisual(false);
    }

    private void Start()
    {
        eventTimer = FirstEventDelay;
    }

    private void OnDisable()
    {
        // Не оставляем звук помех висеть, если объект выключили.
        if (SoundManager.Instance != null) SoundManager.Instance.StopMonitorNoise();
    }

    private void Update()
    {
        // Тестовый вызов помех — клавиша S.
        if (Keyboard.current != null && Keyboard.current[breakKey].wasPressedThisFrame)
            BreakMonitor();

        // Случайная поломка по ходу смены.
        if (randomEvents && !IsBroken) UpdateScheduler();

        if (!IsBroken) return;

        // Держать можно любой кнопкой мыши — так надёжнее и понятнее игроку.
        bool holding = Mouse.current != null
            && (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed);
        bool onMonitor = holding && IsPointerOnMonitor();

        if (holding && onMonitor)
        {
            repairTimer += Time.deltaTime;

            if (repairTimer >= RepairTime)
            {
                Repair();
                return;
            }
        }
        else
        {
            // Отпустил мышь или увёл курсор — прогресс сбрасывается.
            repairTimer = 0f;
        }

        UpdateBar();
        FlickerScreen();
    }

    /// <summary>Включить помехи.</summary>
    public void BreakMonitor()
    {
        if (IsBroken) return;

        IsBroken = true;
        repairTimer = 0f;
        ApplyVisual(true);

        if (SoundManager.Instance != null) SoundManager.Instance.PlayMonitorNoise();

        Debug.Log("[Монитор] Помехи! Зажмите ЛКМ или ПКМ на экране, чтобы починить.");
    }

    /// <summary>Починить монитор.</summary>
    public void Repair()
    {
        if (!IsBroken) return;

        IsBroken = false;
        repairTimer = 0f;
        ApplyVisual(false);

        if (SoundManager.Instance != null) SoundManager.Instance.StopMonitorNoise();

        Debug.Log("[Монитор] Помехи устранены.");
    }

    // Планировщик случайных поломок: реже в начале смены, чаще к концу.
    private void UpdateScheduler()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        if (ShiftManager.Instance != null && ShiftManager.Instance.ShiftOver) return;

        eventTimer -= Time.deltaTime;
        if (eventTimer > 0f) return;

        // Не запускаем поломку, пока у окна странный покупатель:
        // нельзя валить на игрока несколько сложных событий сразу.
        if (customerManager != null && customerManager.ActiveCustomer != null && customerManager.ActiveCustomer.IsStrangeOrder)
        {
            eventTimer = 4f;
            return;
        }

        BreakMonitor();
        ScheduleNextEvent();
    }

    private void ScheduleNextEvent()
    {
        Vector2 range = new Vector2(45f, 90f);

        if (config != null)
        {
            ShiftPhase phase = config.PhaseByIndex(ShiftManager.Instance != null ? ShiftManager.Instance.Phase : 0);
            if (phase != null) range = phase.monitorDelay;
        }
        else if (eventDelayByPhase != null && eventDelayByPhase.Length > 0)
        {
            int phase = ShiftManager.Instance != null ? ShiftManager.Instance.Phase : 0;
            range = eventDelayByPhase[Mathf.Clamp(phase, 0, eventDelayByPhase.Length - 1)];
        }

        eventTimer = Random.Range(range.x, range.y);
    }

    private bool IsPointerOnMonitor()
    {
        Camera camera = Camera.main;
        if (camera == null || Mouse.current == null) return false;

        Ray ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (!Physics.Raycast(ray, out RaycastHit hit, repairRange)) return false;

        // Годится и сам экран монитора, и подсказка со шкалой поверх него.
        if (hit.collider.GetComponentInParent<MonitorInterference>() == this) return true;

        return noiseRoot != null && hit.collider.transform.IsChildOf(noiseRoot.transform);
    }

    private void ApplyVisual(bool broken)
    {
        if (buttonsRoot != null) buttonsRoot.SetActive(!broken);
        if (noiseRoot != null) noiseRoot.SetActive(broken);

        if (screenMaterial != null)
        {
            Color color = broken && noiseColors.Length > 0 ? noiseColors[0] : normalColor;
            SetColor(screenMaterial, color);
        }

        if (broken) UpdateBar();
    }

    private void UpdateBar()
    {
        if (repairFill == null) return;

        float fraction = Mathf.Clamp01(repairTimer / RepairTime);

        Vector3 scale = repairFill.localScale;
        repairFill.localScale = new Vector3(barWidth * fraction, scale.y, scale.z);

        Vector3 position = repairFill.localPosition;
        repairFill.localPosition = new Vector3(-barWidth * 0.5f + barWidth * fraction * 0.5f, position.y, position.z);
    }

    private void FlickerScreen()
    {
        if (screenMaterial == null || noiseColors.Length == 0) return;

        SetColor(screenMaterial, noiseColors[Random.Range(0, noiseColors.Length)]);
    }

    private static void SetColor(Material material, Color color)
    {
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else material.color = color;
    }
}
