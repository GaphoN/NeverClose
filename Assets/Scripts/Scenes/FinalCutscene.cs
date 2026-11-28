using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Финальная катсцена. Играет после конца смены (когда игрок уже никого
/// не обслуживает) и до экрана статистики:
///   1) камера наводится на экран заказов покупателей, там появляется текст;
///   2) камера возвращается к окну;
///   3) к окну подходит странный покупатель (высокая женщина);
///   4) окно закрывается само, камера отъезжает назад;
///   5) затворка окна бросается на игрока;
///   6) резко появляется логотип игры;
///   7) через несколько секунд — экран статистики.
/// Управление игрока на время катсцены выключается.
/// </summary>
public class FinalCutscene : MonoBehaviour
{
    [Header("Камера")]
    [Tooltip("Камера игрока. Пусто — Camera.main.")]
    [SerializeField] private Transform cameraTransform;

    [Tooltip("Точка, на которую камера смотрит в начале: экран заказов.")]
    [SerializeField] private Transform orderScreenLookPoint;

    [Tooltip("Точка, к которой камера возвращается: окно приёма.")]
    [SerializeField] private Transform windowLookPoint;

    [Header("Экран заказов")]
    [Tooltip("Текст на экране заказов покупателей.")]
    [SerializeField] private TMP_Text orderScreenText;

    [Tooltip("Строки, которые появляются на экране по очереди.")]
    [SerializeField] private string[] orderScreenLines =
    {
        "Смена завершена.",
        "Остался последний покупатель."
    };

    [Tooltip("Через сколько секунд показывать следующую строку.")]
    [SerializeField, Min(0.2f)] private float lineTime = 3f;

    [Tooltip("Цвет последней строки.")]
    [SerializeField] private Color lastLineColor = new Color(0.95f, 0.25f, 0.20f);

    [Header("Затемнение и логотип")]
    [Tooltip("Чёрный экран поверх всего.")]
    [SerializeField] private Image fadeScreen;

    [Tooltip("Логотип игры.")]
    [SerializeField] private Image logoScreen;

    [Tooltip("Сколько секунд держать логотип.")]
    [SerializeField, Min(0.5f)] private float logoTime = 4f;

    [Header("Покупатель")]
    [Tooltip("Странный покупатель, который подойдёт к окну.")]
    [SerializeField] private Customer strangePrefab;

    [Tooltip("Точка появления покупателя.")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Точка у окна, где покупатель стоит.")]
    [SerializeField] private Transform windowPoint;

    [Tooltip("Скорость ходьбы, м/с.")]
    [SerializeField, Min(0.5f)] private float walkSpeed = 2.5f;

    [Header("Окно и управление")]
    [SerializeField] private ServiceWindow window;

    [Tooltip("Затворка окна — она бросается на игрока. Пусто — берётся из окна.")]
    [SerializeField] private Transform shutter;

    [SerializeField] private RotateCamera rotateCamera;
    [SerializeField] private MarketInteraction interaction;
    [SerializeField] private WindowTimer patienceTimer;

    [Tooltip("Что скрыть на время катсцены (кнопки поворота камеры и т.п.).")]
    [SerializeField] private GameObject[] hideDuringCutscene;

    [Tooltip("Весь интерфейс игры: на время катсцены он скрывается целиком.")]
    [SerializeField] private GameObject hudRoot;

    [Header("Тайминги")]
    [Tooltip("Сколько секунд поворачивать камеру.")]
    [SerializeField, Min(0.1f)] private float turnTime = 2.2f;

    [Tooltip("Пауза после подхода покупателя перед закрытием окна.")]
    [SerializeField, Min(0f)] private float beforeWindowClose = 2f;

    [Tooltip("Сколько ждать, пока створка окна опустится.")]
    [SerializeField, Min(0f)] private float windowClosingTime = 1.6f;

    [Tooltip("На сколько метров камера отъезжает назад, когда окно закрылось.")]
    [SerializeField, Min(0f)] private float pushBackDistance = 0.9f;

    [Tooltip("Сколько секунд камера отъезжает назад.")]
    [SerializeField, Min(0.1f)] private float pushBackTime = 1.8f;

    [Tooltip("Пауза перед броском затворки.")]
    [SerializeField, Min(0f)] private float beforeJump = 0.9f;

    [Tooltip("Сколько летит затворка до игрока.")]
    [SerializeField, Min(0.05f)] private float jumpTime = 0.55f;

    /// <summary>Катсцена закончилась — можно показывать статистику.</summary>
    public event Action Finished;

    private bool running;

    private Customer strange;
    private Vector3 shutterPosition;
    private Quaternion shutterRotation;
    private Vector3 shutterScale;

    /// <summary>Запустить катсцену.</summary>
    public void Play()
    {
        if (running) return;

        running = true;
        gameObject.SetActive(true);

        if (fadeScreen != null)
        {
            SetAlpha(fadeScreen, 0f);
            fadeScreen.gameObject.SetActive(true);
        }

        if (logoScreen != null) logoScreen.gameObject.SetActive(false);

        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (shutter == null && window != null) shutter = window.Shutter;

        // Управление игрока на время катсцены выключаем.
        if (rotateCamera != null) rotateCamera.enabled = false;
        if (interaction != null) interaction.enabled = false;
        if (patienceTimer != null) patienceTimer.SetVisible(false);

        // Интерфейс на время катсцены убираем совсем, чтобы ничего не мешало.
        if (hudRoot != null) hudRoot.SetActive(false);

        if (hideDuringCutscene != null)
        {
            foreach (GameObject item in hideDuringCutscene)
                if (item != null) item.SetActive(false);
        }

        // Перед катсценой окно обязательно открыто. Если оно было закрыто —
        // открываем его и ждём, пока створка доедет, и только тогда начинаем.
        if (window != null)
        {
            window.enabled = true;

            if (!window.IsOpen)
            {
                window.Open();

                while (window.IsShutterMoving) yield return null;
            }
        }

        // Положение створки запоминаем уже в открытом состоянии, чтобы
        // после катсцены сцена корректно восстановилась.
        if (shutter != null)
        {
            shutterPosition = shutter.position;
            shutterRotation = shutter.rotation;
            shutterScale = shutter.localScale;
        }

        // 1. Камера наводится на экран заказов покупателей.
        yield return TurnTo(orderScreenLookPoint, turnTime);

        // 2. На экране появляется текст.
        for (int i = 0; i < orderScreenLines.Length; i++)
        {
            ShowLine(i);
            yield return new WaitForSeconds(lineTime);
        }

        // 3. Камера возвращается к окну.
        yield return TurnTo(windowLookPoint, turnTime);

        // 4. К окну подходит странный покупатель.
        strange = SpawnStrange();

        if (strange != null)
        {
            yield return strange.WalkTo(windowPoint.position, walkSpeed);

            strange.transform.rotation = Quaternion.LookRotation(Vector3.back);
            strange.SetWindowPose(true);
        }

        yield return new WaitForSeconds(beforeWindowClose);

        // 5. Окно закрывается само.
        if (window != null && window.IsOpen) window.Toggle();

        yield return new WaitForSeconds(windowClosingTime);

        // Странный покупатель стучит по уже закрытому окну.
        yield return new WaitForSeconds(0.4f);
        if (SoundManager.Instance != null) SoundManager.Instance.PlayKnockOnWindow();

        // Камера отъезжает назад — от окна.
        yield return PushBack(pushBackDistance, pushBackTime);

        yield return new WaitForSeconds(beforeJump);

        // 6. Затворка окна бросается на игрока.
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySuddenAppearance();
            SoundManager.Instance.PlayFlyWindow();
        }

        yield return ShutterJump();

        // 7. Резко появляется логотип игры.
        SetAlpha(fadeScreen, 1f);

        if (logoScreen != null)
        {
            logoScreen.gameObject.SetActive(true);
            logoScreen.transform.localScale = Vector3.one * 1.08f;
        }

        yield return new WaitForSeconds(0.08f);

        yield return LogoPop();

        yield return new WaitForSeconds(logoTime);

        // 8. Экран статистики.
        RestoreScene();

        running = false;
        Finished?.Invoke();
    }

    // Возвращаем всё, что двигали, чтобы сцену можно было проиграть заново.
    private void RestoreScene()
    {
        if (logoScreen != null) logoScreen.gameObject.SetActive(false);
        if (fadeScreen != null) fadeScreen.gameObject.SetActive(false);

        if (shutter != null)
        {
            shutter.position = shutterPosition;
            shutter.rotation = shutterRotation;
            shutter.localScale = shutterScale;
        }

        if (window != null) window.enabled = true;

        if (strange != null)
        {
            Destroy(strange.gameObject);
            strange = null;
        }

        if (hideDuringCutscene != null)
        {
            foreach (GameObject item in hideDuringCutscene)
                if (item != null) item.SetActive(true);
        }

        // Интерфейс возвращаем перед показом статистики.
        if (hudRoot != null) hudRoot.SetActive(true);
    }

    // Плавный поворот камеры на точку.
    private IEnumerator TurnTo(Transform point, float duration)
    {
        if (point == null || cameraTransform == null) yield break;

        Quaternion from = cameraTransform.rotation;
        Vector3 direction = point.position - cameraTransform.position;
        if (direction.sqrMagnitude < 0.001f) yield break;

        Quaternion to = Quaternion.LookRotation(direction);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, duration);
            cameraTransform.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        cameraTransform.rotation = to;
    }

    // Камера отъезжает назад по своей оси взгляда (окно остаётся в центре).
    private IEnumerator PushBack(float distance, float duration)
    {
        if (cameraTransform == null || distance <= 0f) yield break;

        Vector3 start = cameraTransform.position;
        Vector3 end = start - cameraTransform.forward * distance;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, duration);
            cameraTransform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        cameraTransform.position = end;
    }

    // Затворка летит в камеру игрока.
    private IEnumerator ShutterJump()
    {
        if (shutter == null || cameraTransform == null) yield break;

        // Окно больше не двигает створку — ведём её сами.
        if (window != null) window.enabled = false;

        Vector3 start = shutter.position;
        Vector3 end = cameraTransform.position + cameraTransform.forward * 0.35f;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, jumpTime);
            float e = Mathf.Clamp01(t * t);

            shutter.position = Vector3.Lerp(start, end, e);
            shutter.localScale = Vector3.Lerp(shutterScale, shutterScale * 1.15f, e);

            yield return null;
        }
    }

    // Логотип чуть «пружинит» при появлении.
    private IEnumerator LogoPop()
    {
        if (logoScreen == null) yield break;

        float t = 0f;
        const float duration = 0.25f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float scale = Mathf.Lerp(1.08f, 1f, Mathf.Clamp01(t));
            logoScreen.transform.localScale = Vector3.one * scale;
            yield return null;
        }

        logoScreen.transform.localScale = Vector3.one;
    }

    private void ShowLine(int index)
    {
        if (orderScreenText == null) return;
        if (orderScreenLines == null || index >= orderScreenLines.Length) return;

        orderScreenText.text = orderScreenLines[index];
        orderScreenText.color = index == orderScreenLines.Length - 1 ? lastLineColor : Color.white;
    }

    private Customer SpawnStrange()
    {
        if (strangePrefab == null) return null;

        Vector3 spawn = spawnPoint != null ? spawnPoint.position : new Vector3(2.5f, 1f, 9f);
        Vector3 target = windowPoint != null ? windowPoint.position : new Vector3(0f, 1f, 5.6f);

        Vector3 look = target - spawn;
        look.y = 0f;

        Customer customer = Instantiate(strangePrefab, spawn,
            look.sqrMagnitude > 0.001f ? Quaternion.LookRotation(look) : Quaternion.identity);

        customer.Setup(null, null);
        customer.SetPatience(100000f);

        return customer;
    }

    private static void SetAlpha(Image image, float alpha)
    {
        if (image == null) return;

        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }
}
