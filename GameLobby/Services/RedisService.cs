using System.Text.Json;
using GameLobby.Dto;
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

        public async Task<IEnumerable<Lobby>> GetLobbiesAsync()
        {
            var db = GetDatabase();
            const string script = @"
                local lobbyEntries = redis.call('HGETALL', 'lobby')
                local result = {}

                for i = 1, #lobbyEntries, 2 do
                    local lobbyId = lobbyEntries[i]
                    local lobbyData = lobbyEntries[i+1]
                    
                    table.insert(result, lobbyId)
                    table.insert(result, lobbyData)
                end

                return result
            ";
    
            var result = (RedisResult[])await db.ScriptEvaluateAsync(script);
            var lobbies = new List<Lobby>();
    
            // Process the result - it returns [id1, json1, id2, json2, ...]
            for (int i = 0; i < result.Length; i += 2)
            {
                var lobbyId = (string)result[i];
                var lobbyJson = (string)result[i + 1];
                var lobby = JsonSerializer.Deserialize<Lobby>(lobbyJson);
                lobbies.Add(lobby);
            }
    
            return lobbies;
        }
        
        public async Task<bool> AddLobbyAsync(Lobby lobby)
        {
            var db = GetDatabase();
            const string script = @"
                                    local count = tonumber(redis.call('GET', KEYS[1]) or '0')
                                    if count >= 64 then
                                        return 0
                                    end
                                    redis.call('HSET', 'lobby', ARGV[1], ARGV[2])
                                    return 1
                                    ";
            
            var result = (int)await db.ScriptEvaluateAsync(script, 
                keys: new RedisKey[] { TotalPlayersKey, "lobby" },
                values: new RedisValue[] { lobby.Id.ToString(), JsonSerializer.Serialize(lobby) });
            return result == 1;
        }
        
        public async Task<long> GetTotalPlayersAsync()
        {
            var db = GetDatabase();
            var count = await db.StringGetAsync(TotalPlayersKey);
            return count.IsNull ? 0 : long.Parse(count);
        }

        public async Task<int?> JoinLobbyAsync(Guid lobbyId, Player player, int maxPlayers = 64)
        {
            var db = _redis.GetDatabase();
            var script = @"
            -- Check if lobby exists by checking if the set 'lobby:<lobbyId>:players' exists
            if redis.call('HEXISTS', 'lobby', ARGV[2]) == 0 then
                return -1
            end
            local total = tonumber(redis.call('GET', KEYS[1]) or '0')
            if total >= tonumber(ARGV[3]) then
                return 0
            end
            local pid = redis.call('INCR', KEYS[2])
            redis.call('HSET', 'players', pid, ARGV[1])
            redis.call('SADD', 'lobby:' .. ARGV[2] .. ':players', pid)
            redis.call('INCR', KEYS[1])
            return pid
        ";

            var serializedPlayer = JsonSerializer.Serialize(player);
            var result = (long)await db.ScriptEvaluateAsync(script,
                keys: new RedisKey[] { "total_players", "next_player_id" },
                values: new RedisValue[] { serializedPlayer, lobbyId.ToString(), maxPlayers });
            
            return (int)result; // Return null if lobby is full, otherwise return player ID
        }
    }
}