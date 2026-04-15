namespace ChessServer.WebSocket
{
    using System.Text.Json;
    using ChessServer.Models;
    using ChessServer.Models.DB;
    using ChessServer.Services;
    using ChessServer.WebSocket.Models;
    using Microsoft.EntityFrameworkCore;

    public class MessageRouter
    {
        private readonly ConnectionManager _connectionManager;
        private readonly TokenService _tokenService;
        private readonly RoomManager _roomManager;
        private readonly GameManager _gameManager;
        private readonly DisconnectHandler _disconnectHandler;

        public MessageRouter(
            ConnectionManager connectionManager,
            TokenService tokenService,
            RoomManager roomManager,
            GameManager gameManager,
            DisconnectHandler disconnectHandler)
        {
            _connectionManager = connectionManager;
            _tokenService = tokenService;
            _roomManager = roomManager;
            _gameManager = gameManager;
            _disconnectHandler = disconnectHandler;
        }

        public async Task Route(ClientConnection connection, string json)
        {
            try
            {
                BasePacket packet = JsonSerializer.Deserialize<BasePacket>(json);
                PacketType type = packet.Type;

                if (connection.UserId == null &&
                    type != PacketType.Connect &&
                    type != PacketType.Ping)
                {            
                    Console.WriteLine($"[Router] Not authorized, rejecting {type}");
                    await connection.Socket.CloseAsync(
                        System.Net.WebSockets.WebSocketCloseStatus.PolicyViolation,
                        "Authorize first",
                        CancellationToken.None);
                    return;
                }

                switch (type)
                {
                    case PacketType.Ping:
                        break;

                    case PacketType.Connect:
                        await HandleConnect(connection, json);
                        break;

                    case PacketType.CreateRoom:
                        await HandleCreateRoom(connection, json);
                        break;

                    case PacketType.JoinRoom:
                        await HandleJoinRoom(connection, json);
                        break;

                    case PacketType.CloseRoom:
                        await HandleCloseRoom(connection, json);
                        break;

                    case PacketType.RoomListRequest:
                        //await HandleRequestRoomList(connection);
                        await HandleRequestAvailableRoomList(connection);
                        break;

                    case PacketType.RoomEvent:
                        await _roomManager.HandleRoomEvent(connection, json);
                        break;
                    case PacketType.GameEvent:
                        await _gameManager.HandleGameEvent(connection, json);
                        break;

                    default:
                        Console.WriteLine($"[Router] Unknown packet type: {type}");
                        break;
                }
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[Router] JSON error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Router] Error: {ex.Message}");
                Console.WriteLine($"[Router] Error: {ex.StackTrace}");
                Console.WriteLine($"[Router] Error: {ex.Data}");
            }
        }


        public async Task HandleDisconnect(ClientConnection connection)
        {
            await _disconnectHandler.HandleDisconnect(connection);
        }

        private async Task HandleConnect(ClientConnection connection, string json)
        {
            var packet = JsonSerializer.Deserialize<ConnectPacket>(json);

            string userId = _tokenService.GetUserIdFromToken(packet.Token);

            if (string.IsNullOrEmpty(userId))
            {
                await connection.Socket.CloseAsync(
                    System.Net.WebSockets.WebSocketCloseStatus.PolicyViolation,
                    "Invalid token",
                    CancellationToken.None);
                return;
            }

            using var db = new AppDBContext();
            
            UserDB user = await db.Users.FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                await connection.Socket.CloseAsync(
                    System.Net.WebSockets.WebSocketCloseStatus.PolicyViolation,
                    "User not found",
                    CancellationToken.None);
                return;
            }

            connection.UserId = userId;
            connection.UserName = user.Name;

            _connectionManager.Add(connection);

            BasePacket response = new BasePacket { Type = PacketType.ConnectResult };
            string responseJson = JsonSerializer.Serialize(response);
            
            await _connectionManager.SendTo(connection, responseJson);

            Console.WriteLine($"[Router] Authorized: {userId} ({user.Name})");
        }

        private async Task HandleCreateRoom(ClientConnection connection, string json)
        {
            CreateRoomRequest packet = JsonSerializer.Deserialize<CreateRoomRequest>(json);

            string roomId = await _roomManager.CreateRoom(connection);
            bool success = !string.IsNullOrEmpty(roomId);

            CreateRoomResponse response = new CreateRoomResponse
            {
                Type = PacketType.CreateRoom,
                RoomId = roomId,
                Success = success,
                AssignedColor = success ? PieceColor.White : null,
                Message = success ? "Room created" : "Failed to create room"
            };

            string responseJson = JsonSerializer.Serialize(response);
            await _connectionManager.SendTo(connection, responseJson);

            CreateRoomEventInfo clusterEvent = new CreateRoomEventInfo
            {
                Type = PacketType.ClusterEvent,
                Event = ClusterRoomsEvent.RoomCreated,
                UserName = connection.UserName,
                RoomId = roomId
            };

            string clusterEventJson = JsonSerializer.Serialize(clusterEvent);
            await _connectionManager.SendToAllExcept(clusterEventJson, connection);
        }

        private async Task HandleJoinRoom(ClientConnection connection, string json)
        {
            JoinRoomRequest packet = JsonSerializer.Deserialize<JoinRoomRequest>(json);

            JoinRoomResult result = await _roomManager.JoinRoom(connection, packet.RoomId);

            JoinRoomResponse response = new JoinRoomResponse
            {
                Type = PacketType.JoinRoom,
                RoomId = packet.RoomId,
                Success = result == JoinRoomResult.Success,
                AssignedColor = result == JoinRoomResult.Success ? PieceColor.Black : null,
                Message = result switch
                {
                    JoinRoomResult.Success => "Joined room",
                    JoinRoomResult.NotFound => "Room not found",
                    JoinRoomResult.Full => "Room is full",
                    JoinRoomResult.AlreadyInRoom => "Already in this room",
                    _ => "Unknown error"
                }
            };

            string responseJson = JsonSerializer.Serialize(response);
            await _connectionManager.SendTo(connection, responseJson);
        }

        private async Task HandleCloseRoom(ClientConnection connection, string json)
        {
            var packet = JsonSerializer.Deserialize<CloseRoomRequest>(json);

            await _roomManager.LeaveRoom(connection, packet.RoomId);

            var response = new CloseRoomResponse
            {
                Type = PacketType.CloseRoom,
                RoomId = packet.RoomId,
                Success = true,
                Message = "Room closed"
            };

            string responseJson = JsonSerializer.Serialize(response);
            await _connectionManager.SendTo(connection, responseJson);

            CloseRoomEventInfo clusterEvent = new CloseRoomEventInfo
            {
                Type = PacketType.ClusterEvent,
                Event = ClusterRoomsEvent.RoomClosed,
                RoomId = packet.RoomId
            };

            string clusterEventJson = JsonSerializer.Serialize(clusterEvent);
            await _connectionManager.SendToAllExcept(clusterEventJson, connection);
        }

        private async Task HandleRequestRoomList(ClientConnection connection)
        {
            RoomListResponse response = _roomManager.GetAllRoomList();

            string json = JsonSerializer.Serialize(response);

            Console.WriteLine($"[Router] Sending to {connection.UserId} room list");

            await _connectionManager.SendTo(connection, json);
        }

        private async Task HandleRequestAvailableRoomList(ClientConnection connection)
        {
            RoomListResponse response = _roomManager.GetAvailableRoomList();

            string json = JsonSerializer.Serialize(response);

            Console.WriteLine($"[Router] Sending to {connection.UserId} room list");

            await _connectionManager.SendTo(connection, json);
        }
    }
}