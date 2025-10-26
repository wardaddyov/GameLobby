using GameLobby.Services;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container *before* building the app
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddOpenApi();

// Configure Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = Environment.GetEnvironmentVariable("Redis") ?? builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    return ConnectionMultiplexer.Connect(configuration);
});



builder.Services.AddSingleton<RedisService>();
builder.Services.AddSingleton<WebSocketService>();



var app = builder.Build(); // Build the app after all services are registered

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// WebSocket endpoint
app.UseWebSockets();
app.Map("/ws/player-count", async context =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        var webSocketService = context.RequestServices.GetRequiredService<WebSocketService>();
        var redisService = context.RequestServices.GetRequiredService<RedisService>();
        await webSocketService.HandleWebSocketAsync(webSocket, redisService.GetTotalPlayersAsync);
    }
    else
    {
        context.Response.StatusCode = 400;
    }
});

app.UseHttpsRedirection();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();