using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Смена: 9 минут, три фазы сложности, реплики покупателей и итоги.
/// Фаза 0 — привыкание, фаза 1 — сомнения, фаза 2 — развязка.
/// </summary>
public class ShiftManager : MonoBehaviour
{
    /// <summary>Единственный экземпляр для других скриптов.</summary>
    public static ShiftManager Instance { get; private set; }

    [Header("Смена")]
    [Tooltip("Длительность смены в секундах (9 минут = 540).")]
    [SerializeField, Min(30f)] private float shiftDuration = 540f;

    [Tooltip("Концы фаз в секундах от начала (180 и 360 = 3 и 6 минут).")]
    [SerializeField] private float[] phaseEnds = { 180f, 360f };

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

    [Tooltip("Кнопки на панели итогов.")]
    [SerializeField] private Button menuButton;
    [SerializeField] private Button quitButton;

    [Tooltip("Заглушка финальной катсцены (показывается перед статистикой).")]
    [SerializeField] private PlaceholderPanel cutscenePanel;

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
    private string endTitle = "СМЕНА ЗАВЕРШЕНА";

    // Длительность смены: из конфига, иначе — своя.
    private float Duration => config != null ? config.shiftDuration : shiftDuration;

    private void Awake()
    {
        Instance = this;
        TimeLeft = Duration;
        TimeWorked = 0f;

        if (endPanel != null) endPanel.SetActive(false);
        if (speech != null) speech.Clear();
        UpdateShiftText();

        if (menuButton != null) menuButton.onClick.AddListener(GoToMenu);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
    }

    private void Update()
    {
        // O — сразу проиграть затычку финальной катсцены и перейти к статистике.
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

        TimeWorked += Time.deltaTime;
        TimeLeft = Mathf.Max(0f, Duration - TimeWorked);
        Phase = EvaluatePhase(TimeWorked);
        UpdateShiftText();

        // Победа — доработали до конца.
        if (TimeLeft <= 0f) EndShift(true, "СМЕНА ЗАВЕРШЕНА");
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

        // Смена уже завершена — проигрываем затычку заново и возвращаемся к статистике.
        if (cutscenePanel == null)
        {
            ShowStats();
            return;
        }

        if (endPanel != null) endPanel.SetActive(false);

        cutscenePanel.Finished -= OnCutsceneFinished;
        cutscenePanel.Finished += OnCutsceneFinished;
        cutscenePanel.Play("ФИНАЛЬНАЯ КАТСЦЕНА");
    }

    private void EndShift(bool won, string title)
    {
        ended = true;
        ShiftOver = true;
        ShiftWon = won;
        endTitle = title;

        Debug.Log("[Смена] " + title + " отработано=" + FormatTime(TimeWorked) + " обслужено=" + ServedCount + " ошибок=" + Mistakes);

        // Победа: сначала затычка финальной катсцены, потом статистика.
        if (won && cutscenePanel != null)
        {
            cutscenePanel.Finished -= OnCutsceneFinished;
            cutscenePanel.Finished += OnCutsceneFinished;
            cutscenePanel.Play("ФИНАЛЬНАЯ КАТСЦЕНА");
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
