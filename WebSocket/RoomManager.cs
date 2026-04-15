namespace ChessServer.WebSocket
{
    using System.Collections.Concurrent;
    using System.Text.Json;
    using ChessServer.Models;
    using ChessServer.WebSocket.Models;

    public class RoomManager
    {
        private readonly ConcurrentDictionary<string, Room> _rooms = new();
        private readonly ConcurrentDictionary<string, string> _playerRoomMap = new();
        private readonly ConnectionManager _connectionManager;
        public event Func<string, Task> OnGameStartRequested;

        public RoomManager(ConnectionManager connectionManager)
        {
            _connectionManager = connectionManager;
        }

        public async Task HandleRoomEvent(ClientConnection connection, string json)
        {
            RoomEventPacket packet = JsonSerializer.Deserialize<RoomEventPacket>(json);
            RoomEvent type = packet.Event;
            switch (type)
            {
                case RoomEvent.PlayerReady:

                    PlayerReadyEventInfo packetReady = JsonSerializer.Deserialize<PlayerReadyEventInfo>(json);
                    await HandleReady(connection, packetReady);

                    break;

                
                default: // прочие обрабатываются в... управляторе комнат
                    Console.WriteLine($"[Router] Unknown packet type: {type}");
                    break;
            }
        }



        public RoomListResponse GetAllRoomList()
        {
            var rooms = _rooms.Values.Select(r => new RoomInfo
            {
                RoomId = r.RoomId,
                UserName = r.Owner.UserName,
                PlayerCount = r.PlayerCount,
                IsFull = r.IsFull
            }).ToList();

            return new RoomListResponse
            {
                Type = PacketType.RoomListResponse,
                Rooms = rooms
            };
        }

        public RoomListResponse GetAvailableRoomList() // по идее те, которые не были запущены
        {
            var rooms = _rooms.Values.Where(r => !r.IsPlayingNow).Select(r => new RoomInfo
            {
                RoomId = r.RoomId,
                UserName = r.Owner.UserName,
                PlayerCount = r.PlayerCount,
                IsFull = r.IsFull
            }).ToList();

            return new RoomListResponse
            {
                Type = PacketType.RoomListResponse,
                Rooms = rooms
            };
        }

        public async Task<string> CreateRoom(ClientConnection creator)
        {
            string roomId = Guid.NewGuid().ToString();

            if (_rooms.ContainsKey(roomId))
            {
                Console.WriteLine($"[Room] Room {roomId} already exists");
                return null;
            }

            // Если игрок уже в другой комнате — выходим оттуда
            await LeaveCurrentRoom(creator);

            Room room = new Room(roomId);
            room.TryAddPlayer(creator);

            if (!_rooms.TryAdd(roomId, room))
            {
                Console.WriteLine($"[Room] Failed to add room {roomId}");
                return null;
            }

            _playerRoomMap[creator.UserId] = roomId;

            Console.WriteLine($"[Room] {creator.UserId} created room {roomId}");
            return roomId;
        }

        public async Task<JoinRoomResult> JoinRoom(ClientConnection player, string roomId)
        {
            if (!_rooms.TryGetValue(roomId, out Room room))
            {
                return JoinRoomResult.NotFound;
            }

            if (room.ContainsPlayer(player.UserId))
            {
                return JoinRoomResult.AlreadyInRoom;
            }

            if (room.IsFull)
            {
                return JoinRoomResult.Full;
            }

            // Если игрок уже в другой комнате — выходим
            await LeaveCurrentRoom(player);

            room.TryAddPlayer(player);
            _playerRoomMap[player.UserId] = roomId;

            Console.WriteLine($"[Room] {player.UserId} joined room {roomId}");

            // Уведомляем оппонента
            ClientConnection opponent = room.GetOpponent(player);
            if (opponent != null)
            {
                JoinRoomEventInfo notification = new JoinRoomEventInfo
                {
                    Type = PacketType.RoomEvent,
                    RoomId = roomId,
                    Event = RoomEvent.PlayerJoined,
                    UserId = player.UserId,
                    UserName = player.UserName
                };

                string json = JsonSerializer.Serialize(notification);
                await _connectionManager.SendTo(opponent, json);
            }

            return JoinRoomResult.Success;
        }

        public async Task LeaveRoom(ClientConnection player, string roomId)
        {
            if (!_rooms.TryGetValue(roomId, out Room room))
                return;

            if (!room.RemovePlayer(player))
                return;

            _playerRoomMap.TryRemove(player.UserId, out _);

            Console.WriteLine($"[Room] {player.UserId} left room {roomId}");

            // Уведомляем оппонента
            ClientConnection opponent = room.GetOpponent(player);
            if (opponent != null)
            {
                LeaveRoomEventInfo notification = new LeaveRoomEventInfo
                {
                    Type = PacketType.RoomEvent,
                    RoomId = roomId,
                    Event = RoomEvent.PlayerLeft,
                    UserId = player.UserId,
                    UserName = player.UserName
                };

                string json = JsonSerializer.Serialize(notification);
                await _connectionManager.SendTo(opponent, json);
            }

            // Удаляем пустую комнату
            if (room.IsEmpty)
            {
                _rooms.TryRemove(roomId, out _);

                // Уведомляем всех о закрытии комнаты
                var clusterEvent = new CloseRoomEventInfo
                {
                    Type = PacketType.ClusterEvent,
                    Event = ClusterRoomsEvent.RoomClosed,
                    RoomId = roomId
                };

                string json = JsonSerializer.Serialize(clusterEvent);
                await _connectionManager.SendToAllExcept(json, player);
            }
        }

        public async Task HandleDisconnect(ClientConnection player)
        {
            // if (string.IsNullOrEmpty(player.UserId))
            // {
            //     Console.WriteLine($"[RoomManager] LeaveCurrentRoom: player has no UserId (connection {player.ConnectionId})");
            //     return;
            // }
            // По идее проверка выше смысла не имеет, бо у нас в нашей архитектуре никогда не может быть тут равно нулл UserId

            await LeaveCurrentRoom(player);
        }

        public Room GetRoom(string roomId)
        {
            _rooms.TryGetValue(roomId, out Room room);
            return room;
        }

        public string GetPlayerRoom(string userId)
        {
            _playerRoomMap.TryGetValue(userId, out string roomId);
            return roomId;
        }

        private async Task LeaveCurrentRoom(ClientConnection player)
        {
            if (_playerRoomMap.TryGetValue(player.UserId, out string currentRoomId))
            {
                await LeaveRoom(player, currentRoomId);
            }
        }

        private async Task HandleReady(ClientConnection connection, PlayerReadyEventInfo packet)
        {            
            Room room = GetRoom(packet.RoomId);

            if (room == null || !room.ContainsPlayer(connection.UserId))
            {
                Console.WriteLine($"[RoomManager] PlayerReady: invalid room or player");
                return;
            }

            bool bothReady = room.SetReady(connection);

            if (!bothReady)
                return; // ждём второго
                
            AllReadyEventInfo readyNotif = new AllReadyEventInfo
            {
                Type = PacketType.RoomEvent,
                RoomId = packet.RoomId,
                Event = RoomEvent.AllReady,
            };

            string jsonNotif = JsonSerializer.Serialize(readyNotif);

            await _connectionManager.SendTo(room.PlayerWhite, jsonNotif);
            await _connectionManager.SendTo(room.PlayerBlack, jsonNotif);
            
            if (OnGameStartRequested != null)
            {
                var handlers = OnGameStartRequested.GetInvocationList();

                foreach (Func<string, Task> handler in handlers)
                {
                    await handler(packet.RoomId);
                }
            }
        }
    }

    public enum JoinRoomResult
    {
        Success,
        NotFound,
        Full,
        AlreadyInRoom
    }
}