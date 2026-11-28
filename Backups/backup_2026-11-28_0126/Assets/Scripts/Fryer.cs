using UnityEngine;

/// <summary>
/// Фритюрница: держит до 3 корн-догов и жарит их.
/// Над каждым местом есть индикатор: сырой, готовый, пережаренный.
/// </summary>
public class Fryer : MonoBehaviour
{
    [Tooltip("Точки, где стоят корн-доги.")]
    [SerializeField] private Transform[] slots;

    [Tooltip("Индикаторы над местами (в том же порядке, что и slots).")]
    [SerializeField] private Renderer[] lamps;

    [Header("Звук")]
    [Tooltip("Источник звука жарки (циклический).")]
    [SerializeField] private AudioSource fryingSource;

    [Tooltip("Клип жарки.")]
    [SerializeField] private AudioClip fryingClip;

    [SerializeField, Range(0f, 1f)] private float fryingVolume = 0.7f;

    [Header("Цвета индикаторов")]
    [SerializeField] private Color idleColor = new Color(0.22f, 0.22f, 0.24f);
    [SerializeField] private Color rawColor = new Color(0.80f, 0.88f, 1.00f);
    [SerializeField] private Color readyColor = new Color(0.20f, 0.90f, 0.35f);
    [SerializeField] private Color burntColor = new Color(0.75f, 0.10f, 0.05f);

    /// <summary>Сколько корн-догов помещается одновременно.</summary>
    public int Capacity => slots != null ? slots.Length : 0;

    /// <summary>Сколько мест свободно.</summary>
    public int FreeCount
    {
        get
        {
            int free = 0;
            for (int i = 0; i < Capacity; i++)
            {
                if (FindInSlot(i) == null) free++;
            }
            return free;
        }
    }

    /// <summary>
    /// Найти свободное место под корн-дог. false — фритюрница полна.
    /// </summary>
    public bool TryAdd(CornDog dog, out Vector3 position)
    {
        position = default;
        if (dog == null) return false;

        for (int i = 0; i < Capacity; i++)
        {
            if (FindInSlot(i) != null) continue;

            position = slots[i].position;
            dog.ResetCook();
            return true;
        }

        return false;
    }

    /// <summary>Продвинуть готовку всех корн-догов и обновить индикаторы.</summary>
    public void Tick(float deltaTime)
    {
        bool frying = false;

        for (int i = 0; i < Capacity; i++)
        {
            CornDog dog = FindInSlot(i);

            if (dog == null)
            {
                SetLamp(i, idleColor);
                continue;
            }

            frying = true;
            dog.AdvanceCook(deltaTime);

            Color color = dog.State == CornDogState.Ready ? readyColor
                : dog.State == CornDogState.Burnt ? burntColor
                : rawColor;

            SetLamp(i, color);
        }

        // Звук жарки — только пока во фритюре что-то есть.
        UpdateFryingSound(frying);
    }

    private void UpdateFryingSound(bool frying)
    {
        if (fryingSource == null || fryingClip == null) return;

        if (frying)
        {
            if (fryingSource.isPlaying) return;

            fryingSource.clip = fryingClip;
            fryingSource.loop = true;
            fryingSource.volume = fryingVolume;
            fryingSource.Play();
        }
        else if (fryingSource.isPlaying)
        {
            fryingSource.Stop();
        }
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    private void SetLamp(int index, Color color)
    {
        if (lamps == null || index >= lamps.Length || lamps[index] == null) return;

        Material material = lamps[index].material;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else material.color = color;
    }

    // Ищем корн-дог, стоящий в указанном месте.
    private CornDog FindInSlot(int index)
    {
        if (slots == null || index >= slots.Length || slots[index] == null) return null;

        Vector3 slot = slots[index].position;

        foreach (Transform child in transform)
        {
            CornDog dog = child.GetComponent<CornDog>();
            if (dog == null) continue;

            if ((dog.transform.position - slot).sqrMagnitude < 0.01f) return dog;
        }

        return null;
    }
}
