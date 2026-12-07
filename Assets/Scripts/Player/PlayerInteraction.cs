using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlantFactory plantFactory;
    [SerializeField] private float interactionDistance = 15f;
    [SerializeField] private CropData selectedCrop;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            Debug.Log("[Interaction] Нажата клавиша E");

            TryInteract();
        }
    }

    private void TryInteract()
    {
        if (playerCamera == null)
        {
            Debug.LogError("Camera is not assigned!");
            return;
        }

        // Луч точно из центра изображения камеры
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        // Показываем луч в Scene View
        Debug.DrawRay(
            ray.origin,
            ray.direction * interactionDistance,
            Color.red,
            5f
        );

        Debug.Log(
            $"Ray origin: {ray.origin}, direction: {ray.direction}"
        );

        // Проверяем все слои, включая Ignore Raycast,
        // и коллайдеры с Is Trigger
        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide
        ))
        {
            Debug.Log(
                $"Raycast HIT: {hit.collider.name}, distance: {hit.distance}"
            );

            PlotController plot =
                hit.collider.GetComponentInParent<PlotController>();

            if (plot == null)
            {
                Debug.LogError(
                    "PlotController не найден! Объект: " +
                    hit.collider.name +
                    " | Родитель: " +
                    hit.collider.transform.parent?.name
                );

                return;
            }

            Debug.Log("PlotController успешно найден: " + plot.name);

            if (selectedCrop == null)
            {
                Debug.LogError("Selected Crop не назначен!");
                return;
            }

            if (plantFactory == null)
            {
                Debug.LogError("Plant Factory не назначена!");
                return;
            }

            bool planted = plot.TryPlant(selectedCrop, plantFactory);

            Debug.Log(planted
                ? "Растение успешно посажено!"
                : "Посадка не удалась!");
        }
        else
        {
            Debug.LogWarning(
                "Raycast MISS! Ни один Collider не обнаружен."
            );
        }
    }
}