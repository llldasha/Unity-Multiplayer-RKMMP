
using System.Collections.Generic;

public class GameRoom
{
    // Уникальный ID комнаты
    public int RoomId;

    // Максимальное количество игроков
    public int MaxPlayers = 4;

    // Игроки, находящиеся в комнате
    public List<RoomPlayer> Players = new List<RoomPlayer>();

    // Сетевой объект состояния этой комнаты
    public RoomState RoomState;

    // Количество мест, зарезервированных за отключившимися игроками
    public int ReservedSlots;

    // Проверяем, заполнена ли комната
    public bool IsFull
    {
        get { return Players.Count + ReservedSlots >= MaxPlayers; }
    }

    // Проверяем, есть ли свободные места
    public bool HasFreeSlot
    {
        get { return Players.Count + ReservedSlots < MaxPlayers; }
    }

    // Добавляем игрока в комнату
    public bool TryAddPlayer(RoomPlayer player)
    {
        if (player == null)
            return false;

        if (IsFull)
            return false;

        if (Players.Contains(player))
            return false;

        Players.Add(player);
        return true;
    }

    // Удаляем игрока из комнаты
    public bool RemovePlayer(RoomPlayer player)
    {
        if (player == null)
            return false;

        return Players.Remove(player);
    }
}
