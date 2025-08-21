using Aevatar.Smith.Core.Models;
using Aevatar.Smith.Core.DTOs;
using Aevatar.Core.Abstractions;

namespace Aevatar.Smith.Core;

/// <summary>
/// Service for debugging Tool GAgents using GAgentExecutor
/// </summary>
public interface ISmithDebugService
{
    /// <summary>
    /// Start a debug session for a Tool GAgent
    /// </summary>
    /// <param name="request">Debug session request</param>
    /// <returns>Debug session information</returns>
    Task<DebugSessionInfo> StartDebugSessionAsync(StartDebugSessionRequest request);

    /// <summary>
    /// Stop a debug session
    /// </summary>
    /// <param name="sessionId">Session ID</param>
    /// <returns>True if successfully stopped</returns>
    Task<bool> StopDebugSessionAsync(string sessionId);

    /// <summary>
    /// Execute an event using GAgentExecutor and observe results
    /// </summary>
    /// <param name="request">Event execution request</param>
    /// <returns>Execution result</returns>
    Task<EventExecutionResult> ExecuteEventAsync(ExecuteEventRequest request);

    /// <summary>
    /// Get the execution history for a debug session
    /// </summary>
    /// <param name="sessionId">Session ID</param>
    /// <returns>List of execution history entries</returns>
    Task<List<ExecutionHistoryEntry>> GetExecutionHistoryAsync(string sessionId);

    /// <summary>
    /// Get the current state of a GAgent being debugged
    /// </summary>
    /// <param name="sessionId">Session ID</param>
    /// <returns>Current GAgent state</returns>
    Task<GAgentStateSnapshot> GetGAgentStateAsync(string sessionId);

    /// <summary>
    /// Get all active debug sessions
    /// </summary>
    /// <returns>List of active debug sessions</returns>
    Task<List<DebugSessionInfo>> GetActiveSessionsAsync();

    /// <summary>
    /// Subscribe to real-time debug events
    /// </summary>
    /// <param name="sessionId">Session ID</param>
    /// <param name="callback">Callback for debug events</param>
    /// <returns>Subscription handle</returns>
    Task<string> SubscribeToDebugEventsAsync(string sessionId, Func<DebugEvent, Task> callback);

    /// <summary>
    /// Unsubscribe from debug events
    /// </summary>
    /// <param name="subscriptionId">Subscription ID</param>
    /// <returns>True if successfully unsubscribed</returns>
    Task<bool> UnsubscribeFromDebugEventsAsync(string subscriptionId);
}