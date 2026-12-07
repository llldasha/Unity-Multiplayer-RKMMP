
using Mirror;
using UnityEngine;

public class FloatingNPC : NetworkBehaviour
{
    [Header("Floating Settings")]
    [SerializeField] private float amplitude = 0.5f; // Высота колебания
    [SerializeField] private float frequency = 1f;   // Скорость колебания

    private Vector3 startPosition;

    public override void OnStartServer()
    {
        // Запоминаем начальную позицию на сервере
        startPosition = transform.position;
    }

    [ServerCallback]
    private void Update()
    {
        // Вычисляем новое положение овоща
        float newY = startPosition.y +
                     Mathf.Sin(Time.time * frequency) * amplitude;

        // Перемещаем овощ только по вертикали
        transform.position = new Vector3(
            startPosition.x,
            newY,
            startPosition.z
        );
    }
}
