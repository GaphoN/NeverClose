using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Главное меню: кнопки «Начать» и «Выйти».
/// «Начать» открывает панель с инструкцией, оттуда — переход в смену.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Кнопки")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button beginShiftButton;

    [Tooltip("Панель с инструкцией для сотрудника (изначально скрыта).")]
    [SerializeField] private GameObject instructionPanel;

    [Tooltip("Сцена обучения (загружается после инструкции).")]
    [SerializeField] private string tutorialSceneName = "Tutorial";

    [Tooltip("Имя сцены со сменой.")]
    [SerializeField] private string shiftSceneName = "SampleScene";

    private void Awake()
    {
        if (instructionPanel != null) instructionPanel.SetActive(false);

        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        if (beginShiftButton != null) beginShiftButton.onClick.AddListener(OnBeginShiftClicked);
    }

    /// <summary>Кнопка «Начать» — показываем инструкцию.</summary>
    public void OnStartClicked()
    {
        if (instructionPanel != null) instructionPanel.SetActive(true);
    }

    /// <summary>Кнопка «Начать смену» на панели инструкции — сначала сцена обучения.</summary>
    public void OnBeginShiftClicked()
    {
        if (instructionPanel != null) instructionPanel.SetActive(false);

        SceneManager.LoadScene(tutorialSceneName);
    }

    /// <summary>Кнопка «Выйти».</summary>
    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
