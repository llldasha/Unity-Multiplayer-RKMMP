
using Mirror;
using UnityEngine;

public class RoomState : NetworkBehaviour
{
    public class SyncListPlayerInfo : SyncList<PlayerInfo> { } // информация об участниках комнаты

    public readonly SyncListPlayerInfo Players =
        new SyncListPlayerInfo(); // создаем список участников комнаты

    // Уникальный ID комнаты
    [SyncVar]
    public int RoomId;

    public override void OnStartClient() // Запуск клиента
    {
        base.OnStartClient();

        Players.Callback += OnPlayersChanged;  // Изменение списка

        RefreshUI();
    }

    public override void OnStopClient()
    {
        Players.Callback -= OnPlayersChanged;

        base.OnStopClient();
    }

    private void OnPlayersChanged(
        SyncList<PlayerInfo>.Operation operation, // Тип операции
        int index, // Индекс элемента
        PlayerInfo oldItem, // Старые данные игрока
        PlayerInfo newItem) // Новые данные игрока
    {
        // При любом изменении списка обновляем UI
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (!NetworkClient.active || NetworkClient.localPlayer == null)
            return;

        RoomPlayer localPlayer =
            NetworkClient.localPlayer.GetComponent<RoomPlayer>();

        if (localPlayer == null)
            return;

        // Показываем только список комнаты локального игрока
        if (localPlayer.RoomId != RoomId)
            return;

        if (RoomListUI.Instance != null)
            RoomListUI.Instance.Refresh(Players);
    }
}
