using System;
using UnityEngine;

/// <summary>
/// Единая конфигурация игры: длительность смены, фазы сложности, экономика,
/// поведение покупателей и помех монитора.
/// Создаётся как ассет (Assets/Config/GameConfig.asset) и назначается в компоненты.
/// Если конфиг не назначен, компоненты используют свои значения из инспектора.
/// </summary>
[CreateAssetMenu(menuName = "NeverClose/Game Config", fileName = "GameConfig")]
public class GameConfig : ScriptableObject
{
    [Header("Смена")]
    [Tooltip("Длительность смены в секундах (12 минут = 720).")]
    [Min(30f)] public float shiftDuration = 720f;

    [Tooltip("Фазы сложности: время конца, шансы и задержки по фазам.")]
    public ShiftPhase[] phases;

    [Header("Экономика")]
    [Min(0f)] public float startingMoney = 100f;
    [Min(1)] public int startingLives = 3;

    [Header("Покупатели")]
    [Tooltip("Сколько секунд покупатель готов ждать заказ.")]
    [Min(1f)] public float patienceSeconds = 30f;
    [Min(0.2f)] public float walkSpeed = 2.5f;
    [Min(0f)] public float spawnDelay = 1.5f;
    [Min(0f)] public float extraRandomDelay = 1.5f;
    [Min(0f)] public float leaveWhenClosedDelay = 3f;

    [Header("Монитор")]
    [Min(0.5f)] public float repairTime = 4f;
    [Min(1f)] public float firstEventDelay = 70f;

    /// <summary>Индекс фазы по времени смены.</summary>
    public int PhaseIndex(float time)
    {
        if (phases == null || phases.Length == 0) return 0;

        for (int i = 0; i < phases.Length; i++)
        {
            if (phases[i] != null && time < phases[i].endTime) return i;
        }

        return phases.Length - 1;
    }

    /// <summary>Фаза по времени смены. null — фаз нет.</summary>
    public ShiftPhase PhaseAt(float time)
    {
        return PhaseByIndex(PhaseIndex(time));
    }

    /// <summary>Фаза по индексу (безопасно при выходе за границы).</summary>
    public ShiftPhase PhaseByIndex(int index)
    {
        if (phases == null || phases.Length == 0) return null;
        return phases[Mathf.Clamp(index, 0, phases.Length - 1)];
    }

    // Приводим данные в порядок, чтобы битый конфиг не ломал игру.
    private void OnValidate()
    {
        shiftDuration = Mathf.Max(30f, shiftDuration);
        startingLives = Mathf.Max(1, startingLives);
        patienceSeconds = Mathf.Max(1f, patienceSeconds);

        if (phases == null) return;

        float previousEnd = 0f;

        for (int i = 0; i < phases.Length; i++)
        {
            ShiftPhase phase = phases[i];
            if (phase == null) continue;

            phase.endTime = Mathf.Max(previousEnd + 1f, phase.endTime);
            phase.strangeChance = Mathf.Clamp01(phase.strangeChance);
            phase.phraseChance = Mathf.Clamp01(phase.phraseChance);

            if (phase.monitorDelay.x > phase.monitorDelay.y)
                phase.monitorDelay = new Vector2(phase.monitorDelay.y, phase.monitorDelay.x);

            phase.monitorDelay.x = Mathf.Max(1f, phase.monitorDelay.x);
            previousEnd = phase.endTime;
        }
    }
}

/// <summary>Одна фаза смены: конец фазы, шансы и интервалы.</summary>
[Serializable]
public class ShiftPhase
{
    [Tooltip("Время окончания фазы от начала смены, сек.")]
    public float endTime = 180f;

    [Tooltip("Шанс странного заказа.")]
    [Range(0f, 1f)] public float strangeChance = 0.15f;

    [Tooltip("Шанс, что странный покупатель заговорит.")]
    [Range(0f, 1f)] public float phraseChance = 0.35f;

    [Tooltip("Интервал между поломками монитора (мин, макс), сек.")]
    public Vector2 monitorDelay = new Vector2(80f, 150f);
}
