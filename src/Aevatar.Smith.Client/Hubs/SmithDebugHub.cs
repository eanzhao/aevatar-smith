using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Aevatar.Smith.Core;
using Aevatar.Smith.Core.Models;
using Aevatar.Smith.Core.DTOs;

namespace Aevatar.Smith.Client.Hubs;

/// <summary>
/// SignalR Hub for real-time debugging communication
/// </summary>
public class SmithDebugHub : Hub
{
    private readonly ILogger<SmithDebugHub> _logger;
    private readonly ISmithDebugService _debugService;
    private readonly ISmithChatService _chatService;

    public SmithDebugHub(
        ILogger<SmithDebugHub> logger,
        ISmithDebugService debugService,
        ISmithChatService chatService)
    {
        _logger = logger;
        _debugService = debugService;
        _chatService = chatService;
    }

    /// <summary>
    /// Join a debug session group
    /// </summary>
    /// <param name="sessionId">Session ID to join</param>
    public async Task JoinDebugSession(string sessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"debug_{sessionId}");
        _logger.LogInformation("Connection {ConnectionId} joined debug session {SessionId}", 
            Context.ConnectionId, sessionId);
    }

    /// <summary>
    /// Leave a debug session group
    /// </summary>
    /// <param name="sessionId">Session ID to leave</param>
    public async Task LeaveDebugSession(string sessionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"debug_{sessionId}");
        _logger.LogInformation("Connection {ConnectionId} left debug session {SessionId}", 
            Context.ConnectionId, sessionId);
    }

    /// <summary>
    /// Join a chat session group
    /// </summary>
    /// <param name="sessionId">Session ID to join</param>
    public async Task JoinChatSession(string sessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"chat_{sessionId}");
        _logger.LogInformation("Connection {ConnectionId} joined chat session {SessionId}", 
            Context.ConnectionId, sessionId);
    }

    /// <summary>
    /// Leave a chat session group
    /// </summary>
    /// <param name="sessionId">Session ID to leave</param>
    public async Task LeaveChatSession(string sessionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"chat_{sessionId}");
        _logger.LogInformation("Connection {ConnectionId} left chat session {SessionId}", 
            Context.ConnectionId, sessionId);
    }

    /// <summary>
    /// Send a chat message with streaming response
    /// </summary>
    /// <param name="request">Chat message request</param>
    public async Task SendChatMessage(SendChatMessageRequest request)
    {
        try
        {
            // Send the message and stream the response
            var response = await _chatService.SendMessageStreamingAsync(request, async chunk =>
            {
                await Clients.Group($"chat_{request.SessionId}").SendAsync("ChatChunk", chunk);
            });

            await Clients.Group($"chat_{request.SessionId}").SendAsync("ChatResponse", response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message from connection {ConnectionId}", 
                Context.ConnectionId);
            
            await Clients.Caller.SendAsync("Error", new { message = ex.Message });
        }
    }

    /// <summary>
    /// Execute an event for debugging
    /// </summary>
    /// <param name="request">Execute event request</param>
    public async Task ExecuteEvent(ExecuteEventRequest request)
    {
        try
        {
            var result = await _debugService.ExecuteEventAsync(request);
            await Clients.Group($"debug_{request.SessionId}").SendAsync("EventExecuted", result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing event from connection {ConnectionId}", 
                Context.ConnectionId);
            
            await Clients.Caller.SendAsync("Error", new { message = ex.Message });
        }
    }

    /// <summary>
    /// Handle client connection
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Handle client disconnection
    /// </summary>
    /// <param name="exception">Disconnect exception if any</param>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}

/// <summary>
/// Helper class for sending notifications to SignalR clients
/// </summary>
public class SmithHubNotificationService
{
    private readonly IHubContext<SmithDebugHub> _hubContext;
    private readonly ILogger<SmithHubNotificationService> _logger;

    public SmithHubNotificationService(
        IHubContext<SmithDebugHub> hubContext,
        ILogger<SmithHubNotificationService> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Send debug event to all clients in a debug session
    /// </summary>
    public async Task SendDebugEventAsync(string sessionId, DebugEvent debugEvent)
    {
        try
        {
            await _hubContext.Clients.Group($"debug_{sessionId}")
                .SendAsync("DebugEvent", debugEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending debug event for session {SessionId}", sessionId);
        }
    }

    /// <summary>
    /// Send chat chunk to all clients in a chat session
    /// </summary>
    public async Task SendChatChunkAsync(string sessionId, ChatChunk chunk)
    {
        try
        {
            await _hubContext.Clients.Group($"chat_{sessionId}")
                .SendAsync("ChatChunk", chunk);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending chat chunk for session {SessionId}", sessionId);
        }
    }

    /// <summary>
    /// Send notification to all connected clients
    /// </summary>
    public async Task SendGlobalNotificationAsync(string message, string type = "info")
    {
        try
        {
            await _hubContext.Clients.All.SendAsync("GlobalNotification", new { message, type });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending global notification");
        }
    }
}