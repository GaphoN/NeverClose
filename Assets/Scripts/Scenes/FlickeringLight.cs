using UnityEngine;

/// <summary>
/// Мигание источника света: длинные ровные паузы и короткие «провалы» яркости.
/// Нужно для атмосферы — лампа на потолке время от времени дёргается.
/// </summary>
[RequireComponent(typeof(Light))]
public class FlickeringLight : MonoBehaviour
{
    [Tooltip("До какой доли от обычной яркости проваливается свет.")]
    [SerializeField, Range(0.05f, 1f)] private float minIntensityFactor = 0.25f;

    [Tooltip("Минимальная пауза между миганиями, сек.")]
    [SerializeField, Min(0.1f)] private float minDelay = 3f;

    [Tooltip("Максимальная пауза между миганиями, сек.")]
    [SerializeField, Min(0.1f)] private float maxDelay = 11f;

    [Tooltip("Длительность вспышки мигания, сек.")]
    [SerializeField, Min(0.02f)] private float flickerDuration = 0.35f;

    [Tooltip("Скорость дрожания внутри вспышки.")]
    [SerializeField, Min(1f)] private float flickerSpeed = 22f;

    private Light source;
    private float baseIntensity;
    private float timer;
    private float nextEvent;

    private void Awake()
    {
        source = GetComponent<Light>();
        baseIntensity = source.intensity;
        nextEvent = Random.Range(minDelay, maxDelay);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer < nextEvent) return;

        float since = timer - nextEvent;
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0f);
        source.intensity = Mathf.Lerp(baseIntensity * minIntensityFactor, baseIntensity, noise);

        if (since < flickerDuration) return;

        source.intensity = baseIntensity;
        timer = 0f;
        nextEvent = Random.Range(minDelay, maxDelay);
    }
}
