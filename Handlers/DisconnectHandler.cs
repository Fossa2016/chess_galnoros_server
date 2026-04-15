namespace ChessServer.WebSocket
{
    using ChessServer.Models;

    public class DisconnectHandler
    {
        private readonly GameManager _gameManager;
        private readonly RoomManager _roomManager;
        private readonly ConnectionManager _connectionManager;

        public DisconnectHandler(
            GameManager gameManager,
            RoomManager roomManager,
            ConnectionManager connectionManager)
        {
            _gameManager = gameManager;
            _roomManager = roomManager;
            _connectionManager = connectionManager;
        }

        public async Task HandleDisconnect(ClientConnection connection)
        {
            await _gameManager.HandleDisconnect(connection);
            await _roomManager.HandleDisconnect(connection);
            _connectionManager.Remove(connection);
        }
    }
}