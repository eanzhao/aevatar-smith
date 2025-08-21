using Aevatar.Smith.Core.Models;
using Aevatar.Core.Abstractions;

namespace Aevatar.Smith.Core.DTOs;

/// <summary>
/// Request to start a debug session
/// </summary>
public class StartDebugSessionRequest
{
    /// <summary>
    /// Type name of the GAgent to debug
    /// </summary>
    public string GAgentTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Instance ID of the GAgent (optional, will create new if not provided)
    /// </summary>
    public string? GAgentInstanceId { get; set; }

    /// <summary>
    /// Debug configuration
    /// </summary>
    public DebugConfiguration Configuration { get; set; } = new();
}

/// <summary>
/// Request to execute an event
/// </summary>
public class ExecuteEventRequest
{
    /// <summary>
    /// Session ID
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Event to execute
    /// </summary>
    public EventBase Event { get; set; } = null!;

    /// <summary>
    /// Whether to wait for results
    /// </summary>
    public bool WaitForResults { get; set; } = true;

    /// <summary>
    /// Maximum wait time for results (in milliseconds)
    /// </summary>
    public int MaxWaitTimeMs { get; set; } = 30000;
}

/// <summary>
/// Result of event execution
/// </summary>
public class EventExecutionResult
{
    /// <summary>
    /// Execution ID
    /// </summary>
    public string ExecutionId { get; set; } = string.Empty;

    /// <summary>
    /// Whether execution was successful
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Error message if execution failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Execution duration
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Events received by ResultGAgent (if any)
    /// </summary>
    public List<EventBase> ResultEvents { get; set; } = new();

    /// <summary>
    /// State changes during execution
    /// </summary>
    public List<StateChangeInfo> StateChanges { get; set; } = new();

    /// <summary>
    /// Execution timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Information about a state change
/// </summary>
public class StateChangeInfo
{
    /// <summary>
    /// Property name that changed
    /// </summary>
    public string PropertyName { get; set; } = string.Empty;

    /// <summary>
    /// Previous value (JSON serialized)
    /// </summary>
    public string? PreviousValue { get; set; }

    /// <summary>
    /// New value (JSON serialized)
    /// </summary>
    public string? NewValue { get; set; }

    /// <summary>
    /// Timestamp of change
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Execution history entry
/// </summary>
public class ExecutionHistoryEntry
{
    /// <summary>
    /// Execution ID
    /// </summary>
    public string ExecutionId { get; set; } = string.Empty;

    /// <summary>
    /// Event that was executed
    /// </summary>
    public EventBase Event { get; set; } = null!;

    /// <summary>
    /// Execution result
    /// </summary>
    public EventExecutionResult Result { get; set; } = null!;

    /// <summary>
    /// Execution timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Snapshot of GAgent state
/// </summary>
public class GAgentStateSnapshot
{
    /// <summary>
    /// Session ID
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// GAgent instance ID
    /// </summary>
    public string GAgentInstanceId { get; set; } = string.Empty;

    /// <summary>
    /// State data (JSON serialized)
    /// </summary>
    public string StateData { get; set; } = string.Empty;

    /// <summary>
    /// State type name
    /// </summary>
    public string StateTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Snapshot timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Debug event for real-time notifications
/// </summary>
public class DebugEvent
{
    /// <summary>
    /// Event ID
    /// </summary>
    public string EventId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Session ID
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Event type
    /// </summary>
    public DebugEventType EventType { get; set; }

    /// <summary>
    /// Event data (JSON serialized)
    /// </summary>
    public string Data { get; set; } = string.Empty;

    /// <summary>
    /// Event timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Event severity
    /// </summary>
    public DebugEventSeverity Severity { get; set; } = DebugEventSeverity.Info;
}

/// <summary>
/// Type of debug event
/// </summary>
public enum DebugEventType
{
    EventExecuted,
    StateChanged,
    ResultReceived,
    ErrorOccurred,
    SessionStarted,
    SessionStopped,
    BreakpointHit
}

/// <summary>
/// Severity of debug event
/// </summary>
public enum DebugEventSeverity
{
    Info,
    Warning,
    Error,
    Critical
}