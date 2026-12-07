
using System.Collections.Generic;

public class MatchmakingManager
{
    // Все комнаты на сервере
    public List<GameRoom> Rooms = new List<GameRoom>();

    // ID для следующей комнаты
    private int nextRoomId = 1;

    // Создаём новую комнату
    public GameRoom CreateRoom(RoomState roomState)
    {
        if (roomState == null)
            return null;

        GameRoom room = new GameRoom();

        room.RoomId = nextRoomId++;
        room.RoomState = roomState;
        roomState.RoomId = room.RoomId;

        Rooms.Add(room);

        return room;
    }

    // Находим комнату, в которой есть свободные места
    public GameRoom FindAvailableRoom()
    {
        for (int i = 0; i < Rooms.Count; i++)
        {
            if (Rooms[i].HasFreeSlot)
                return Rooms[i];
        }

        return null;
    }

    // Находим комнату или создаём новую
    public GameRoom FindOrCreateRoom(RoomState roomState)
    {
        GameRoom room = FindAvailableRoom();

        if (room != null)
            return room;

        return CreateRoom(roomState);
    }

    // Находим комнату по ID
    public GameRoom FindRoomById(int roomId)
    {
        for (int i = 0; i < Rooms.Count; i++)
        {
            if (Rooms[i].RoomId == roomId)
                return Rooms[i];
        }

        return null;
    }

    // Резервируем место за отключившимся игроком
    public bool ReserveSlot(int roomId)
    {
        GameRoom room = FindRoomById(roomId);

        if (room == null)
            return false;

        if (room.Players.Count + room.ReservedSlots >= room.MaxPlayers)
            return false;

        room.ReservedSlots++;
        return true;
    }

    // Освобождаем зарезервированное место
    public bool ReleaseReservedSlot(int roomId)
    {
        GameRoom room = FindRoomById(roomId);

        if (room == null || room.ReservedSlots <= 0)
            return false;

        room.ReservedSlots--;
        return true;
    }

    // Удаляем пустую комнату
    public void RemoveEmptyRooms()
    {
        for (int i = Rooms.Count - 1; i >= 0; i--)
        {
            if (Rooms[i].Players.Count == 0 &&
                Rooms[i].ReservedSlots == 0)
            {
                Rooms.RemoveAt(i);
            }
        }
    }
}
