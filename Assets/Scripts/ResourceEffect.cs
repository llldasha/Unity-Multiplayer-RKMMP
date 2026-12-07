
using UnityEngine;

public class ResourceEffect : MonoBehaviour
{
    [SerializeField] private float duration = 0.4f;
    [SerializeField] private float maxScale = 1.5f;

    private float timer;
    private Vector3 startScale;

    private void Start()
    {
        startScale = transform.localScale;
    }

    private void Update()
    {
        timer += Time.deltaTime;

        float progress = Mathf.Clamp01(timer / duration); // Вычисляем прогресс эффекта от 0 до 1
        

        transform.localScale =
            Vector3.Lerp(startScale, startScale * maxScale, progress); // Плавно увеличиваем объект от исходного размера

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
