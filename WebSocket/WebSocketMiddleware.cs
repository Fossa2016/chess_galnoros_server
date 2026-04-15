namespace ChessServer.WebSocket
{
    using System.Collections.Concurrent;
    using System.Net.WebSockets;
    using System.Text;
    using ChessServer.Models;

    public class WebSocketMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ConnectionManager _connectionManager;
        private readonly MessageRouter _messageRouter;

        public WebSocketMiddleware(
            RequestDelegate next,
            ConnectionManager connectionManager,
            MessageRouter messageRouter)
        {
            _next = next;
            _connectionManager = connectionManager;
            _messageRouter = messageRouter;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path != "/ws")
            {
                await _next(context);
                return;
            }

            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                return;
            }

            System.Net.WebSockets.WebSocket socket =
                await context.WebSockets.AcceptWebSocketAsync();

            ClientConnection connection = new(socket);

            Console.WriteLine($"[WS] New connection: {connection.ConnectionId}");

            try
            {
                await ProcessConnection(connection);
            }
            finally
            {
                await HandleDisconnect(connection);
            }
        }

        private async Task ProcessConnection(ClientConnection connection)
        {
            var queue = new ConcurrentQueue<string>();

            Task readerTask = RunReaderLoop(connection, queue);
            Task consumerTask = RunConsumerLoop(connection, queue);

            await Task.WhenAll(readerTask, consumerTask);
        }

        private async Task RunReaderLoop(
            ClientConnection connection,
            ConcurrentQueue<string> queue)
        {
            byte[] buffer = new byte[1024 * 16];

            try
            {
                while (connection.IsAlive)
                {
                    connection.Touch();

                    string message = await ReceiveFullMessage(connection.Socket, buffer);

                    if (message == null)
                        break;

                    queue.Enqueue(message);
                }
            }
            catch (WebSocketException ex)
            {
                Console.WriteLine($"[WS] Reader error ({connection.ConnectionId}): {ex.Message}");
            }
            finally
            {
                // Сигнал consumer-у что чтение закончено
                queue.Enqueue(null);
            }
        }

        private async Task RunConsumerLoop(
            ClientConnection connection,
            ConcurrentQueue<string> queue)
        {
            try
            {
                while (true)
                {
                    //Console.WriteLine(3.5);
                    if (queue.TryDequeue(out string message))
                    {
                        if (message == null)
                            break;
                        await _messageRouter.Route(connection, message);
                    }
                    else
                    {
                        await Task.Delay(1);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WS] Consumer error ({connection.ConnectionId}): {ex.Message}");
            }
        }

        private async Task<string> ReceiveFullMessage(
            System.Net.WebSockets.WebSocket socket,
            byte[] buffer)
        {
            using MemoryStream stream = new();

            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return null;                    
                }

                stream.Write(buffer, 0, result.Count);

            } while (!result.EndOfMessage);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private async Task HandleDisconnect(ClientConnection connection)
        {
            Console.WriteLine($"[WS] Disconnected: {connection.ConnectionId}");

            await _messageRouter.HandleDisconnect(connection);
            _connectionManager.Remove(connection);

            if (connection.Socket.State == WebSocketState.Open ||
                connection.Socket.State == WebSocketState.CloseReceived)
            {
                try
                {
                    await connection.Socket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Server closing connection",
                        CancellationToken.None);
                }
                catch { }
            }
        }
    }
}