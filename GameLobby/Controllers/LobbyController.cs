using GameLobby.Dto;
using GameLobby.Models;
using GameLobby.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameLobby.Controllers;

    [ApiController]
    [Route("api/[controller]")]
public class LobbyController : ControllerBase
{
        private readonly RedisService _redisService;
        private readonly WebSocketService _webSocketService;

        public LobbyController(RedisService redisService, WebSocketService webSocketService)
        {
            _redisService = redisService;
            _webSocketService = webSocketService;
        }

        // GET: api/lobby
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Lobby>>> GetLobbies()
        {
            var lobbies = await _redisService.GetLobbiesAsync();
            return Ok(lobbies);
        }

        // POST: api/lobby
        [HttpPost]
        public async Task<IActionResult> CreateLobby([FromBody] string lobbyName)
        {
            var success = await _redisService.AddLobbyAsync(new Lobby(){Name = lobbyName, Id = Guid.NewGuid()});

            if (success)
                return Ok("New lobby has been created");
            
            return BadRequest("Servers have reached maximum capacity of players");
        }

        [HttpPost("join")]
        public async Task<IActionResult> JoinLobby([FromBody] JoinLobbyDto request)
        {
            var player = new Player { Name = request.PlayerName };
            var playerId = await _redisService.JoinLobbyAsync(request.LobbyId, player);

            switch (playerId)
            {
                case 0:
                    return BadRequest("Server is full");
                case -1:
                    return NotFound("Lobby does not exist");
                default:
                    await _webSocketService.BroadcastPlayerCountAsync(await _redisService.GetTotalPlayersAsync());
                    return Ok($"Joined lobby {request.LobbyId} as player {playerId}");
            }
        }
    }
