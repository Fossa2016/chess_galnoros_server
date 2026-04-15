namespace ChessServer.WebSocket
{
    using System.Collections.Concurrent;
    using System.Text.Json;
    using ChessServer.Models;
    using ChessServer.WebSocket.Models;

    public class GameManager
    {
        private readonly ConcurrentDictionary<string, GameSession> _sessions = new();
        private readonly ConnectionManager _connectionManager;
        private readonly RoomManager _roomManager;

        public GameManager(
            ConnectionManager connectionManager,
            RoomManager roomManager)
        {
            _connectionManager = connectionManager;
            _roomManager = roomManager;

            _roomManager.OnGameStartRequested += StartGame;
        }

        public async Task StartGame(string roomId)
        {
            Room room = _roomManager.GetRoom(roomId);

            if (room == null || !room.IsFull)
            {
                Console.WriteLine($"[Game] Cannot start game in room {roomId}");
                return;
            }

            GameSession session = new GameSession(roomId);
            _sessions[roomId] = session;

            room.IsPlayingNow = true;

            GameStartedPacket packet = new GameStartedPacket
            {
                Type = PacketType.GameEvent,
                RoomId = roomId,
                Event = GameEvent.GameStarted,
                WhiteUserId = room.PlayerWhite.UserId,
                WhiteUserName = room.PlayerWhite.UserName,
                BlackUserId = room.PlayerBlack.UserId,
                BlackUserName = room.PlayerBlack.UserName,
            };

            string json = JsonSerializer.Serialize(packet);

            await _connectionManager.SendTo(room.PlayerWhite, json);
            await _connectionManager.SendTo(room.PlayerBlack, json);

            Console.WriteLine($"[Game] Started in room {roomId}: {room.PlayerWhite.UserName} (W) vs {room.PlayerBlack.UserName} (B)");
        }

        public async Task HandleGameEvent(ClientConnection connection, string json)
        {
            GameEventPacket basePacket = JsonSerializer.Deserialize<GameEventPacket>(json);

            switch (basePacket.Event)
            {
                case GameEvent.MoveMade:
                    await HandleMove(connection, json);
                    break;

                case GameEvent.GameEnded:                    
                    await HandleEndGamePacket(connection, json);                    
                    break;

                case GameEvent.DragUpdate:
                    await RelayToOpponent(connection, json);
                    break;

                case GameEvent.DragEnd:
                    await RelayToOpponent(connection, json);
                    break;

                case GameEvent.DrawRequest:
                    
                    Console.WriteLine($"Запрошена ничья!");
                    await RelayToOpponent(connection, json);
                    break;

                case GameEvent.DrawResponse:
                    await HandleDrawResponse(connection, json);
                    break;

                default:
                    Console.WriteLine($"[Game] Unknown game event: {basePacket.Event}");
                    break;
            }
        }

        public async Task HandleDisconnect(ClientConnection player)
        {
            string roomId = _roomManager.GetPlayerRoom(player.UserId);
Console.WriteLine(1);
            if (roomId == null)
                return;
Console.WriteLine(2);
            if (!_sessions.TryGetValue(roomId, out GameSession session))
                return;
Console.WriteLine(3);
            if (!session.IsActive)
                return;
Console.WriteLine(4);
            Room room = _roomManager.GetRoom(roomId);
            if (room == null)
                return;
Console.WriteLine(5);
            ClientConnection opponent = room.GetOpponent(player);

            await HandleEndGamePacket(roomId, GameEndReason.Disconnect, room.GetPlayerColor(opponent), player);
        }

        public void RemoveSession(string roomId)
        {
            _sessions.TryRemove(roomId, out _);
        }

        private async Task HandleMove(ClientConnection connection, string json)
        {
            MovePacket packet = JsonSerializer.Deserialize<MovePacket>(json);

            if (!_sessions.TryGetValue(packet.RoomId, out GameSession session))
            {
                await SendMoveError(connection, packet, "No active game");
                return;
            }

            if (!session.IsActive)
            {
                await SendMoveError(connection, packet, "Game is over");
                return;
            }

            Room room = _roomManager.GetRoom(packet.RoomId);

            if (room == null)
            {
                await SendMoveError(connection, packet, "Room not found");
                return;
            }

            if (!session.IsPlayerTurn(connection, room))
            {
                await SendMoveError(connection, packet, "Not your turn");
                return;
            }

            // Валидация хода — пока доверяем клиенту
            // В будущем здесь можно добавить серверную проверку

            session.AdvanceTurn();

            MoveResultPacket result = new MoveResultPacket
            {
                Type = PacketType.GameEvent,
                RoomId = packet.RoomId,
                Event = GameEvent.MoveMade,
                Success = true,
                From = packet.From,
                To = packet.To,
                Promotion = packet.Promotion,
                NextTurn = session.CurrentTurn,
            };

            string resultJson = JsonSerializer.Serialize(result);

            await _connectionManager.SendTo(room.GetOpponent(connection), resultJson);

            Console.WriteLine($"[Game] Room {packet.RoomId}: {connection.UserName} moved {packet.From}-{packet.To} (move #{session.MoveCount})");
        }

        // по идее этим пользуется только HandleDisconnect
        private async Task HandleEndGamePacket(string roomId, GameEndReason reason, PieceColor? winner, ClientConnection player)
        {
            if (!_sessions.TryGetValue(roomId, out GameSession session))
                return;

            session.End();

            Room room = _roomManager.GetRoom(roomId);

            GameEndedPacket packet = new GameEndedPacket
            {
                Type = PacketType.GameEvent,
                RoomId = roomId,
                Event = GameEvent.GameEnded,
                Reason = reason,
                Winner = winner,
            };

            string json = JsonSerializer.Serialize(packet);

            ClientConnection enemy = room?.GetOpponent(player);

            await _connectionManager.SendTo(enemy, json); // мы просто информируем второго игрока! У нас всегда КЛИЕНТ заканчивает игру

            _sessions.TryRemove(roomId, out _);

            Console.WriteLine($"[Game] Ended in room {roomId}: {reason}, winner: {winner}");
        }

        private async Task HandleEndGamePacket(ClientConnection player, string json)
        {
            GameEndedPacket gameEndedPacket = JsonSerializer.Deserialize<GameEndedPacket>(json);

            if (!_sessions.TryGetValue(gameEndedPacket.RoomId, out GameSession session))
                return;

            Console.WriteLine("Заканчивает игру " +  player.UserId + " путём " + gameEndedPacket.Reason);

            session.End();

            Room room = _roomManager.GetRoom(gameEndedPacket.RoomId);

            ClientConnection enemy = room?.GetOpponent(player);

            await _connectionManager.SendTo(enemy, json); // мы просто информируем второго игрока! У нас всегда КЛИЕНТ заканчивает игру

            _sessions.TryRemove(gameEndedPacket.RoomId, out _);

            Console.WriteLine($"[Game] Ended in room {gameEndedPacket.RoomId}: {gameEndedPacket.Reason}, winner: {gameEndedPacket.Winner}");
        }

        private async Task HandleDrawResponse(ClientConnection player, string json)
        {
            SuggestDrawResponse suggestDrawResponse = JsonSerializer.Deserialize<SuggestDrawResponse>(json);

            if (!_sessions.TryGetValue(suggestDrawResponse.RoomId, out GameSession session))
                return;

            if (suggestDrawResponse.IsAgree)
            {
                session.End();

                _sessions.TryRemove(suggestDrawResponse.RoomId, out _);

                Console.WriteLine($"Ничья была принята {player.UserId}!");
                
            }
            else
            {                
                Console.WriteLine($"Ничья была отвергнута со стороны {player.UserId}!");
            }

            await RelayToOpponent(player, json);

        }

        private async Task SendMoveError(ClientConnection connection, MovePacket original, string message)
        {
            MoveResultPacket errorResult = new MoveResultPacket
            {
                Type = PacketType.GameEvent,
                RoomId = original.RoomId,
                Event = GameEvent.MoveMade,
                Success = false,
                From = original.From,
                To = original.To,
                Message = message,
            };

            string json = JsonSerializer.Serialize(errorResult);
            await _connectionManager.SendTo(connection, json);
        }

        private async Task RelayToOpponent(ClientConnection sender, string json)
        {
            string roomId = _roomManager.GetPlayerRoom(sender.UserId);
            if (roomId == null) return;

            Room room = _roomManager.GetRoom(roomId);
            if (room == null) return;

            ClientConnection opponent = room.GetOpponent(sender);
            if (opponent == null) return;

            await _connectionManager.SendTo(opponent, json);
        }
    }
}