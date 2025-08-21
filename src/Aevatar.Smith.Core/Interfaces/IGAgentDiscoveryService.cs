using Aevatar.Smith.Core.Models;

namespace Aevatar.Smith.Core;

/// <summary>
/// Service for discovering and categorizing GAgents in the system
/// </summary>
public interface IGAgentDiscoveryService
{
    /// <summary>
    /// Discover all available GAgents in the system
    /// </summary>
    /// <returns>List of discovered GAgent metadata</returns>
    Task<List<GAgentMetadata>> DiscoverGAgentsAsync();

    /// <summary>
    /// Get GAgent metadata by type name
    /// </summary>
    /// <param name="typeName">The full type name of the GAgent</param>
    /// <returns>GAgent metadata if found</returns>
    Task<GAgentMetadata?> GetGAgentMetadataAsync(string typeName);

    /// <summary>
    /// Get all Tool GAgents (inherited from GAgentBase)
    /// </summary>
    /// <returns>List of Tool GAgent metadata</returns>
    Task<List<GAgentMetadata>> GetToolGAgentsAsync();

    /// <summary>
    /// Get all Chat AI GAgents (inherited from AIGAgentBase)
    /// </summary>
    /// <returns>List of Chat AI GAgent metadata</returns>
    Task<List<GAgentMetadata>> GetChatAIGAgentsAsync();

    /// <summary>
    /// Refresh the GAgent discovery cache
    /// </summary>
    /// <returns>Updated list of discovered GAgents</returns>
    Task<List<GAgentMetadata>> RefreshDiscoveryAsync();

    /// <summary>
    /// Check if a GAgent type is available for debugging
    /// </summary>
    /// <param name="typeName">The full type name of the GAgent</param>
    /// <returns>True if available</returns>
    Task<bool> IsGAgentAvailableAsync(string typeName);

    /// <summary>
    /// Discover all available event types in the system
    /// </summary>
    /// <returns>List of discovered event types</returns>
    Task<List<EventTypeInfo>> DiscoverEventTypesAsync();

    /// <summary>
    /// Get JSON template for a specific event type
    /// </summary>
    /// <param name="eventTypeName">The full type name of the event</param>
    /// <returns>JSON template string</returns>
    Task<string> GetEventJsonTemplateAsync(string eventTypeName);

    /// <summary>
    /// Get supported event types for a specific GAgent
    /// </summary>
    /// <param name="gagentTypeName">The full type name of the GAgent</param>
    /// <returns>List of supported event types</returns>
    Task<List<EventTypeInfo>> GetSupportedEventTypesAsync(string gagentTypeName);
}