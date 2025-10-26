using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using StackExchange.Redis;

namespace GameLobby.Services
{
    public class WebSocketService
    {
        private readonly ConcurrentDictionary<Guid, WebSocket> _sockets = new();
        private readonly IConnectionMultiplexer _redis;
        private const string PlayerCountChannel = "player_count_updates";

        public WebSocketService(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public async Task InitializeAsync()
        {
            var subscriber = _redis.GetSubscriber();
            await subscriber.SubscribeAsync(PlayerCountChannel, async (channel, message) =>
            {
                await BroadcastPlayerCountAsync(long.Parse(message), publishToRedis: false);
            });
        }

        public async Task HandleWebSocketAsync(WebSocket webSocket, Func<Task<long>> getTotalPlayers)
        {
            var id = Guid.NewGuid();
            _sockets.TryAdd(id, webSocket);

            try
            {
                var count = await getTotalPlayers();
                await SendMessageAsync(webSocket, $"Total players: {count}");

                var buffer = new byte[1024 * 4];
                while (webSocket.State == WebSocketState.Open)
                {
                    var result = await webSocket.ReceiveAsync(buffer, CancellationToken.None);
                    if (result.MessageType == WebSocketMessageType.Close)
                        break;
                }
            }
            finally
            {
                _sockets.TryRemove(id, out _);
                if (webSocket.State != WebSocketState.Closed)
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
            }
        }

        public async Task BroadcastPlayerCountAsync(long totalPlayers, bool publishToRedis = true)
        {
            if (publishToRedis)
            {
                var subscriber = _redis.GetSubscriber();
                await subscriber.PublishAsync(PlayerCountChannel, totalPlayers);
            }

            var message = $"Total players: {totalPlayers}";
            var tasks = new List<Task>();

            foreach (var (id, ws) in _sockets)
            {
                if (ws.State == WebSocketState.Open)
                    tasks.Add(SendMessageAsync(ws, message));
                else
                    _sockets.TryRemove(id, out _);
            }

            await Task.WhenAll(tasks);
        }

        private static async Task SendMessageAsync(WebSocket socket, string message)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
}
