using System.Reflection;

namespace Aevatar.Smith.Core.Models;

/// <summary>
/// Metadata information about a GAgent
/// </summary>
public class GAgentMetadata
{
    /// <summary>
    /// Full type name of the GAgent
    /// </summary>
    public string TypeName { get; set; } = string.Empty;

    /// <summary>
    /// Display name for the GAgent
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Description of what the GAgent does
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Category of the GAgent (Tool, ChatAI, etc.)
    /// </summary>
    public GAgentCategory Category { get; set; }

    /// <summary>
    /// Base type of the GAgent (GAgentBase, AIGAgentBase, etc.)
    /// </summary>
    public string BaseType { get; set; } = string.Empty;

    /// <summary>
    /// Assembly where the GAgent is defined
    /// </summary>
    public string AssemblyName { get; set; } = string.Empty;

    /// <summary>
    /// Whether the GAgent is available for debugging
    /// </summary>
    public bool IsAvailable { get; set; }

    /// <summary>
    /// Tags associated with the GAgent
    /// </summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// Event types that the GAgent can handle
    /// </summary>
    public List<string> HandledEventTypes { get; set; } = new();

    /// <summary>
    /// State type of the GAgent
    /// </summary>
    public string? StateType { get; set; }

    /// <summary>
    /// Configuration type of the GAgent
    /// </summary>
    public string? ConfigurationType { get; set; }

    /// <summary>
    /// Whether the GAgent supports streaming
    /// </summary>
    public bool SupportsStreaming { get; set; }

    /// <summary>
    /// Date when this metadata was last updated
    /// </summary>
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Category of GAgent
/// </summary>
public enum GAgentCategory
{
    /// <summary>
    /// Tool GAgent (inherits from GAgentBase)
    /// </summary>
    Tool,

    /// <summary>
    /// Chat AI GAgent (inherits from AIGAgentBase)
    /// </summary>
    ChatAI,

    /// <summary>
    /// MCP GAgent (MCP-based GAgent)
    /// </summary>
    MCP,

    /// <summary>
    /// Hybrid GAgent (both Tool and AI capabilities)
    /// </summary>
    Hybrid,

    /// <summary>
    /// Unknown or unclassified GAgent
    /// </summary>
    Unknown
}