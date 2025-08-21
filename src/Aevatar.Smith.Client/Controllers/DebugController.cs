using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Aevatar.Smith.Core;
using Aevatar.Smith.Core.Models;
using Aevatar.Smith.Core.DTOs;

namespace Aevatar.Smith.Client.Controllers;

/// <summary>
/// API controller for GAgent debugging
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DebugController : ControllerBase
{
    private readonly ISmithDebugService _debugService;
    private readonly ILogger<DebugController> _logger;

    public DebugController(
        ISmithDebugService debugService,
        ILogger<DebugController> logger)
    {
        _debugService = debugService;
        _logger = logger;
    }

    /// <summary>
    /// Start a new debug session
    /// </summary>
    [HttpPost("sessions")]
    public async Task<ActionResult<DebugSessionInfo>> StartDebugSession([FromBody] StartDebugSessionRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.GAgentTypeName))
            {
                return BadRequest(new { error = "GAgent type name is required" });
            }

            var sessionInfo = await _debugService.StartDebugSessionAsync(request);
            return Ok(sessionInfo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting debug session for {TypeName}", request.GAgentTypeName);
            return StatusCode(500, new { error = "Failed to start debug session", details = ex.Message });
        }
    }

    /// <summary>
    /// Stop a debug session
    /// </summary>
    [HttpDelete("sessions/{sessionId}")]
    public async Task<ActionResult> StopDebugSession(string sessionId)
    {
        try
        {
            var success = await _debugService.StopDebugSessionAsync(sessionId);
            if (!success)
            {
                return NotFound(new { error = $"Debug session '{sessionId}' not found" });
            }

            return Ok(new { message = "Debug session stopped successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping debug session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to stop debug session", details = ex.Message });
        }
    }

    /// <summary>
    /// Execute an event in a debug session
    /// </summary>
    [HttpPost("sessions/{sessionId}/execute")]
    public async Task<ActionResult<EventExecutionResult>> ExecuteEvent(
        string sessionId, 
        [FromBody] ExecuteEventRequest request)
    {
        try
        {
            if (request.SessionId != sessionId)
            {
                request.SessionId = sessionId; // Override with path parameter
            }

            var result = await _debugService.ExecuteEventAsync(request);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing event in session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to execute event", details = ex.Message });
        }
    }

    /// <summary>
    /// Get execution history for a debug session
    /// </summary>
    [HttpGet("sessions/{sessionId}/history")]
    public async Task<ActionResult<List<ExecutionHistoryEntry>>> GetExecutionHistory(string sessionId)
    {
        try
        {
            var history = await _debugService.GetExecutionHistoryAsync(sessionId);
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting execution history for session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to get execution history", details = ex.Message });
        }
    }

    /// <summary>
    /// Get current GAgent state for a debug session
    /// </summary>
    [HttpGet("sessions/{sessionId}/state")]
    public async Task<ActionResult<GAgentStateSnapshot>> GetGAgentState(string sessionId)
    {
        try
        {
            var state = await _debugService.GetGAgentStateAsync(sessionId);
            return Ok(state);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting GAgent state for session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to get GAgent state", details = ex.Message });
        }
    }

    /// <summary>
    /// Get all active debug sessions
    /// </summary>
    [HttpGet("sessions")]
    public async Task<ActionResult<List<DebugSessionInfo>>> GetActiveSessions()
    {
        try
        {
            var sessions = await _debugService.GetActiveSessionsAsync();
            return Ok(sessions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active debug sessions");
            return StatusCode(500, new { error = "Failed to get active sessions", details = ex.Message });
        }
    }

    /// <summary>
    /// Get debug session information
    /// </summary>
    [HttpGet("sessions/{sessionId}")]
    public async Task<ActionResult<DebugSessionInfo>> GetSession(string sessionId)
    {
        try
        {
            var sessions = await _debugService.GetActiveSessionsAsync();
            var session = sessions.FirstOrDefault(s => s.SessionId == sessionId);
            
            if (session == null)
            {
                return NotFound(new { error = $"Debug session '{sessionId}' not found" });
            }

            return Ok(session);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting debug session {SessionId}", sessionId);
            return StatusCode(500, new { error = "Failed to get debug session", details = ex.Message });
        }
    }

    /// <summary>
    /// Update debug session configuration
    /// </summary>
    [HttpPut("sessions/{sessionId}/config")]
    public async Task<ActionResult> UpdateSessionConfig(
        string sessionId, 
        [FromBody] DebugConfiguration config)
    {
        try
        {
            var sessions = await _debugService.GetActiveSessionsAsync();
            var session = sessions.FirstOrDefault(s => s.SessionId == sessionId);
            
            if (session == null)
            {
                return NotFound(new { error = $"Debug session '{sessionId}' not found" });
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
    /// Get debug session statistics
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult> GetDebugStats()
    {
        try
        {
            var sessions = await _debugService.GetActiveSessionsAsync();
            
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
                TotalEventsExecuted = sessions.Sum(s => s.ExecutedEventCount),
                OldestSession = sessions.Any() ? sessions.Min(s => s.CreatedAt) : (DateTime?)null,
                MostActiveSession = sessions.OrderByDescending(s => s.ExecutedEventCount).FirstOrDefault()?.SessionId
            };

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting debug statistics");
            return StatusCode(500, new { error = "Failed to get debug statistics", details = ex.Message });
        }
    }
}