using UnityEngine;

/// <summary>
/// Звуки игры: клик, добавление в корзину, касса.
/// Звук фритюра живёт отдельно — на самой фритюрнице (только пока жарим).
/// </summary>
public class SoundManager : MonoBehaviour
{
    /// <summary>Единственный экземпляр, к нему обращаются другие скрипты.</summary>
    public static SoundManager Instance { get; private set; }

    [Header("Звуки")]
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip addToBasketClip;
    [SerializeField] private AudioClip cashRegisterClip;

    [Tooltip("Звук резкого появления покупателя.")]
    [SerializeField] private AudioClip suddenAppearanceClip;

    [Tooltip("Звук помех монитора (играет, пока монитор сломан).")]
    [SerializeField] private AudioClip monitorNoiseClip;

    [Tooltip("Стук по окну в финальной катсцене.")]
    [SerializeField] private AudioClip knockOnWindowClip;

    [Tooltip("Звук выбитого окна, которое летит в игрока.")]
    [SerializeField] private AudioClip flyWindowClip;

    [Header("Настройки")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

    [Tooltip("Скорость звука кассы: больше 1 — быстрее.")]
    [SerializeField, Range(0.5f, 2f)] private float registerPitch = 1.2f;

    private AudioSource clickSource;
    private AudioSource basketSource;
    private AudioSource registerSource;
    private AudioSource suddenSource;
    private AudioSource noiseSource;
    private AudioSource knockSource;
    private AudioSource flySource;

    private void Awake()
    {
        Instance = this;

        clickSource = CreateSource(1f);
        basketSource = CreateSource(1f);
        registerSource = CreateSource(registerPitch);
        suddenSource = CreateSource(1f);
        knockSource = CreateSource(1f);
        flySource = CreateSource(1f);

        noiseSource = CreateSource(1f);
        noiseSource.loop = true;
    }

    /// <summary>Звук клика мышью.</summary>
    public void PlayClick()
    {
        Play(clickSource, clickClip);
    }

    /// <summary>Звук добавления товара в корзину.</summary>
    public void PlayAddToBasket()
    {
        Play(basketSource, addToBasketClip);
    }

    /// <summary>Звук кассы (ускоренный).</summary>
    public void PlayCashRegister()
    {
        Play(registerSource, cashRegisterClip);
    }

    /// <summary>Звук резкого появления покупателя.</summary>
    public void PlaySuddenAppearance()
    {
        Play(suddenSource, suddenAppearanceClip);
    }

    /// <summary>Стук по закрытому окну.</summary>
    public void PlayKnockOnWindow()
    {
        Play(knockSource, knockOnWindowClip);
    }

    /// <summary>Звук выбитого окна, которое летит в игрока.</summary>
    public void PlayFlyWindow()
    {
        Play(flySource, flyWindowClip);
    }

    /// <summary>Помехи монитора: зацикленный звук, пока монитор сломан.</summary>
    public void PlayMonitorNoise()
    {
        if (noiseSource == null || monitorNoiseClip == null) return;
        if (noiseSource.isPlaying) return;

        noiseSource.clip = monitorNoiseClip;
        noiseSource.loop = true;
        noiseSource.Play();
    }

    /// <summary>Остановить звук помех.</summary>
    public void StopMonitorNoise()
    {
        if (noiseSource != null && noiseSource.isPlaying) noiseSource.Stop();
    }

    private AudioSource CreateSource(float pitch)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.pitch = pitch;
        source.volume = volume;
        return source;
    }

    private static void Play(AudioSource source, AudioClip clip)
    {
        if (source == null || clip == null) return;

        source.PlayOneShot(clip);
    }
}
