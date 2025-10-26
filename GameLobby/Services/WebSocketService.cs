using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace GameLobby.Services
{
    public class WebSocketService
    {
        private readonly ConcurrentDictionary<Guid, WebSocket> _sockets = new ConcurrentDictionary<Guid, WebSocket>();

        public async Task HandleWebSocketAsync(WebSocket webSocket, Func<Task<long>> getTotalPlayers)
        {
            var socketId = Guid.NewGuid();
            _sockets.TryAdd(socketId, webSocket);

            try
            {
                // Send initial player count
                var initialCount = await getTotalPlayers();
                await SendMessageAsync(webSocket, $"Total players: {initialCount}");

                // Keep the WebSocket open
                var buffer = new byte[1024 * 4];
                while (webSocket.State == WebSocketState.Open)
                {
                    var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by client", CancellationToken.None);
                        _sockets.TryRemove(socketId, out _);
                        break;
                    }
                }
            }
            catch (Exception)
            {
                _sockets.TryRemove(socketId, out _);
            }
        }

        public async Task BroadcastPlayerCountAsync(long totalPlayers)
        {
            var message = $"Total players: {totalPlayers}";
            var tasks = _sockets.Values
                .Where(ws => ws.State == WebSocketState.Open)
                .Select(ws => SendMessageAsync(ws, message));
            await Task.WhenAll(tasks);
        }

        private async Task SendMessageAsync(WebSocket webSocket, string message)
        {
            if (webSocket.State == WebSocketState.Open)
            {
                var bytes = Encoding.UTF8.GetBytes(message);
                await webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
    }
}