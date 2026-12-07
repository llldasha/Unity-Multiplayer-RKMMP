using System;
using System.Collections;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class RoomNetworkManager : NetworkManager
{
    private readonly HashSet<string> activeNicknames = // Коллекция уникальных строк
        new HashSet<string>(StringComparer.OrdinalIgnoreCase); //Регистр не учитывется 

    private class PlayerState
    {
        public Vector3 Position;
        public Quaternion Rotation;

        public int Gold;
        public int Wood;
        public int Stone;

        public int RoomId;

        public List<InventoryItem> Inventory;
    }

    private class DisconnectedPlayer
    {
        public PlayerInfo Info;
        public PlayerState State;
        public string Token;
        public Coroutine ExpirationCoroutine;
    }

    // Данные авторизованного пользователя, который ещё не вошёл в игру
    private class AuthenticatedSession
    {
        public string Nickname;
        public string Token;

        // Сохранённые данные отключившегося игрока, если это переподключение
        public DisconnectedPlayer SavedPlayer;
    }

    // Словарь отключившихся игроков
    private readonly Dictionary<string, DisconnectedPlayer>
        disconnectedPlayers =
            new Dictionary<string, DisconnectedPlayer>(
                StringComparer.OrdinalIgnoreCase);

    // Авторизованные пользователи, которые ещё не вошли в игровую комнату
    private readonly Dictionary<int, AuthenticatedSession>
        authenticatedSessions =
            new Dictionary<int, AuthenticatedSession>();
    // Данные ожидающих приглашений
    private class PendingInvitation
    {
        public string InviterNickname;
        public int RoomId;
    }

    // Приглашения, ожидающие ответа игроков
    private readonly Dictionary<int, PendingInvitation>
        pendingInvitations =
            new Dictionary<int, PendingInvitation>();
    [SerializeField] private GameObject roomStatePrefab;

    // Префаб общего списка онлайн-игроков
    [SerializeField] private GameObject onlinePlayersStatePrefab;

    // Экземпляр общего списка онлайн-игроков на сервере
    private GameObject spawnedOnlinePlayersState;

    // Менеджер всех игровых комнат
    private MatchmakingManager matchmakingManager;

    public override void OnStartServer()
    {
        base.OnStartServer(); // вызов реализации родительского класса
        Debug.Log("Сервер запущен. IsClient: " + NetworkClient.active);
        activeNicknames.Clear(); // очищает набор активных ников
        disconnectedPlayers.Clear();
        authenticatedSessions.Clear();

        matchmakingManager = new MatchmakingManager();

        // Создаём общий сетевой объект со списком онлайн-игроков
        if (onlinePlayersStatePrefab != null)
        {
            spawnedOnlinePlayersState =
                Instantiate(onlinePlayersStatePrefab);
            Debug.Log("Перед Spawn: Client active = " + NetworkClient.active +
          ", Client connected = " + NetworkClient.isConnected);
            NetworkServer.Spawn(spawnedOnlinePlayersState);
        }
        else
        {
            Debug.LogError("Не назначен Online Players State Prefab.");
        }

        NetworkServer.RegisterHandler<LoginRequest>(OnLoginRequest); // обработчик входа

        NetworkServer.RegisterHandler<FindGameRequest>(OnFindGameRequest); // Обработчик запроса на поиск игровой комнаты

        NetworkServer.RegisterHandler<InviteRequest>(OnInviteRequest);

        NetworkServer.RegisterHandler<InviteDecisionRequest>(
    OnInviteDecisionRequest);
    }

    public override void OnStopServer()
    {
        NetworkServer.UnregisterHandler<LoginRequest>();
        NetworkServer.UnregisterHandler<FindGameRequest>();
        NetworkServer.UnregisterHandler<InviteRequest>();
        NetworkServer.UnregisterHandler<InviteDecisionRequest>();
        pendingInvitations.Clear();

        foreach (DisconnectedPlayer saved in disconnectedPlayers.Values)
        {
            if (saved.ExpirationCoroutine != null)
                StopCoroutine(saved.ExpirationCoroutine); // Остановка корутины для каждого отключенного игрока
        }

        disconnectedPlayers.Clear();
        authenticatedSessions.Clear();
        activeNicknames.Clear();

        spawnedOnlinePlayersState = null;

        matchmakingManager = null;

        base.OnStopServer();
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        NetworkClient.RegisterHandler<LoginResponse>(OnLoginResponse); // Обработчик ответа сервера

        NetworkClient.RegisterHandler<FindGameResponse>(OnFindGameResponse); // Обработчик ответа на поиск игры

        NetworkClient.RegisterHandler<InviteNotification>(OnInviteNotification);

        NetworkClient.RegisterHandler<InviteDecisionResponse>(
    OnInviteDecisionResponse);
    }

    public override void OnStopClient()
    {
        NetworkClient.UnregisterHandler<LoginResponse>();
        NetworkClient.UnregisterHandler<FindGameResponse>();
        NetworkClient.UnregisterHandler<InviteNotification>();
        base.OnStopClient();

        NetworkClient.UnregisterHandler<InviteDecisionResponse>();
    }

    // Создаём новую комнату и её сетевой объект RoomState
    [Server]
    private GameRoom CreateNewRoom()
    {
        if (roomStatePrefab == null)
        {
            Debug.LogError("Не назначен Room State Prefab.");
            return null;
        }

        GameObject roomStateObject = Instantiate(roomStatePrefab);

        RoomState roomState = roomStateObject.GetComponent<RoomState>();

        if (roomState == null)
        {
            Debug.LogError("В Room State Prefab отсутствует компонент RoomState.");
            Destroy(roomStateObject);
            return null;
        }

        GameRoom room = matchmakingManager.CreateRoom(roomState);

        if (room == null)
        {
            Destroy(roomStateObject);
            return null;
        }

        NetworkServer.Spawn(roomStateObject);

        Debug.Log("Создана комната №" + room.RoomId);

        return room;
    }

    // Находим комнату со свободным местом или создаём новую
    [Server]
    private GameRoom FindOrCreateAvailableRoom()
    {
        GameRoom room = matchmakingManager.FindAvailableRoom();

        if (room != null)
            return room;

        return CreateNewRoom();
    }

    // Поиск ника в конкретной комнате
    private int FindPlayerIndex(GameRoom room, string nickname)
    {
        if (room == null || room.RoomState == null)
            return -1;

        for (int i = 0; i < room.RoomState.Players.Count; i++)
        {
            if (string.Equals(
                room.RoomState.Players[i].Nickname,
                nickname,
                StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private void SendResponse( // Отправка ответа 
        NetworkConnectionToClient conn,
        bool success,
        string message,
        string token = "")
    {
        conn.Send(new LoginResponse // Клиент которому отправляем сообщение серверу
        {
            Success = success,
            Message = message,
            Token = token
        });
    }

    // Отправка ответа на запрос поиска игры
    private void SendFindGameResponse(
        NetworkConnectionToClient conn,
        bool success,
        string message)
    {
        conn.Send(new FindGameResponse
        {
            Success = success,
            Message = message
        });
    }

    private void OnLoginRequest(  // Проверка ника сервером
        NetworkConnectionToClient conn,
        LoginRequest request)
    {
        string nickname = request.Nickname?.Trim() ?? "";

        //if (conn.identity != null)
        //{
        //    SendResponse(conn, false, "Вы уже вошли в комнату.");
        //    return;
        //}

        if (authenticatedSessions.ContainsKey(conn.connectionId) ||
            conn.identity != null)
        {
            SendResponse(conn, false, "Вы уже авторизованы.");
            return;
        }

        if (nickname.Length < 3 || nickname.Length > 16)
        {
            SendResponse(conn, false,
                "Ник должен содержать от 3 до 16 символов.");
            return;
        }

        foreach (char c in nickname) // Проверка на допустимые символы
        {
            if (!char.IsLetterOrDigit(c) && c != '_')
            {
                SendResponse(conn, false,
                    "Используйте только буквы, цифры и символ _.");
                return;
            }
        }

        // Поиск ника в словаре отключившихся игроков
        bool reconnecting = disconnectedPlayers.TryGetValue(
            nickname, out DisconnectedPlayer savedPlayer);

        // Проверяем токен возвращающегося игрока
        if (reconnecting && request.Token != savedPlayer.Token)
        {
            SendResponse(conn, false,
                "Неверный токен повторного подключения.");
            return;
        }

        if (activeNicknames.Contains(nickname))
        {
            SendResponse(conn, false, "Этот ник уже занят.");
            return;
        }

        if (matchmakingManager == null)
        {
            SendResponse(conn, false,
                "Система комнат ещё не готова.");
            return;
        }

        // Если игрок возвращается, проверяем, существует ли его прежняя комната
        if (reconnecting)
        {
            GameRoom previousRoom = matchmakingManager.FindRoomById(
                savedPlayer.State.RoomId);

            if (previousRoom == null || previousRoom.RoomState == null)
            {
                SendResponse(conn, false,
                    "Прежняя комната больше не существует.");
                return;
            }

            // Останавливаем таймер, пока игрок находится в главном меню
            if (savedPlayer.ExpirationCoroutine != null)
            {
                StopCoroutine(savedPlayer.ExpirationCoroutine);
                savedPlayer.ExpirationCoroutine = null;
            }
        }

        // Используем старый токен при возвращении или создаём новый
        string token = reconnecting
            ? savedPlayer.Token
            : Guid.NewGuid().ToString();

        // Сохраняем авторизованного пользователя, но пока не создаём персонажа
        AuthenticatedSession session = new AuthenticatedSession
        {
            Nickname = nickname,
            Token = token,
            SavedPlayer = reconnecting ? savedPlayer : null
        };

        // Добавляем авторизованного игрока в общий онлайн-список.
        // RoomId = 0 означает, что игрок находится в главном меню.
        AddOrUpdateOnlinePlayer(request.Nickname, 0);

        authenticatedSessions[conn.connectionId] = session;

        // Резервируем ник сразу после авторизации
        activeNicknames.Add(nickname);

        SendResponse(
            conn,
            true,
            "Вы успешно вошли. Теперь можно найти игру.",
            token);
    }

    // Игрок нажал кнопку «Найти игру»
    private void OnFindGameRequest(
        NetworkConnectionToClient conn,
        FindGameRequest request)
    {
        if (!authenticatedSessions.TryGetValue(
            conn.connectionId, out AuthenticatedSession session))
        {
            SendFindGameResponse(
                conn,
                false,
                "Сначала необходимо войти в аккаунт.");
            return;
        }

        if (conn.identity != null)
        {
            SendFindGameResponse(
                conn,
                false,
                "Вы уже находитесь в игре.");
            return;
        }

        if (playerPrefab == null)
        {
            SendFindGameResponse(
                conn,
                false,
                "На сервере не назначен Player Prefab.");
            return;
        }

        if (matchmakingManager == null)
        {
            SendFindGameResponse(
                conn,
                false,
                "Система комнат ещё не готова.");
            return;
        }

        bool reconnecting = session.SavedPlayer != null;

        // Возвращающийся игрок должен попасть в свою прежнюю комнату
        GameRoom room;

        if (reconnecting)
        {
            room = matchmakingManager.FindRoomById(
                session.SavedPlayer.State.RoomId);

            if (room == null || room.RoomState == null)
            {
                SendFindGameResponse(
                    conn,
                    false,
                    "Прежняя комната больше не существует.");
                return;
            }
        }
        else
        {
            // Для нового игрока ищем свободную комнату или создаём новую
            room = FindOrCreateAvailableRoom();

            if (room == null)
            {
                SendFindGameResponse(
                    conn,
                    false,
                    "Не удалось создать игровую комнату.");
                return;
            }
        }

        Transform startPosition = GetStartPosition();

        GameObject playerObject;

        if (reconnecting)
        {
            PlayerState state = session.SavedPlayer.State;

            playerObject = Instantiate(
                playerPrefab,
                state.Position,
                state.Rotation
            );
        }
        else if (startPosition != null)
        {
            playerObject = Instantiate(
                playerPrefab,
                startPosition.position,
                startPosition.rotation
            );
        }
        else
        {
            playerObject = Instantiate(playerPrefab);
        }

        RoomPlayer player = playerObject.GetComponent<RoomPlayer>();

        if (player == null)
        {
            Destroy(playerObject);
            SendFindGameResponse(
                conn,
                false,
                "В Player Prefab отсутствует компонент RoomPlayer.");
            return;
        }

        // Берем сохраненные данные либо создаем нового игрока
        PlayerInfo info;

        if (reconnecting)
        {
            info = session.SavedPlayer.Info;
            info.IsConnected = true;
        }
        else
        {
            info = new PlayerInfo
            {
                Nickname = session.Nickname,
                IsConnected = true
            };
        }

        player.Nickname = session.Nickname;
        player.RoomId = room.RoomId;
        player.ReconnectToken = session.Token;

        // Если игрок возвращается, восстанавливаем его состояние
        if (reconnecting)
        {
            PlayerState state = session.SavedPlayer.State;

            player.Gold = state.Gold;
            player.Wood = state.Wood;
            player.Stone = state.Stone;

            player.Inventory.Clear();

            if (state.Inventory != null)
            {
                foreach (InventoryItem item in state.Inventory)
                {
                    player.Inventory.Add(item);
                }
            }
        }

        // если не получается привязать созданный игровой объект к конкретному сетевому подключению клиента
        if (!NetworkServer.AddPlayerForConnection(conn, playerObject))
        {
            Destroy(playerObject);
            SendFindGameResponse(
                conn,
                false,
                "Не удалось создать игрока.");
            return;
        }

        // Только после успешного подключения отменяем таймер и удаляем сохраненную запись отключенного игрока
        if (reconnecting)
        {
            disconnectedPlayers.Remove(session.Nickname);

            // Освобождаем зарезервированное место
            matchmakingManager.ReleaseReservedSlot(room.RoomId);
        }

        // Добавляем игрока в список игроков этой комнаты
        if (!room.TryAddPlayer(player))
        {
            Debug.LogError("Не удалось добавить игрока в комнату №" + room.RoomId);
        }

        // Добавляем игрока в общий онлайн-список
        AddOrUpdateOnlinePlayer(session.Nickname, room.RoomId);

        // Обновляем существующую запись или добавляем новую
        int existingIndex = FindPlayerIndex(room, session.Nickname);

        if (existingIndex >= 0)
        {
            room.RoomState.Players[existingIndex] = info;
        }
        else
        {
            room.RoomState.Players.Add(info);
        }

        // Удаляем сессию: теперь игрок находится в игровой комнате
        authenticatedSessions.Remove(conn.connectionId);

        SendFindGameResponse(
            conn,
            true,
            "Игра найдена. Добро пожаловать!");
    }

    private void OnLoginResponse(LoginResponse response)  // Клиент получает ответ от сервера
    {
        // Если вход успешен, сохраняем токен для следующего подключения
        if (response.Success)
        {
            LoginUI.Instance?.SaveReconnectToken(response.Token);
        }

        LoginUI.Instance?.ShowLoginResult(response.Success, response.Message);
    }

    // Клиент получает ответ на запрос поиска игры
    private void OnFindGameResponse(FindGameResponse response)
    {
        LoginUI.Instance?.ShowFindGameResult(response.Success, response.Message);

        if (!response.Success)
            Debug.LogWarning("Не удалось найти игру: " + response.Message);
    }

    public override void OnServerDisconnect( // Отключается клиент
        NetworkConnectionToClient conn)
    {
        // Удаляем ожидающее приглашение отключившегося игрока
        pendingInvitations.Remove(conn.connectionId);

        // Проверяем, не отключился ли пользователь, находившийся в главном меню

        // Проверяем, не отключился ли пользователь, находившийся в главном меню
        if (authenticatedSessions.TryGetValue(
            conn.connectionId, out AuthenticatedSession session))
        {
            authenticatedSessions.Remove(conn.connectionId);

            // Освобождаем ник, пока пользователь отключен
            activeNicknames.Remove(session.Nickname);

            // Удаляем игрока из общего онлайн-списка
            RemoveOnlinePlayer(session.Nickname);

            // Если это был возвращающийся игрок, снова запускаем таймер хранения данных
            if (session.SavedPlayer != null)
            {
                session.SavedPlayer.ExpirationCoroutine = StartCoroutine(
                    RemoveDisconnectedPlayerAfterDelay(session.Nickname));
            }
        }

        if (conn.identity != null) // Сетевой объект игрока
        {
            RoomPlayer player =
                conn.identity.GetComponent<RoomPlayer>();

            if (player != null)
            {
                string nickname = player.Nickname;

                // Освобождаем ник, пока игрок отключен
                activeNicknames.Remove(nickname);

                // Удаляем игрока из общего онлайн-списка
                RemoveOnlinePlayer(nickname);

                GameRoom room = matchmakingManager?.FindRoomById(player.RoomId);

                if (room != null && room.RoomState != null)
                {
                    int index = FindPlayerIndex(room, nickname);

                    if (index >= 0)
                    {
                        PlayerInfo info =
                            room.RoomState.Players[index]; // Получаем структуру

                        info.IsConnected = false;
                        room.RoomState.Players[index] = info;

                        // На случай повторного отключения отменяем старый таймер
                        if (disconnectedPlayers.TryGetValue(
                            nickname, out DisconnectedPlayer oldSaved))
                        {
                            if (oldSaved.ExpirationCoroutine != null)
                                StopCoroutine(oldSaved.ExpirationCoroutine);
                        }

                        // Сохраняем игровое состояние игрока
                        PlayerState state = new PlayerState
                        {
                            Position = player.transform.position,
                            Rotation = player.transform.rotation,

                            Gold = player.Gold,
                            Wood = player.Wood,
                            Stone = player.Stone,

                            RoomId = player.RoomId,

                            Inventory = new List<InventoryItem>()
                        };

                        // Копируем предметы из сетевого инвентаря
                        foreach (InventoryItem item in player.Inventory)
                        {
                            state.Inventory.Add(item);
                        }

                        DisconnectedPlayer saved = new DisconnectedPlayer
                        {
                            Info = info,
                            State = state,
                            Token = player.ReconnectToken
                        };

                        disconnectedPlayers[nickname] = saved; // Сохраняем информацию об отключенном игроке

                        // Убираем отключившегося игрока из активного списка комнаты
                        room.RemovePlayer(player);

                        // Резервируем место на время переподключения
                        matchmakingManager.ReserveSlot(room.RoomId);

                        saved.ExpirationCoroutine = StartCoroutine( // Запускаем корутину
                            RemoveDisconnectedPlayerAfterDelay(nickname));
                    }
                }
            }
        }

        base.OnServerDisconnect(conn);
    }

    private IEnumerator RemoveDisconnectedPlayerAfterDelay(
        string nickname)
    {
        yield return new WaitForSeconds(30f);

        if (!disconnectedPlayers.TryGetValue( // Проверяем существует ли еще сохраненная запись
            nickname, out DisconnectedPlayer saved))
        {
            yield break;
        }

        GameRoom room = matchmakingManager?.FindRoomById(
            saved.State.RoomId);

        // Удаляем игрока только в том случае, если он все еще отключен
        if (room != null && room.RoomState != null)
        {
            int index = FindPlayerIndex(room, nickname);

            if (index >= 0)
            {
                PlayerInfo currentInfo =
                    room.RoomState.Players[index];

                if (!currentInfo.IsConnected)
                    room.RoomState.Players.RemoveAt(index);
            }

            // Освобождаем зарезервированное место
            matchmakingManager.ReleaseReservedSlot(room.RoomId);
        }

        disconnectedPlayers.Remove(nickname); // Удаляем из списка удаленных игроков
        activeNicknames.Remove(nickname);

        // Удаляем комнаты, в которых больше нет игроков и резервов
        matchmakingManager.RemoveEmptyRooms();

        // Удаляем сетевые объекты пустых комнат
        if (room != null &&
            room.Players.Count == 0 &&
            room.ReservedSlots == 0 &&
            room.RoomState != null)
        {
            NetworkServer.Destroy(room.RoomState.gameObject);
        }
    }

    // Поиск игрока в общем онлайн-списке
    private int FindOnlinePlayerIndex(string nickname)
    {
        if (OnlinePlayersState.ServerInstance == null)
            return -1;

        for (int i = 0; i < OnlinePlayersState.ServerInstance.Players.Count; i++)
        {
            if (string.Equals(
                OnlinePlayersState.ServerInstance.Players[i].Nickname,
                nickname,
                StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    // Добавляем игрока в общий онлайн-список или обновляем его данные
    [Server]
    private void AddOrUpdateOnlinePlayer(string nickname, int roomId)
    {
        if (OnlinePlayersState.ServerInstance == null)
        {
            Debug.LogError("Общий список онлайн-игроков не создан.");
            return;
        }

        OnlinePlayerInfo info = new OnlinePlayerInfo(nickname, roomId);

        int index = FindOnlinePlayerIndex(nickname);

        if (index >= 0)
            OnlinePlayersState.ServerInstance.Players[index] = info;
        else
            OnlinePlayersState.ServerInstance.Players.Add(info);
    }

    // Удаляем игрока из общего онлайн-списка
    [Server]
    private void RemoveOnlinePlayer(string nickname)
    {
        if (OnlinePlayersState.ServerInstance == null)
            return;

        int index = FindOnlinePlayerIndex(nickname);

        if (index >= 0)
            OnlinePlayersState.ServerInstance.Players.RemoveAt(index);
    }

    // Обработка запроса на приглашение игрока

    // Обработка запроса на приглашение игрока

    // Обработка запроса на приглашение игрока
    private void OnInviteRequest(
        NetworkConnectionToClient conn,
        InviteRequest request)
    {
        // Проверяем, что отправитель находится в игре
        if (conn.identity == null)
            return;

        RoomPlayer inviter = conn.identity.GetComponent<RoomPlayer>();

        if (inviter == null)
            return;

        string targetNickname = request.TargetNickname?.Trim() ?? "";

        if (string.IsNullOrEmpty(targetNickname))
            return;

        // Нельзя пригласить самого себя
        if (string.Equals(
            inviter.Nickname,
            targetNickname,
            StringComparison.OrdinalIgnoreCase))
        {
            Debug.Log("Игрок не может пригласить самого себя.");
            return;
        }

        // Ищем приглашённого среди всех подключённых пользователей
        NetworkConnectionToClient targetConnection = null;

        foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
        {
            if (connection == null)
                continue;

            string targetName = "";

            // Игрок уже находится в комнате
            if (connection.identity != null)
            {
                RoomPlayer targetPlayer =
                    connection.identity.GetComponent<RoomPlayer>();

                if (targetPlayer != null)
                    targetName = targetPlayer.Nickname;
            }
            // Игрок авторизован, но находится в главном меню
            else if (authenticatedSessions.TryGetValue(
                connection.connectionId,
                out AuthenticatedSession session))
            {
                targetName = session.Nickname;
            }

            if (string.Equals(
                targetName,
                targetNickname,
                StringComparison.OrdinalIgnoreCase))
            {
                targetConnection = connection;
                break;
            }
        }

        if (targetConnection == null)
        {
            Debug.Log("Игрок " + targetNickname + " не найден онлайн.");
            return;
        }

        // Проверяем комнату приглашающего
        GameRoom room = matchmakingManager?.FindRoomById(inviter.RoomId);

        if (room == null || room.RoomState == null)
        {
            Debug.LogWarning("Комната приглашающего не найдена.");
            return;
        }

        // Проверяем, есть ли свободное место с учётом резервов
        if (!room.HasFreeSlot)
        {
            Debug.Log("В комнате №" + room.RoomId + " нет свободных мест.");
            return;
        }

        // Сохраняем приглашение для конкретного подключения
        pendingInvitations[targetConnection.connectionId] =
            new PendingInvitation
            {
                InviterNickname = inviter.Nickname,
                RoomId = room.RoomId
            };

        // Отправляем приглашение выбранному игроку
        targetConnection.Send(new InviteNotification
        {
            InviterNickname = inviter.Nickname,
            RoomId = room.RoomId
        });

        Debug.Log(
            inviter.Nickname + " пригласил игрока " +
            targetNickname + " в комнату №" + room.RoomId);
    }



    // Клиент получил приглашение
    private void OnInviteNotification(InviteNotification notification)
    {
        InvitationUI.Instance?.ShowInvitation(notification);

        Debug.Log(
            "Получено приглашение от " +
            notification.InviterNickname +
            " в комнату №" + notification.RoomId);
    }

    // Обработка решения игрока по приглашению
    // Обработка ответа на приглашение
    private void OnInviteDecisionRequest(
        NetworkConnectionToClient conn,
        InviteDecisionRequest request)
    {
        // Если игрок ещё не находится в комнате, проверяем его авторизованную сессию
        if (conn.identity == null)
        {
            if (authenticatedSessions.TryGetValue(
                conn.connectionId,
                out AuthenticatedSession session))
            {
                HandleInviteDecisionFromMenu(conn, request, session);
                return;
            }

            SendInviteDecisionResponse(
                conn,
                false,
                "Вы не авторизованы.");

            return;
        }

        // Проверяем, есть ли ожидающее приглашение
        if (!pendingInvitations.TryGetValue(
            conn.connectionId,
            out PendingInvitation invitation))
        {
            SendInviteDecisionResponse(
                conn,
                false,
                "Приглашение не найдено или уже истекло.");

            return;
        }

        // Проверяем, соответствует ли ответ ожидающему приглашению
        if (!string.Equals(
            invitation.InviterNickname,
            request.InviterNickname,
            StringComparison.OrdinalIgnoreCase))
        {
            SendInviteDecisionResponse(
                conn,
                false,
                "Приглашение не найдено.");

            return;
        }

        // Удаляем приглашение после получения ответа
        pendingInvitations.Remove(conn.connectionId);

        // Если игрок отклонил приглашение
        if (!request.Accept)
        {
            SendInviteDecisionResponse(
                conn,
                true,
                "Приглашение отклонено.");

            return;
        }

        RoomPlayer invitedPlayer =
            conn.identity.GetComponent<RoomPlayer>();

        if (invitedPlayer == null)
            return;

        // Находим комнату, в которую пригласили игрока
        GameRoom targetRoom =
            matchmakingManager?.FindRoomById(invitation.RoomId);

        if (targetRoom == null || targetRoom.RoomState == null)
        {
            SendInviteDecisionResponse(
                conn,
                false,
                "Комната больше не существует.");

            return;
        }

        // Проверяем, что пригласивший игрок всё ещё находится в комнате
        bool inviterExists = false;

        foreach (PlayerInfo playerInfo in targetRoom.RoomState.Players)
        {
            if (string.Equals(
                playerInfo.Nickname,
                invitation.InviterNickname,
                StringComparison.OrdinalIgnoreCase))
            {
                inviterExists = true;
                break;
            }
        }

        if (!inviterExists)
        {
            SendInviteDecisionResponse(
                conn,
                false,
                "Пригласивший игрок покинул комнату.");

            return;
        }

        // Проверяем свободное место
        if (!targetRoom.HasFreeSlot)
        {
            SendInviteDecisionResponse(
                conn,
                false,
                "В комнате больше нет свободных мест.");

            return;
        }

        // Находим предыдущую комнату игрока
        GameRoom oldRoom =
            matchmakingManager?.FindRoomById(invitedPlayer.RoomId);

        // Удаляем игрока из предыдущей комнаты
        if (oldRoom != null)
        {
            oldRoom.RemovePlayer(invitedPlayer);

            for (int i = oldRoom.RoomState.Players.Count - 1; i >= 0; i--)
            {
                if (string.Equals(
                    oldRoom.RoomState.Players[i].Nickname,
                    invitedPlayer.Nickname,
                    StringComparison.OrdinalIgnoreCase))
                {
                    oldRoom.RoomState.Players.RemoveAt(i);
                    break;
                }
            }
        }

        // Перемещаем игрока в новую комнату
        invitedPlayer.RoomId = targetRoom.RoomId;

        if (!targetRoom.TryAddPlayer(invitedPlayer))
        {
            SendInviteDecisionResponse(
                conn,
                false,
                "Не удалось переместить игрока в комнату.");

            return;
        }

        // Добавляем игрока в список участников новой комнаты
        targetRoom.RoomState.Players.Add(new PlayerInfo
        {
            Nickname = invitedPlayer.Nickname,
            IsConnected = true
        });

        // Обновляем общий список онлайн-игроков
        AddOrUpdateOnlinePlayer(
            invitedPlayer.Nickname,
            targetRoom.RoomId);

        SendInviteDecisionResponse(
            conn,
            true,
            "Вы присоединились к комнате №" + targetRoom.RoomId);
    }

    // Обработка ответа на приглашение игрока из главного меню
    private void HandleInviteDecisionFromMenu(
        NetworkConnectionToClient conn,
        InviteDecisionRequest request,
        AuthenticatedSession session)
    {
        // Проверяем, есть ли ожидающее приглашение
        if (!pendingInvitations.TryGetValue(
            conn.connectionId,
            out PendingInvitation invitation))
        {
            SendInviteDecisionResponse(
                conn,
                false,
                "Приглашение не найдено или уже истекло.");

            return;
        }

        // Проверяем отправителя приглашения
        if (!string.Equals(
            invitation.InviterNickname,
            request.InviterNickname,
            StringComparison.OrdinalIgnoreCase))
        {
            SendInviteDecisionResponse(
                conn,
                false,
                "Приглашение не найдено.");

            return;
        }

        // Если игрок отклонил приглашение
        if (!request.Accept)
        {
            pendingInvitations.Remove(conn.connectionId);

            SendInviteDecisionResponse(
                conn,
                true,
                "Приглашение отклонено.");

            return;
        }

        // Если у игрока есть сохранённый персонаж после отключения,
        // сначала нужно восстановить его через кнопку «Найти игру»
        if (session.SavedPlayer != null)
        {
            pendingInvitations.Remove(conn.connectionId);

            SendInviteDecisionResponse(
                conn,
                false,
                "Сначала нажмите «Найти игру», чтобы восстановить прежнего персонажа.");

            return;
        }

        // Находим комнату пригласившего игрока
        GameRoom targetRoom =
            matchmakingManager?.FindRoomById(invitation.RoomId);

        if (targetRoom == null || targetRoom.RoomState == null)
        {
            pendingInvitations.Remove(conn.connectionId);

            SendInviteDecisionResponse(
                conn,
                false,
                "Комната больше не существует.");

            return;
        }

        // Проверяем, что пригласивший игрок всё ещё находится в комнате
        RoomPlayer inviter = null;

        foreach (RoomPlayer player in targetRoom.Players)
        {
            if (player != null &&
                string.Equals(
                    player.Nickname,
                    invitation.InviterNickname,
                    StringComparison.OrdinalIgnoreCase))
            {
                inviter = player;
                break;
            }
        }

        if (inviter == null)
        {
            pendingInvitations.Remove(conn.connectionId);

            SendInviteDecisionResponse(
                conn,
                false,
                "Пригласивший игрок покинул комнату.");

            return;
        }

        // Проверяем свободное место
        if (!targetRoom.HasFreeSlot)
        {
            pendingInvitations.Remove(conn.connectionId);

            SendInviteDecisionResponse(
                conn,
                false,
                "В комнате больше нет свободных мест.");

            return;
        }

        // Создаём персонажа рядом с пригласившим игроком
        Vector3 spawnPosition =
            inviter.transform.position + inviter.transform.right * 2f;

        Quaternion spawnRotation = inviter.transform.rotation;

        GameObject playerObject = Instantiate(
            playerPrefab,
            spawnPosition,
            spawnRotation);

        RoomPlayer invitedPlayer =
            playerObject.GetComponent<RoomPlayer>();

        if (invitedPlayer == null)
        {
            Destroy(playerObject);

            SendInviteDecisionResponse(
                conn,
                false,
                "Не удалось создать персонажа.");

            return;
        }

        // Назначаем данные нового игрока
        invitedPlayer.Nickname = session.Nickname;
        invitedPlayer.RoomId = targetRoom.RoomId;
        invitedPlayer.ReconnectToken = session.Token;

        // Добавляем игрока в комнату
        if (!targetRoom.TryAddPlayer(invitedPlayer))
        {
            Destroy(playerObject);

            SendInviteDecisionResponse(
                conn,
                false,
                "Не удалось присоединиться к комнате.");

            return;
        }

        // Добавляем сетевого игрока для подключения
        if (!NetworkServer.AddPlayerForConnection(conn, playerObject))
        {
            targetRoom.RemovePlayer(invitedPlayer);
            Destroy(playerObject);

            SendInviteDecisionResponse(
                conn,
                false,
                "Не удалось подключить персонажа.");

            return;
        }

        // Добавляем игрока в список участников комнаты
        targetRoom.RoomState.Players.Add(new PlayerInfo
        {
            Nickname = session.Nickname,
            IsConnected = true
        });

        // Обновляем общий список онлайн-игроков
        AddOrUpdateOnlinePlayer(
            session.Nickname,
            targetRoom.RoomId);

        // Удаляем авторизованную сессию из списка ожидающих входа
        authenticatedSessions.Remove(conn.connectionId);

        // Удаляем обработанное приглашение
        pendingInvitations.Remove(conn.connectionId);

        SendInviteDecisionResponse(
            conn,
            true,
            "Вы присоединились к комнате №" + targetRoom.RoomId);
    }

    // Отправка ответа на решение по приглашению
    private void SendInviteDecisionResponse(
        NetworkConnectionToClient conn,
        bool success,
        string message)
    {
        conn.Send(new InviteDecisionResponse
        {
            Success = success,
            Message = message
        });
    }

    // Клиент получил ответ на своё решение по приглашению
    private void OnInviteDecisionResponse(
        InviteDecisionResponse response)
    {
        InvitationUI.Instance?.ShowDecisionResponse(response);
    }
}