using Aevatar.Core.Abstractions;

namespace Aevatar.Smith.Core.Models;

/// <summary>
/// Information about a debug session
/// </summary>
public class DebugSessionInfo
{
    /// <summary>
    /// Unique session identifier
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// GAgent type being debugged
    /// </summary>
    public string GAgentTypeName { get; set; } = string.Empty;

    /// <summary>
    /// GAgent instance ID
    /// </summary>
    public string GAgentInstanceId { get; set; } = string.Empty;

    /// <summary>
    /// Session creation time
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last activity time
    /// </summary>
    public DateTime LastActivity { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Session status
    /// </summary>
    public DebugSessionStatus Status { get; set; } = DebugSessionStatus.Active;

    /// <summary>
    /// Number of events executed in this session
    /// </summary>
    public int ExecutedEventCount { get; set; }

    /// <summary>
    /// Debug configuration for this session
    /// </summary>
    public DebugConfiguration Configuration { get; set; } = new();
}

/// <summary>
/// Status of a debug session
/// </summary>
public enum DebugSessionStatus
{
    /// <summary>
    /// Session is active and ready for debugging
    /// </summary>
    Active,

    /// <summary>
    /// Session is paused
    /// </summary>
    Paused,

    /// <summary>
    /// Session is stopped
    /// </summary>
    Stopped,

    /// <summary>
    /// Session has encountered an error
    /// </summary>
    Error
}

/// <summary>
/// Configuration for a debug session
/// </summary>
public class DebugConfiguration
{
    /// <summary>
    /// Whether to enable verbose logging
    /// </summary>
    public bool VerboseLogging { get; set; } = true;

    /// <summary>
    /// Whether to capture state snapshots
    /// </summary>
    public bool CaptureStateSnapshots { get; set; } = true;

    /// <summary>
    /// Whether to trace event execution
    /// </summary>
    public bool TraceEventExecution { get; set; } = true;

    /// <summary>
    /// Maximum number of execution history entries to keep
    /// </summary>
    public int MaxExecutionHistory { get; set; } = 100;

    /// <summary>
    /// Breakpoints for debugging
    /// </summary>
    public List<string> Breakpoints { get; set; } = new();
}