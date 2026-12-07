
using Mirror;
using UnityEngine;
using System.Collections;

public class ResourceNode : NetworkBehaviour
{

    [Header("Эффект сбора")]
    [SerializeField] private GameObject collectEffectPrefab;

    [Header("Настройки ресурса")]
    [SerializeField] private string resourceType = "Wood";
    [SerializeField] private int amount = 1;

    [Header("Тип сбора")]
    [SerializeField] private bool addToInventory = false;

    private bool isCollected;

    [ServerCallback] // метод обрабатывается только на сервере
    private void OnTriggerEnter(Collider other)
    {
        if (isCollected)
            return;

        RoomPlayer player = other.GetComponentInParent<RoomPlayer>();

        if (player == null)
            return;

        bool collected;

        if (addToInventory)
        {
            collected = player.TryAddInventoryItem(resourceType, amount);
        }
        else
        {
            player.AddResource(resourceType, amount);
            collected = true;
        }

        if (!collected)
        {
            Debug.Log("Инвентарь заполнен! " + player.Nickname);

            player.TargetInventoryFull(player.connectionToClient); //соединение клиента, которому принадлежит этот игрок

            return;
        }

        isCollected = true;

        RpcShowCollectEffect(transform.position);

        StartCoroutine(DestroyAfterEffect());
    }

    [ClientRpc] // используется сервером для вызова метода на всех клиентах
    private void RpcShowCollectEffect(Vector3 position)
    {
       

        if (collectEffectPrefab == null)
        {
            Debug.LogError("Collect Effect Prefab не назначен!");
            return;
        }

        Instantiate(collectEffectPrefab, position, Quaternion.identity);

    }

    [Server] // Метод должен выполняться на сервере
    private IEnumerator DestroyAfterEffect()
    {
        yield return new WaitForSeconds(0.2f);

        NetworkServer.Destroy(gameObject);
    }

}
