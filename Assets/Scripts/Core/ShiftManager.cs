using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Смена: 12 минут, три фазы сложности, реплики покупателей и итоги.
/// Фаза 0 — привыкание, фаза 1 — сомнения, фаза 2 — развязка.
/// </summary>
public class ShiftManager : MonoBehaviour
{
    /// <summary>Единственный экземпляр для других скриптов.</summary>
    public static ShiftManager Instance { get; private set; }

    [Header("Смена")]
    [Tooltip("Длительность смены в секундах (12 минут = 720).")]
    [SerializeField, Min(30f)] private float shiftDuration = 720f;

    [Tooltip("Концы фаз в секундах от начала (240 и 480 = 4 и 8 минут).")]
    [SerializeField] private float[] phaseEnds = { 240f, 480f };

    [Tooltip("Общая конфигурация игры. Если назначена — параметры берутся из неё.")]
    [SerializeField] private GameConfig config;

    [Header("UI")]
    [Tooltip("Текст таймера смены.")]
    [SerializeField] private TMP_Text shiftText;

    [Tooltip("Строка реплик покупателей.")]
    [SerializeField] private SpeechDisplay speech;

    [Header("Итоги")]
    [Tooltip("Панель итогов смены.")]
    [SerializeField] private GameObject endPanel;

    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endStatsText;
    [SerializeField] private TMP_Text endPhraseText;

    [Tooltip("Чёрный фон под экраном статистики.")]
    [SerializeField] private GameObject endBackground;

    [Tooltip("Кнопки на панели итогов.")]
    [SerializeField] private Button menuButton;
    [SerializeField] private Button quitButton;

    [Tooltip("Финальная катсцена: играет после конца смены, перед статистикой.")]
    [SerializeField] private FinalCutscene finalCutscene;

    [Tooltip("Сколько секунд ждать, пока игрок дообслужит последнего покупателя.")]
    [SerializeField, Min(0f)] private float finishGraceTime = 45f;

    [Tooltip("Имя сцены меню.")]
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Реплики")]
    [Tooltip("Реплики обычных покупателей №2 и №4 после удачной продажи.")]
    [SerializeField] private string[] normalPhrases =
    {
        "Хорошо. Кажется, я всё сделал правильно",
        "Ты даже не заметил разницы, правда?"
    };

    [Tooltip("Реплики странных покупателей.")]
    [SerializeField] private string[] strangePhrases =
    {
        "Некоторым нужно больше попыток.",
        "А если я ошибусь, меня снова отправят назад?",
        "Мне сказали, что сегодня моя последняя попытка.",
        "Я столько раз наблюдал за вами. Оказывается, всё довольно просто.",
        "Они говорят, мы почти готовы.",
        "Интересно, там снаружи все ведут себя так же, как ты?",
        "Спасибо. Думаю, теперь мы сможем жить среди вас."
    };

    [Tooltip("Шанс, что странный покупатель заговорит, по фазам.")]
    [SerializeField] private float[] strangePhraseChance = { 0.35f, 0.6f, 0.85f };

    /// <summary>Текущая фаза: 0, 1 или 2.</summary>
    public int Phase { get; private set; }

    /// <summary>Сколько секунд осталось до конца смены.</summary>
    public float TimeLeft { get; private set; }

    /// <summary>Сколько секунд отработано.</summary>
    public float TimeWorked { get; private set; }

    /// <summary>true — смена закончилась (победой или поражением).</summary>
    public bool ShiftOver { get; private set; }

    /// <summary>true — смена пройдена (дожили до конца).</summary>
    public bool ShiftWon { get; private set; }

    /// <summary>Сколько обычных заказов выдано.</summary>
    public int ServedCount { get; private set; }

    /// <summary>Сколько ошибок (потерь жизней).</summary>
    public int Mistakes { get; private set; }

    private bool ended;

    // Время смены вышло, но игрок ещё обслуживает покупателя:
    // ждём окончания заказа и только потом запускаем катсцену.
    private bool finishing;
    private float finishTimer;
    private float remindTimer;

    private string endTitle = "СМЕНА ЗАВЕРШЕНА";

    // Длительность смены: из конфига, иначе — своя.
    private float Duration => config != null ? config.shiftDuration : shiftDuration;

    private void Awake()
    {
        Instance = this;
        TimeLeft = Duration;
        TimeWorked = 0f;

        if (endPanel != null) endPanel.SetActive(false);
        if (endBackground != null) endBackground.SetActive(false);
        if (speech != null) speech.Clear();
        UpdateShiftText();

        if (menuButton != null) menuButton.onClick.AddListener(GoToMenu);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
    }

    private void Update()
    {
        // O — сразу проиграть финальную катсцену и перейти к статистике.
        if (Keyboard.current != null && Keyboard.current.oKey.wasPressedThisFrame)
        {
            PlayCutscene();
            return;
        }

        if (ended) return;

        // Поражение — жизни кончились.
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            EndShift(false, "СМЕНА ПРОВАЛЕНА");
            return;
        }

        // Время вышло: ждём, пока игрок дообслужит последнего покупателя.
        if (finishing)
        {
            finishTimer += Time.deltaTime;
            remindTimer -= Time.deltaTime;

            if (remindTimer <= 0f)
            {
                remindTimer = 5f;
                Say("Смена закончилась. Дообслужите последнего покупателя.");
            }

            bool busy = CustomerManager.Instance != null && CustomerManager.Instance.ActiveCustomer != null;

            if (!busy || finishTimer >= finishGraceTime) EndShift(true, "СМЕНА ЗАВЕРШЕНА");
            return;
        }

        TimeWorked += Time.deltaTime;
        TimeLeft = Mathf.Max(0f, Duration - TimeWorked);
        Phase = EvaluatePhase(TimeWorked);
        UpdateShiftText();

        // Время смены вышло.
        if (TimeLeft <= 0f) StartFinishing();
    }

    // Время смены вышло, но смену завершаем не сразу: сначала игрок
    // дообслуживает покупателя, который уже стоит у окна.
    private void StartFinishing()
    {
        finishing = true;
        finishTimer = 0f;
        remindTimer = 5f;

        // Новые покупатели не приходят, а текущего можно спокойно обслужить.
        if (CustomerManager.Instance != null) CustomerManager.Instance.StopSpawning();

        Say("Смена закончилась. Дообслужите последнего покупателя.");
    }

    /// <summary>Успешная продажа обычного заказа.</summary>
    public void NotifyServed()
    {
        ServedCount++;

        if (ServedCount == 2) Say(Phrase(normalPhrases, 0));
        else if (ServedCount == 4) Say(Phrase(normalPhrases, 1));
    }

    /// <summary>Ошибка игрока (потеря жизни).</summary>
    public void NotifyMistake()
    {
        Mistakes++;
    }

    /// <summary>Странный покупатель подошёл к окну.</summary>
    public void NotifyStrangeArrived()
    {
        if (Random.value <= ChanceForPhase(strangePhraseChance)) SayRandomStrange();
    }

    /// <summary>Странного покупателя прогнали закрытым окном — это правильный поступок.</summary>
    public void NotifyStrangeDismissed()
    {
        if (Phase >= 1 && Random.value <= 0.5f) SayRandomStrange();
    }

    /// <summary>Сказать случайную реплику странного покупателя.</summary>
    public void SayRandomStrange()
    {
        if (strangePhrases == null || strangePhrases.Length == 0) return;

        Say(strangePhrases[Random.Range(0, strangePhrases.Length)]);
    }

    /// <summary>Показать реплику в HUD.</summary>
    public void Say(string phrase)
    {
        if (speech != null) speech.Show(phrase);
    }

    /// <summary>Вернуться в меню (кнопка на панели итогов).</summary>
    public void GoToMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }

    /// <summary>Выйти из игры (кнопка на панели итогов).</summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Запустить затычку финальной катсцены и затем показать статистику.
    /// Вызывается клавишей O; если смена ещё идёт — сначала завершает её.
    /// </summary>
    public void PlayCutscene()
    {
        if (!ended)
        {
            EndShift(true, "СМЕНА ЗАВЕРШЕНА");
            return;
        }

        // Смена уже завершена — проигрываем катсцену заново и возвращаемся к статистике.
        if (finalCutscene == null)
        {
            ShowStats();
            return;
        }

        if (endPanel != null) endPanel.SetActive(false);

        finalCutscene.Finished -= OnCutsceneFinished;
        finalCutscene.Finished += OnCutsceneFinished;
        finalCutscene.Play();
    }

    private void EndShift(bool won, string title)
    {
        ended = true;
        ShiftOver = true;
        ShiftWon = won;
        endTitle = title;

        Debug.Log("[Смена] " + title + " отработано=" + FormatTime(TimeWorked) + " обслужено=" + ServedCount + " ошибок=" + Mistakes);

        // Победа: сначала финальная катсцена, потом статистика.
        if (won && finalCutscene != null)
        {
            finalCutscene.Finished -= OnCutsceneFinished;
            finalCutscene.Finished += OnCutsceneFinished;
            finalCutscene.Play();
            return;
        }

        ShowStats();
    }

    private void OnCutsceneFinished()
    {
        ShowStats();
    }

    private void ShowStats()
    {
        if (endPanel != null) endPanel.SetActive(true);
        if (endTitleText != null) endTitleText.text = endTitle;

        int lives = GameManager.Instance != null ? GameManager.Instance.Lives : 0;

        if (endStatsText != null)
        {
            endStatsText.text =
                $"Отработано: {FormatTime(TimeWorked)}\n" +
                $"Обслужено заказов: {ServedCount}\n" +
                $"Ошибок: {Mistakes}\n" +
                $"Осталось жизней: {lives}";
        }

        if (endPhraseText != null)
        {
            endPhraseText.text = ShiftWon
                ? "«Спасибо. Ты хорошо нас научил»"
                : "«Некоторым нужно больше попыток»";
        }
    }

    private int EvaluatePhase(float time)
    {
        if (config != null) return config.PhaseIndex(time);

        if (phaseEnds == null || phaseEnds.Length == 0) return 0;

        for (int i = 0; i < phaseEnds.Length; i++)
        {
            if (time < phaseEnds[i]) return i;
        }

        return phaseEnds.Length;
    }

    private float ChanceForPhase(float[] chances)
    {
        if (config != null)
        {
            ShiftPhase phase = config.PhaseAt(TimeWorked);
            if (phase != null) return phase.phraseChance;
        }

        if (chances == null || chances.Length == 0) return 0f;

        int index = Mathf.Clamp(Phase, 0, chances.Length - 1);
        return chances[index];
    }

    private static string Phrase(string[] phrases, int index)
    {
        if (phrases == null || index < 0 || index >= phrases.Length) return null;

        return phrases[index];
    }

    private void UpdateShiftText()
    {
        if (shiftText == null) return;

        // Таймер смены идёт нарастанием: 00:00 → 09:00.
        shiftText.text = $"Смена: {FormatTime(TimeWorked)}";
    }

    private static string FormatTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);

        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);

        return $"{minutes:00}:{secs:00}";
    }
}
