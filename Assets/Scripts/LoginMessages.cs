using Mirror;

public struct LoginRequest : NetworkMessage // структуру для хранения данных запроса на вход
{
    public string Nickname;

    // Токен предыдущего подключения.
    // Если игрок входит впервые, строка будет пустой.
    public string Token;
}

public struct LoginResponse : NetworkMessage  // ответ сервера
{
    public bool Success;
    public string Message;

    // Токен, который сервер выдаёт игроку.
    public string Token;
}


public struct FindGameRequest : NetworkMessage
{
    // Запрос на поиск игровой комнаты
}

public struct FindGameResponse : NetworkMessage
{
    public bool Success;
    public string Message;
}

// Запрос на приглашение игрока
public struct InviteRequest : NetworkMessage
{
    public string TargetNickname;
}

// Уведомление о полученном приглашении
public struct InviteNotification : NetworkMessage
{
    public string InviterNickname;
    public int RoomId;
}

// Ответ на приглашение: принять или отклонить
public struct InviteDecisionRequest : NetworkMessage
{
    public bool Accept;
    public string InviterNickname;
}

// Ответ сервера на решение по приглашению
public struct InviteDecisionResponse : NetworkMessage
{
    public bool Success;
    public string Message;
}

