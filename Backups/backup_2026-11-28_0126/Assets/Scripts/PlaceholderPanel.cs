using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Панель-заглушка: заголовок, надпись «будет реализовано позже» и таймер.
/// Через duration секунд прячется и сообщает об этом событием Finished.
/// </summary>
public class PlaceholderPanel : MonoBehaviour
{
    [Tooltip("Заголовок панели (Обучение, Финальная катсцена).")]
    [SerializeField] private TMP_Text titleText;

    [Tooltip("Поясняющая надпись.")]
    [SerializeField] private TMP_Text noteText;

    [Tooltip("Текст таймера.")]
    [SerializeField] private TMP_Text timerText;

    [Tooltip("Сколько секунд показывать панель.")]
    [SerializeField, Min(0.5f)] private float duration = 3f;

    /// <summary>Срабатывает, когда таймер закончился.</summary>
    public event Action Finished;

    private bool running;
    private float timeLeft;

    /// <summary>Показать заглушку и запустить таймер.</summary>
    public void Play(string title)
    {
        if (titleText != null) titleText.text = title;
        if (noteText != null) noteText.text = "будет реализовано позже";

        timeLeft = duration;
        running = true;
        gameObject.SetActive(true);
        UpdateTimer();

        Debug.Log("[Заглушка] " + title + " — будет реализовано позже (" + duration + " с)");
    }

    private void Update()
    {
        if (!running) return;

        timeLeft -= Time.deltaTime;
        UpdateTimer();

        if (timeLeft > 0f) return;

        running = false;
        gameObject.SetActive(false);
        Finished?.Invoke();
    }

    private void UpdateTimer()
    {
        if (timerText != null) timerText.text = Mathf.CeilToInt(Mathf.Max(0f, timeLeft)).ToString();
    }
}
