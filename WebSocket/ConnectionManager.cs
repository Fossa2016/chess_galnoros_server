namespace ChessServer.WebSocket
{
    using System.Collections.Concurrent;
    using System.Net.WebSockets;
    using System.Text;
    using ChessServer.Models;

    public class ConnectionManager
    {
        private readonly ConcurrentDictionary<string, ClientConnection> _connections = new();

        public void Add(ClientConnection connection)
        {
            _connections[connection.ConnectionId] = connection;
            Console.WriteLine($"[ConnectionManager] Added: {connection.ConnectionId}, total: {_connections.Count}");
        }

        public void Remove(ClientConnection connection)
        {
            _connections.TryRemove(connection.ConnectionId, out _);
            Console.WriteLine($"[ConnectionManager] Removed: {connection.ConnectionId}, total: {_connections.Count}");
        }

        public ClientConnection GetByUserId(string userId)
        {
            return _connections.Values
                .FirstOrDefault(c => c.UserId == userId);
        }

        public List<ClientConnection> GetAll()
        {
            return _connections.Values.ToList();
        }

        public List<ClientConnection> GetStaleConnections(TimeSpan timeout)
        {
            DateTime cutoff = DateTime.UtcNow - timeout;

            return _connections.Values
                .Where(c => c.LastSeenUtc < cutoff)
                .ToList();
        }

        public async Task SendTo(ClientConnection connection, string json)
        {
            if (!connection.IsAlive)
                return;

            byte[] bytes = Encoding.UTF8.GetBytes(json);

            try
            {
                await connection.Socket.SendAsync(
                    bytes,
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConnectionManager] Send failed ({connection.ConnectionId}): {ex.Message}");
            }
        }

        public async Task SendToAll(string json)
        {
            foreach (var connection in _connections.Values)
            {
                await SendTo(connection, json);
            }
        }

        public async Task SendToAllExcept(string json, ClientConnection except)
        {
            foreach (var connection in _connections.Values)
            {
                if (connection.ConnectionId == except.ConnectionId)
                    continue;

                await SendTo(connection, json);
            }
        }
    }
}