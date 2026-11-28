using UnityEngine;

/// <summary>
/// Окно приёма заказов. Створка ездит вверх-вниз:
/// открыта — створка поднята над окном, закрыта — створка перекрывает окно.
/// Клик по створке переключает состояние.
/// </summary>
public class ServiceWindow : MonoBehaviour
{
    [Tooltip("Подвижная створка.")]
    [SerializeField] private Transform shutter;

    [Tooltip("Локальная высота створки в открытом состоянии (поднята).")]
    [SerializeField] private float openY = 2.85f;

    [Tooltip("Локальная высота створки в закрытом состоянии (перекрывает окно).")]
    [SerializeField] private float closedY = 1.6f;

    [Tooltip("Скорость движения створки, м/с.")]
    [SerializeField, Min(0.1f)] private float speed = 2.5f;

    /// <summary>true — окно открыто.</summary>
    public bool IsOpen { get; private set; } = true;

    /// <summary>Открыть/закрыть окно.</summary>
    public void Toggle()
    {
        IsOpen = !IsOpen;
        Debug.Log("[Окно] " + (IsOpen ? "открыто" : "закрыто"));
    }

    private void Update()
    {
        if (shutter == null) return;

        Vector3 position = shutter.localPosition;
        float target = IsOpen ? openY : closedY;
        float y = Mathf.MoveTowards(position.y, target, speed * Time.deltaTime);

        shutter.localPosition = new Vector3(position.x, y, position.z);
    }
}
