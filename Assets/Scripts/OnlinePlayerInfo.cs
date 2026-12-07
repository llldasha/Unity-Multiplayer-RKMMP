
using System;

[Serializable]
public struct OnlinePlayerInfo
{
    // Никнейм игрока
    public string Nickname;

    // ID комнаты, в которой находится игрок
    public int RoomId;

    public OnlinePlayerInfo(string nickname, int roomId)
    {
        Nickname = nickname;
        RoomId = roomId;
    }
}
