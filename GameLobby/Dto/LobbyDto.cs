namespace GameLobby.Dto;

public class LobbyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<PlayerDto> Players { get; set; } = new List<PlayerDto>();
}