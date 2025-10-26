namespace GameLobby.Models;

public class Player
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int LobbyId { get; set; }
    public Lobby? Lobby { get; set; }
}