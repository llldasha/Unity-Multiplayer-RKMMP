
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class RoomListUI : MonoBehaviour
{
    public static RoomListUI Instance;

    [SerializeField] private GameObject playersPanel;
    [SerializeField] private TMP_Text playersText;

    // Панель общего списка онлайн-игроков
    [SerializeField] private GameObject onlinePlayersPanel;

    // Текст общего списка онлайн-игроков
    [SerializeField] private TMP_Text onlinePlayersText;

    // Контейнер для строк онлайн-игроков
    [SerializeField] private Transform onlinePlayersContent;

    // Префаб строки онлайн-игрока
    [SerializeField] private OnlinePlayerRowUI onlinePlayerRowPrefab;

    // Кнопка открытия списка приглашений
    [SerializeField] private Button openInvitationsButton;

    private void Awake()
    {
        Instance = this;

        if (openInvitationsButton != null)
            openInvitationsButton.onClick.AddListener(ToggleInvitationsPanel);

        // Скрываем список приглашений при запуске
        if (onlinePlayersPanel != null)
            onlinePlayersPanel.SetActive(false);
    }

    private void Start()
    {
        // Получаем актуальный список после создания UI
        if (OnlinePlayersState.Instance != null)
            OnlinePlayersState.Instance.RefreshOnlinePlayersUI();
    }

    private void OnDestroy()
    {
        if (openInvitationsButton != null)
            openInvitationsButton.onClick.RemoveListener(ToggleInvitationsPanel);

        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        bool show =
            NetworkClient.active &&
            NetworkClient.isConnected &&
            NetworkClient.localPlayer != null;

        if (playersPanel != null && playersPanel.activeSelf != show)
            playersPanel.SetActive(show);

        // Кнопка приглашений видна только во время игры
        if (openInvitationsButton != null &&
            openInvitationsButton.gameObject.activeSelf != show)
        {
            openInvitationsButton.gameObject.SetActive(show);
        }

        // Общая панель больше не открывается автоматически
    }

    // Открываем или закрываем панель приглашений
    private void ToggleInvitationsPanel()
    {
        if (onlinePlayersPanel == null)
            return;

        onlinePlayersPanel.SetActive(!onlinePlayersPanel.activeSelf);
    }

    public void Refresh(RoomState.SyncListPlayerInfo players)
    {
        if (playersText == null)
            return;

        playersText.text = "Участники комнаты\n";

        for (int i = 0; i < players.Count; i++)
        {
            PlayerInfo player = players[i];

            string connectionStatus = player.IsConnected
                ? "В сети"
                : "Отключен";

            playersText.text +=
                $"{i + 1}. {player.Nickname} — {connectionStatus}\n";
        }
    }

    // Обновляем общий список онлайн-игроков
    public void RefreshOnlinePlayers(
        OnlinePlayersState.SyncListOnlinePlayers players)
    {
        Debug.Log("RefreshOnlinePlayers вызван. Игроков: " + players.Count);

        if (onlinePlayersText != null)
            onlinePlayersText.text = "";

        if (onlinePlayersContent == null || onlinePlayerRowPrefab == null)
        {
            Debug.LogWarning(
                "Не назначены Online Players Content или Online Player Row Prefab.");

            return;
        }

        // Удаляем старые строки списка
        for (int i = onlinePlayersContent.childCount - 1; i >= 0; i--)
        {
            Destroy(onlinePlayersContent.GetChild(i).gameObject);
        }

        string localNickname = "";

        if (NetworkClient.localPlayer != null)
        {
            RoomPlayer localPlayer =
                NetworkClient.localPlayer.GetComponent<RoomPlayer>();

            if (localPlayer != null)
                localNickname = localPlayer.Nickname;
        }

        // Создаём строку для каждого онлайн-игрока
        for (int i = 0; i < players.Count; i++)
        {
            OnlinePlayerInfo player = players[i];

            if (onlinePlayersText != null)
            {
                string location = player.RoomId == 0
    ? "Главное меню"
    : "Комната №" + player.RoomId;

                onlinePlayersText.text +=
                    $"{i + 1}. {player.Nickname} — {location}\n";
            }

            // Не показываем кнопку приглашения самому себе
            if (string.Equals(
                player.Nickname,
                localNickname,
                System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            OnlinePlayerRowUI row = Instantiate(
                onlinePlayerRowPrefab,
                onlinePlayersContent);

            row.Setup(player.Nickname, SendInvite);
        }
    }

    // Отправляем приглашение выбранному игроку
    private void SendInvite(string targetNickname)
    {
        if (!NetworkClient.active || !NetworkClient.isConnected)
            return;

        NetworkClient.Send(new InviteRequest
        {
            TargetNickname = targetNickname
        });

        Debug.Log("Отправлен запрос на приглашение игрока: " + targetNickname);
    }

    public void Logout()
    {
        // Полностью закрываем приложение
        Application.Quit();
    }
}
