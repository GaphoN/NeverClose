using UnityEngine;

public class RotateCamera : MonoBehaviour
{
    [Header("Настройки поворота")]
    public float rotationAngle = 90f; // Угол поворота
    public float rotationSpeed = 8f;   // Скорость поворота

    private Quaternion targetRotation;
    private bool isRotating = false;

    private void Start()
    {
        targetRotation = transform.rotation;
    }

    private void Update()
    {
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

    public void RotateLeft()
    {
        if (isRotating) return;

        targetRotation *= Quaternion.Euler(0, -rotationAngle, 0);
        isRotating = true;
    }

    public void RotateRight()
    {
        if (isRotating) return;

        targetRotation *= Quaternion.Euler(0, rotationAngle, 0);
        isRotating = true;
    }
}
