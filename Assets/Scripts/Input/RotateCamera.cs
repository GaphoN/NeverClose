using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Поворот камеры игрока по горизонтали.
/// Кнопки «&lt;» и «&gt;» крутят камеру шагами по 90°,
/// а зажатая правая кнопка мыши даёт свободный поворот движением мыши влево-вправо.
/// </summary>
public class RotateCamera : MonoBehaviour
{
    [Header("Настройки поворота")]
    [Tooltip("Угол шага кнопкой.")]
    public float rotationAngle = 90f;

    [Tooltip("Скорость доводки к целевому углу.")]
    public float rotationSpeed = 8f;

    [Header("Поворот мышью")]
    [Tooltip("Зажать ПКМ и вести мышью влево-вправо.")]
    [SerializeField] private bool mouseLookEnabled = true;

    [Tooltip("Сколько градусов поворота за один пиксель движения мыши.")]
    [SerializeField, Min(0.01f)] private float mouseSensitivity = 0.22f;

    private Quaternion targetRotation;
    private bool isRotating = false;

    // Поворот мышью считаем по смещению курсора между кадрами:
    // так он не зависит от того, как движок отдаёт delta.
    private bool dragging;
    private Vector2 lastPointer;

    private void Start()
    {
        targetRotation = transform.rotation;
    }

    private void Update()
    {
        if (mouseLookEnabled && Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Drag();
            return;
        }

        dragging = false;

        if (isRotating)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );

            if (Quaternion.Angle(transform.rotation, targetRotation) < 0.1f)
            {
                transform.rotation = targetRotation;
                isRotating = false;
            }
        }
    }

    // Свободный поворот: пока держим ПКМ, камера идёт за курсором.
    private void Drag()
    {
        Vector2 pointer = Mouse.current.position.ReadValue();

        if (!dragging)
        {
            dragging = true;
            lastPointer = pointer;
            return;
        }

        float delta = (pointer.x - lastPointer.x) * mouseSensitivity;
        lastPointer = pointer;

        if (Mathf.Abs(delta) < 0.0001f) return;

        // Шаг кнопками отменяем — мышь ведёт камеру сама.
        isRotating = false;

        transform.rotation *= Quaternion.Euler(0f, delta, 0f);
        targetRotation = transform.rotation;
    }

    public void RotateLeft()
    {
        if (isRotating) return;
        if (Mouse.current != null && Mouse.current.rightButton.isPressed) return;

        targetRotation *= Quaternion.Euler(0, -rotationAngle, 0);
        isRotating = true;
    }

    public void RotateRight()
    {
        if (isRotating) return;
        if (Mouse.current != null && Mouse.current.rightButton.isPressed) return;

        targetRotation *= Quaternion.Euler(0, rotationAngle, 0);
        isRotating = true;
    }
}
