using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD «Ночная касса»: выручка, лампы жизней, время смены и полоса фаз.
/// Только отображение — значения берутся из GameManager и ShiftManager,
/// поэтому логика игры не меняется.
/// </summary>
public class HudView : MonoBehaviour
{
    [Header("Тексты")]
    [Tooltip("Сумма выручки.")]
    [SerializeField] private TMP_Text moneyText;

    [Tooltip("Время смены.")]
    [SerializeField] private TMP_Text shiftText;

    [Tooltip("Подпись текущей фазы.")]
    [SerializeField] private TMP_Text phaseLabel;

    [Header("Жизни")]
    [Tooltip("Лампы жизней: горят по числу оставшихся.")]
    [SerializeField] private Image[] lamps = new Image[0];

    [Header("Фазы")]
    [Tooltip("Сегменты полосы фаз.")]
    [SerializeField] private Image[] phaseSegments = new Image[0];

    [Header("Цвета")]
    [SerializeField] private Color lampAlive = new Color(0.94f, 0.71f, 0.35f, 1f);
    [SerializeField] private Color lampLast = new Color(0.89f, 0.34f, 0.30f, 1f);
    [SerializeField] private Color lampLost = new Color(0.16f, 0.19f, 0.25f, 0.45f);

    [SerializeField] private Color phaseOn = new Color(0.94f, 0.71f, 0.35f, 1f);
    [SerializeField] private Color phaseOff = new Color(0.16f, 0.19f, 0.25f, 0.55f);

    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    private void LateUpdate()
    {
        GameManager game = GameManager.Instance;
        ShiftManager shift = ShiftManager.Instance;

        if (moneyText != null && game != null)
            moneyText.text = string.Format(Ru, "{0:N0} ₽", game.Money);

        if (shiftText != null && shift != null)
            shiftText.text = FormatTime(shift.TimeWorked);

        UpdateLamps(game);
        UpdatePhase(shift);
    }

    private void UpdateLamps(GameManager game)
    {
        if (lamps == null) return;

        int lives = game != null ? game.Lives : 0;

        for (int i = 0; i < lamps.Length; i++)
        {
            if (lamps[i] == null) continue;

            bool alive = i < lives;
            lamps[i].color = alive ? (lives == 1 ? lampLast : lampAlive) : lampLost;
        }
    }

    private void UpdatePhase(ShiftManager shift)
    {
        int phase = shift != null ? shift.Phase : 0;

        if (phaseLabel != null)
            phaseLabel.text = "ФАЗА " + (phase + 1);

        if (phaseSegments == null) return;

        // Текущий сегмент мягко пульсирует, пройденные горят ровно.
        float pulse = Mathf.Lerp(0.55f, 1f, Mathf.PingPong(Time.unscaledTime * 0.7f, 1f));

        for (int i = 0; i < phaseSegments.Length; i++)
        {
            if (phaseSegments[i] == null) continue;

            if (i < phase)
            {
                phaseSegments[i].color = phaseOn;
            }
            else if (i == phase)
            {
                Color color = phaseOn;
                color.a = pulse;
                phaseSegments[i].color = color;
            }
            else
            {
                phaseSegments[i].color = phaseOff;
            }
        }
    }

    private static string FormatTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);

        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);

        return minutes.ToString("00") + ":" + secs.ToString("00");
    }
}
