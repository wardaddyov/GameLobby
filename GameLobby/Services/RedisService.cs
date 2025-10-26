using System.Text.Json;
using GameLobby.Models;
using StackExchange.Redis;

namespace GameLobby.Services
{
    public class RedisService
    {
        private readonly IConnectionMultiplexer _redis;
        private const string LobbiesKey = "lobbies";
        private const string PlayersKey = "players";
        private const string TotalPlayersKey = "total_players";

        public RedisService(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        private IDatabase GetDatabase() => _redis.GetDatabase();

        public async Task<List<Lobby>> GetLobbiesAsync()
        {
            var db = GetDatabase();
            var lobbiesJson = await db.HashGetAllAsync(LobbiesKey);
            var lobbies = lobbiesJson
                .Select(entry => JsonSerializer.Deserialize<Lobby>(entry.Value))
                .Where(lobby => lobby != null)
                .ToList()!;
            return lobbies;
        }

        public async Task<Lobby?> GetLobbyAsync(int lobbyId)
        {
            var db = GetDatabase();
            var lobbyJson = await db.HashGetAsync(LobbiesKey, lobbyId.ToString());
            return lobbyJson.IsNull ? null : JsonSerializer.Deserialize<Lobby>(lobbyJson);
        }

        public async Task AddLobbyAsync(Lobby lobby)
        {
            var db = GetDatabase();
            var lobbyJson = JsonSerializer.Serialize(lobby);
            await db.HashSetAsync(LobbiesKey, lobby.Id.ToString(), lobbyJson);
        }

        public async Task AddPlayerAsync(Player player)
        {
            var db = GetDatabase();
            var playerJson = JsonSerializer.Serialize(player);
            await db.HashSetAsync(PlayersKey, player.Id.ToString(), playerJson);
            await db.StringIncrementAsync(TotalPlayersKey);
        }

        public async Task<long> GetTotalPlayersAsync()
        {
            var db = GetDatabase();
            var count = await db.StringGetAsync(TotalPlayersKey);
            return count.IsNull ? 0 : long.Parse(count);
        }

        public async Task UpdateLobbyAsync(Lobby lobby)
        {
            var db = GetDatabase();
            var lobbyJson = JsonSerializer.Serialize(lobby);
            await db.HashSetAsync(LobbiesKey, lobby.Id.ToString(), lobbyJson);
        }

        public async Task<int> GetNextLobbyIdAsync()
        {
            var db = GetDatabase();
            var lobbies = await GetLobbiesAsync();
            return lobbies.Any() ? lobbies.Max(l => l.Id) + 1 : 1;
        }

        public async Task<int> GetNextPlayerIdAsync()
        {
            var db = GetDatabase();
            var playersJson = await db.HashGetAllAsync(PlayersKey);
            var players = playersJson
                .Select(entry => JsonSerializer.Deserialize<Player>(entry.Value))
                .Where(p => p != null)
                .ToList()!;
            return players.Any() ? players.Max(p => p.Id) + 1 : 1;
        }
        
        public async Task RemovePlayerAsync(int playerId)
        {
            var db = GetDatabase();
            await db.HashDeleteAsync(PlayersKey, playerId.ToString());
            await db.StringDecrementAsync(TotalPlayersKey);
        }

        public async Task<Player?> GetPlayerAsync(int playerId)
        {
            var db = GetDatabase();
            var playerJson = await db.HashGetAsync(PlayersKey, playerId.ToString());
            return playerJson.IsNull ? null : JsonSerializer.Deserialize<Player>(playerJson);
        }
    }
}