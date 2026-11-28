using TMPro;
using UnityEngine;

/// <summary>
/// Строка реплик покупателей в HUD: показывает фразу и прячет её через время.
/// </summary>
public class SpeechDisplay : MonoBehaviour
{
    [Tooltip("Текст реплики.")]
    [SerializeField] private TMP_Text text;

    [Tooltip("Сколько секунд держать фразу.")]
    [SerializeField, Min(0.5f)] private float showTime = 6f;

    private float timer;

    private void Awake()
    {
        if (text != null) text.text = string.Empty;
    }

    /// <summary>Показать фразу.</summary>
    public void Show(string phrase)
    {
        if (text == null || string.IsNullOrWhiteSpace(phrase)) return;

        text.text = phrase;
        timer = showTime;
    }

    /// <summary>Спрятать сразу.</summary>
    public void Clear()
    {
        timer = 0f;
        if (text != null) text.text = string.Empty;
    }

    private void Update()
    {
        if (text == null || timer <= 0f) return;

        timer -= Time.deltaTime;

        if (timer <= 0f) text.text = string.Empty;
    }
}
