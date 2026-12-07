
using Mirror;
using UnityEngine;
public class OnlinePlayersState : NetworkBehaviour
{
    // Список всех игроков, подключенных к серверу
    public class SyncListOnlinePlayers : SyncList<OnlinePlayerInfo> { }

    public readonly SyncListOnlinePlayers Players =
        new SyncListOnlinePlayers();

    // Экземпляр списка на сервере
    public static OnlinePlayersState ServerInstance { get; private set; }

    // Экземпляр списка на клиенте
    public static OnlinePlayersState Instance { get; private set; }

    public override void OnStartServer()
    {
        base.OnStartServer();

        Debug.Log("OnlinePlayersState: OnStartServer вызван");

        ServerInstance = this;
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        Debug.Log("OnlinePlayersState: OnStartClient вызван");

        Instance = this;

        // Следим за изменениями общего списка
        Players.Callback += OnPlayersChanged;

        RefreshOnlinePlayersUI();
    }

   

    public override void OnStopClient()
    {
        Players.Callback -= OnPlayersChanged;

        if (Instance == this)
            Instance = null;

        base.OnStopClient();
    }

    private void OnPlayersChanged(
        SyncList<OnlinePlayerInfo>.Operation operation,
        int index,
        OnlinePlayerInfo oldItem,
        OnlinePlayerInfo newItem)
    {
        Debug.Log("OnlinePlayersState: список изменился");
        RefreshOnlinePlayersUI();
    }

    // Обновляем отображение онлайн-игроков
    public void RefreshOnlinePlayersUI()
    {
        if (RoomListUI.Instance != null)
            RoomListUI.Instance.RefreshOnlinePlayers(Players);
    }
}
