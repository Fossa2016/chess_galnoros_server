namespace ChessServer.Models
{
    using System.Net.WebSockets;

    public class ClientConnection
    {
        public string ConnectionId { get; }
        public string UserId { get; set; }
        public string UserName { get; set; }
        public WebSocket Socket { get; set; }
        public DateTime LastSeenUtc { get; private set; }

        private readonly object _lock = new();

        public ClientConnection(WebSocket socket)
        {
            ConnectionId = Guid.NewGuid().ToString();
            Socket = socket;
            Touch();
        }

        public void Touch()
        {
            lock (_lock)
            {
                LastSeenUtc = DateTime.UtcNow;
            }
        }

        public bool IsAlive =>
            Socket != null &&
            Socket.State == WebSocketState.Open;
    }
}