using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Aevatar.Smith.Core;
using Aevatar.Smith.Core.Models;
using Aevatar.Smith.Core.DTOs;

namespace Aevatar.Smith.Client.Controllers;

/// <summary>
/// API controller for AI GAgent chat functionality
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly ISmithChatService _chatService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        ISmithChatService chatService,
        ILogger<ChatController> logger)
    {
        _chatService = chatService;
        _logger = logger;
    }

    /// <summary>
    /// Start a new chat session
    /// </summary>
    [HttpPost("sessions")]
    public async Task<ActionResult<ChatSessionInfo>> StartChatSession([FromBody] StartChatSessionRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.GAgentTypeName))
            {
                return BadRequest(new { error = "GAgent type name is required" });
            }

            var sessionInfo = await _chatService.StartChatSessionAsync(request);
            return Ok(sessionInfo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting chat session for {TypeName}", request.GAgentTypeName);
            return StatusCode(500, new { error = "Failed to start chat session", details = ex.Message });
        }
    }

    /// <summary>
    /// Stop a chat session
    /// </summary>
    [HttpDelete("sessions/{sessionId}")]
    public async Task<ActionResult> StopChatSession(string sessionId)
    {
        try
        {
            var success = await _chatService.StopChatSessionAsync(sessionId);
            if (!success)
            {
                return NotFound(new { error = $"Chat session '{sessionId}' not found" });
            }

            return Ok(new { message = "Chat session stopped successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping chat session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to stop chat session", details = ex.Message });
        }
    }

    /// <summary>
    /// Send a message in a chat session
    /// </summary>
    [HttpPost("sessions/{sessionId}/messages")]
    public async Task<ActionResult<ChatMessageResponse>> SendMessage(
        string sessionId, 
        [FromBody] SendChatMessageRequest request)
    {
        try
        {
            if (request.SessionId != sessionId)
            {
                request.SessionId = sessionId; // Override with path parameter
            }

            if (string.IsNullOrEmpty(request.Message))
            {
                return BadRequest(new { error = "Message content is required" });
            }

            var response = await _chatService.SendMessageAsync(request);
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending message in session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to send message", details = ex.Message });
        }
    }

    /// <summary>
    /// Get chat history for a session
    /// </summary>
    [HttpGet("sessions/{sessionId}/history")]
    public async Task<ActionResult<List<ChatMessage>>> GetChatHistory(string sessionId)
    {
        try
        {
            var history = await _chatService.GetChatHistoryAsync(sessionId);
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat history for session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to get chat history", details = ex.Message });
        }
    }

    /// <summary>
    /// Clear chat history for a session
    /// </summary>
    [HttpDelete("sessions/{sessionId}/history")]
    public async Task<ActionResult> ClearChatHistory(string sessionId)
    {
        try
        {
            var success = await _chatService.ClearChatHistoryAsync(sessionId);
            if (!success)
            {
                return NotFound(new { error = $"Chat session '{sessionId}' not found" });
            }

            return Ok(new { message = "Chat history cleared successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing chat history for session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to clear chat history", details = ex.Message });
        }
    }

    /// <summary>
    /// Get all active chat sessions
    /// </summary>
    [HttpGet("sessions")]
    public async Task<ActionResult<List<ChatSessionInfo>>> GetActiveSessions()
    {
        try
        {
            var sessions = await _chatService.GetActiveSessionsAsync();
            return Ok(sessions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active chat sessions");
            return StatusCode(500, new { error = "Failed to get active sessions", details = ex.Message });
        }
    }

    /// <summary>
    /// Get chat session information
    /// </summary>
    [HttpGet("sessions/{sessionId}")]
    public async Task<ActionResult<ChatSessionInfo>> GetSession(string sessionId)
    {
        try
        {
            var sessions = await _chatService.GetActiveSessionsAsync();
            var session = sessions.FirstOrDefault(s => s.SessionId == sessionId);
            
            if (session == null)
            {
                return NotFound(new { error = $"Chat session '{sessionId}' not found" });
            }

            return Ok(session);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to get chat session", details = ex.Message });
        }
    }

    /// <summary>
    /// Get available system prompts for a GAgent
    /// </summary>
    [HttpGet("prompts/{gagentTypeName}")]
    public async Task<ActionResult<List<SystemPromptInfo>>> GetSystemPrompts(string gagentTypeName)
    {
        try
        {
            var prompts = await _chatService.GetSystemPromptsAsync(gagentTypeName);
            return Ok(prompts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting system prompts for {TypeName}", gagentTypeName);
            return StatusCode(500, new { error = "Failed to get system prompts", details = ex.Message });
        }
    }

    /// <summary>
    /// Update system prompt for a chat session
    /// </summary>
    [HttpPut("sessions/{sessionId}/prompt")]
    public async Task<ActionResult> UpdateSystemPrompt(
        string sessionId, 
        [FromBody] UpdateSystemPromptRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.SystemPrompt))
            {
                return BadRequest(new { error = "System prompt is required" });
            }

            var success = await _chatService.UpdateSystemPromptAsync(sessionId, request.SystemPrompt);
            if (!success)
            {
                return NotFound(new { error = $"Chat session '{sessionId}' not found" });
            }

            return Ok(new { message = "System prompt updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating system prompt for session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to update system prompt", details = ex.Message });
        }
    }

    /// <summary>
    /// Update chat session configuration
    /// </summary>
    [HttpPut("sessions/{sessionId}/config")]
    public async Task<ActionResult> UpdateSessionConfig(
        string sessionId, 
        [FromBody] ChatConfiguration config)
    {
        try
        {
            var sessions = await _chatService.GetActiveSessionsAsync();
            var session = sessions.FirstOrDefault(s => s.SessionId == sessionId);
            
            if (session == null)
            {
                return NotFound(new { error = $"Chat session '{sessionId}' not found" });
            }

            session.Configuration = config;
            return Ok(new { message = "Configuration updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating configuration for session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to update configuration", details = ex.Message });
        }
    }

    /// <summary>
    /// Get chat statistics
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult> GetChatStats()
    {
        try
        {
            var sessions = await _chatService.GetActiveSessionsAsync();
            
            var stats = new
            {
                ActiveSessions = sessions.Count,
                SessionsByStatus = sessions.GroupBy(s => s.Status).ToDictionary(
                    group => group.Key.ToString(),
                    group => group.Count()
                ),
                SessionsByGAgentType = sessions.GroupBy(s => s.GAgentTypeName).ToDictionary(
                    group => group.Key,
                    group => group.Count()
                ),
                TotalMessages = sessions.Sum(s => s.MessageCount),
                OldestSession = sessions.Any() ? sessions.Min(s => s.CreatedAt) : (DateTime?)null,
                MostActiveSession = sessions.OrderByDescending(s => s.MessageCount).FirstOrDefault()?.SessionId
            };

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting chat statistics");
            return StatusCode(500, new { error = "Failed to get chat statistics", details = ex.Message });
        }
    }
}

/// <summary>
/// Request model for updating system prompt
/// </summary>
public class UpdateSystemPromptRequest
{
    public string SystemPrompt { get; set; } = string.Empty;
}