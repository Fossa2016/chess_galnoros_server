namespace ChessServer.Services
{
    using System.Net.WebSockets;
    using ChessServer.Models;
    using ChessServer.WebSocket;

    public class ConnectionMonitorService
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        private readonly ConnectionManager _connectionManager;
        private CancellationTokenSource _cts;
        private readonly DisconnectHandler _disconnectHandler;

        public ConnectionMonitorService(ConnectionManager connectionManager, DisconnectHandler disconnectHandler)
        {
            _connectionManager = connectionManager;
            _disconnectHandler = disconnectHandler;
        }

        public void Start()
        {
            _cts = new CancellationTokenSource();
            _ = RunLoop(_cts.Token);
            Console.WriteLine("[Monitor] Started");
        }

        public void Stop()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            Console.WriteLine("[Monitor] Stopped");
        }

        private async Task RunLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    List<ClientConnection> stale =
                        _connectionManager.GetStaleConnections(Timeout);

                    foreach (var dead in stale)
                    {
                        Console.WriteLine($"[Monitor] Timeout: {dead.ConnectionId} (user: {dead.UserId})");
                        await CloseAndRemove(dead);
                    }

                    await Task.Delay(CheckInterval, token);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Monitor] Error: {ex.Message}");
                }
            }
        }

        private async Task CloseAndRemove(ClientConnection connection)
        {
            try
            {
                if (connection.Socket.State == WebSocketState.Open ||
                    connection.Socket.State == WebSocketState.CloseReceived)
                {
                    await connection.Socket.CloseAsync(
                        WebSocketCloseStatus.EndpointUnavailable,
                        "Timeout",
                        CancellationToken.None);
                }
            }
            catch { }
            
            await _disconnectHandler.HandleDisconnect(connection);
        }
    }
}