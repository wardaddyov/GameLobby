using GameLobby.Dto;
using GameLobby.Models;
using GameLobby.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameLobby.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
public class LobbyController : ControllerBase
    {
        private readonly RedisService _redisService;
        private readonly WebSocketService _webSocketService;
        private const int MaxTotalPlayers = 64;

        public LobbyController(RedisService redisService, WebSocketService webSocketService)
        {
            _redisService = redisService;
            _webSocketService = webSocketService;
        }

        // GET: api/lobby
        [HttpGet]
        public async Task<ActionResult<IEnumerable<LobbyDto>>> GetLobbies()
        {
            var lobbies = await _redisService.GetLobbiesAsync();
            var lobbyDtos = lobbies.Select(l => new LobbyDto
            {
                Id = l.Id,
                Name = l.Name,
                Players = l.Players.Select(p => new PlayerDto
                {
                    Id = p.Id,
                    Name = p.Name
                }).ToList()
            }).ToList();

            return Ok(lobbyDtos);
        }

        // POST: api/lobby
        [HttpPost]
        public async Task<ActionResult<LobbyDto>> CreateLobby([FromBody] string lobbyName)
        {
            var totalPlayers = await _redisService.GetTotalPlayersAsync();
            if (totalPlayers >= MaxTotalPlayers)
            {
                return BadRequest("Cannot create new lobby: Maximum player limit (64) reached.");
            }

            var lobby = new Lobby
            {
                Id = await _redisService.GetNextLobbyIdAsync(),
                Name = string.IsNullOrEmpty(lobbyName) ? $"Lobby-{Guid.NewGuid().ToString().Substring(0, 8)}" : lobbyName,
                Players = new List<Player>()
            };

            await _redisService.AddLobbyAsync(lobby);

            var lobbyDto = new LobbyDto
            {
                Id = lobby.Id,
                Name = lobby.Name,
                Players = new List<PlayerDto>()
            };

            return CreatedAtAction(nameof(GetLobbies), new { id = lobby.Id }, lobbyDto);
        }

        // POST: api/lobby/join
        [HttpPost("join")]
        public async Task<ActionResult<LobbyDto>> JoinLobby([FromBody] string playerName)
        {
            var totalPlayers = await _redisService.GetTotalPlayersAsync();
            if (totalPlayers >= MaxTotalPlayers)
            {
                return BadRequest("Cannot join: Maximum player limit (64) reached.");
            }

            var lobbies = await _redisService.GetLobbiesAsync();
            Lobby selectedLobby;
            if (!lobbies.Any())
            {
                selectedLobby = new Lobby
                {
                    Id = await _redisService.GetNextLobbyIdAsync(),
                    Name = $"Lobby-{Guid.NewGuid().ToString().Substring(0, 8)}",
                    Players = new List<Player>()
                };
                await _redisService.AddLobbyAsync(selectedLobby);
            }
            else
            {
                var random = new Random();
                selectedLobby = lobbies[random.Next(lobbies.Count)];
            }

            var player = new Player
            {
                Id = await _redisService.GetNextPlayerIdAsync(),
                Name = string.IsNullOrEmpty(playerName) ? $"Player-{Guid.NewGuid().ToString().Substring(0, 8)}" : playerName,
                LobbyId = selectedLobby.Id
            };

            selectedLobby.Players.Add(player);
            await _redisService.AddPlayerAsync(player);
            await _redisService.UpdateLobbyAsync(selectedLobby);

            // Broadcast updated player count
            await _webSocketService.BroadcastPlayerCountAsync(totalPlayers + 1);

            var lobbyDto = new LobbyDto
            {
                Id = selectedLobby.Id,
                Name = selectedLobby.Name,
                Players = selectedLobby.Players.Select(p => new PlayerDto
                {
                    Id = p.Id,
                    Name = p.Name
                }).ToList()
            };

            return Ok(lobbyDto);
        }

        // DELETE: api/lobby/leave/{playerId}
        [HttpDelete("leave/{playerId}")]
        public async Task<IActionResult> LeaveLobby(int playerId)
        {
            var player = await _redisService.GetPlayerAsync(playerId);
            if (player == null)
            {
                return NotFound("Player not found.");
            }

            var lobby = await _redisService.GetLobbyAsync(player.LobbyId);
            if (lobby == null)
            {
                return NotFound("Lobby not found.");
            }

            lobby.Players.RemoveAll(p => p.Id == playerId);
            await _redisService.RemovePlayerAsync(playerId);
            await _redisService.UpdateLobbyAsync(lobby);

            // Broadcast updated player count
            var totalPlayers = await _redisService.GetTotalPlayersAsync();
            await _webSocketService.BroadcastPlayerCountAsync(totalPlayers);

            return NoContent();
        }
    }
}
           // return Ok($"You have joined the lobby with ID {selectedLobby.Id}. Current player count: {selectedLobby.Players.Count}");
