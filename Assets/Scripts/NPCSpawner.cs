
using Mirror;
using UnityEngine;

public class NPCSpawner : NetworkBehaviour
{
    [Header("NPC Settings")]
    [SerializeField] private GameObject npcPrefab;
    [SerializeField] private int npcCount = 100;

    [Header("Map Settings")]
    [SerializeField] private Terrain terrain;
    [SerializeField] private float mapHalfSize = 100f;
    [SerializeField] private float edgeMargin = 5f;
    [SerializeField] private float heightOffset = 1f;

    //Этот метод вызывается Mirror при запуске сервера
    public override void OnStartServer()
    {
        base.OnStartServer();

        Debug.Log("NPCSpawner: сервер запущен!");

        if (npcPrefab == null || terrain == null)
        {
            Debug.LogError("NPCSpawner: назначь NPC Prefab и Terrain!");
            return;
        }

        SpawnNPCs();
    }

    [Server]
    private void SpawnNPCs()
    {
        for (int i = 0; i < npcCount; i++)
        {
            // Выбираем случайные координаты на карте
            float x = Random.Range(
                -mapHalfSize + edgeMargin,
                mapHalfSize - edgeMargin
            );

            float z = Random.Range(
                -mapHalfSize + edgeMargin,
                mapHalfSize - edgeMargin
            );

            Vector3 spawnPosition = new Vector3(x, 0f, z);

            // Определяем высоту поверхности Terrain
            float terrainHeight = terrain.SampleHeight(spawnPosition)
                                  + terrain.transform.position.y;

            spawnPosition.y = terrainHeight + heightOffset;

            // Создаём овощ
            GameObject npc = Instantiate(
                npcPrefab,
                spawnPosition,
                Quaternion.identity
            );

            // Регистрируем овощ в Mirror
            NetworkServer.Spawn(npc);
        }

        Debug.Log($"NPCSpawner: создано овощей — {npcCount}");
    }
}
