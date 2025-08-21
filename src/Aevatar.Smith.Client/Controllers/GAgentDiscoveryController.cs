using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Aevatar.Smith.Core;
using Aevatar.Smith.Core.Models;

namespace Aevatar.Smith.Client.Controllers;

/// <summary>
/// API controller for GAgent discovery
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class GAgentDiscoveryController : ControllerBase
{
    private readonly IGAgentDiscoveryService _discoveryService;
    private readonly ILogger<GAgentDiscoveryController> _logger;

    public GAgentDiscoveryController(
        IGAgentDiscoveryService discoveryService,
        ILogger<GAgentDiscoveryController> logger)
    {
        _discoveryService = discoveryService;
        _logger = logger;
    }

    /// <summary>
    /// Get all discovered GAgents
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<GAgentMetadata>>> GetAllGAgents()
    {
        try
        {
            var gagents = await _discoveryService.DiscoverGAgentsAsync();
            return Ok(gagents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering GAgents");
            return StatusCode(500, new { error = "Failed to discover GAgents", details = ex.Message });
        }
    }

    /// <summary>
    /// Get Tool GAgents (inherit from GAgentBase)
    /// </summary>
    [HttpGet("tool")]
    public async Task<ActionResult<List<GAgentMetadata>>> GetToolGAgents()
    {
        try
        {
            var gagents = await _discoveryService.GetToolGAgentsAsync();
            return Ok(gagents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting Tool GAgents");
            return StatusCode(500, new { error = "Failed to get Tool GAgents", details = ex.Message });
        }
    }

    /// <summary>
    /// Get Chat AI GAgents (inherit from AIGAgentBase)
    /// </summary>
    [HttpGet("chatai")]
    public async Task<ActionResult<List<GAgentMetadata>>> GetChatAIGAgents()
    {
        try
        {
            var gagents = await _discoveryService.GetChatAIGAgentsAsync();
            return Ok(gagents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting Chat AI GAgents");
            return StatusCode(500, new { error = "Failed to get Chat AI GAgents", details = ex.Message });
        }
    }

    /// <summary>
    /// Get GAgent metadata by type name
    /// </summary>
    [HttpGet("{typeName}")]
    public async Task<ActionResult<GAgentMetadata>> GetGAgentMetadata(string typeName)
    {
        try
        {
            var metadata = await _discoveryService.GetGAgentMetadataAsync(typeName);
            if (metadata == null)
            {
                return NotFound(new { error = $"GAgent with type name '{typeName}' not found" });
            }
            return Ok(metadata);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting GAgent metadata for {TypeName}", typeName);
            return StatusCode(500, new { error = "Failed to get GAgent metadata", details = ex.Message });
        }
    }

    /// <summary>
    /// Check if GAgent is available for debugging
    /// </summary>
    [HttpGet("{typeName}/availability")]
    public async Task<ActionResult<bool>> CheckGAgentAvailability(string typeName)
    {
        try
        {
            var isAvailable = await _discoveryService.IsGAgentAvailableAsync(typeName);
            return Ok(new { typeName, isAvailable });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking GAgent availability for {TypeName}", typeName);
            return StatusCode(500, new { error = "Failed to check GAgent availability", details = ex.Message });
        }
    }

    /// <summary>
    /// Refresh GAgent discovery cache
    /// </summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<List<GAgentMetadata>>> RefreshDiscovery()
    {
        try
        {
            var gagents = await _discoveryService.RefreshDiscoveryAsync();
            return Ok(new { 
                message = "Discovery cache refreshed successfully", 
                count = gagents.Count,
                gagents 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing GAgent discovery");
            return StatusCode(500, new { error = "Failed to refresh discovery cache", details = ex.Message });
        }
    }

    /// <summary>
    /// Get GAgents grouped by category
    /// </summary>
    [HttpGet("grouped")]
    public async Task<ActionResult> GetGAgentsGrouped()
    {
        try
        {
            var allGAgents = await _discoveryService.DiscoverGAgentsAsync();
            
            var grouped = allGAgents.GroupBy(g => g.Category).ToDictionary(
                group => group.Key.ToString(),
                group => group.ToList()
            );

            return Ok(grouped);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting grouped GAgents");
            return StatusCode(500, new { error = "Failed to get grouped GAgents", details = ex.Message });
        }
    }

    /// <summary>
    /// Get GAgent statistics
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult> GetGAgentStats()
    {
        try
        {
            var allGAgents = await _discoveryService.DiscoverGAgentsAsync();
            
            var stats = new
            {
                Total = allGAgents.Count,
                Available = allGAgents.Count(g => g.IsAvailable),
                ByCategory = allGAgents.GroupBy(g => g.Category).ToDictionary(
                    group => group.Key.ToString(),
                    group => group.Count()
                ),
                ByAssembly = allGAgents.GroupBy(g => g.AssemblyName).ToDictionary(
                    group => group.Key,
                    group => group.Count()
                ),
                LastUpdated = allGAgents.Any() ? allGAgents.Max(g => g.LastUpdated) : DateTime.MinValue
            };

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting GAgent statistics");
            return StatusCode(500, new { error = "Failed to get GAgent statistics", details = ex.Message });
        }
    }

    /// <summary>
    /// Get all discovered event types
    /// </summary>
    [HttpGet("events")]
    public async Task<ActionResult<List<EventTypeInfo>>> GetEventTypes()
    {
        try
        {
            var eventTypes = await _discoveryService.DiscoverEventTypesAsync();
            return Ok(eventTypes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering event types");
            return StatusCode(500, new { error = "Failed to discover event types", details = ex.Message });
        }
    }

    /// <summary>
    /// Get JSON template for a specific event type
    /// </summary>
    [HttpGet("events/{eventTypeName}/template")]
    public async Task<ActionResult<string>> GetEventJsonTemplate(string eventTypeName)
    {
        try
        {
            var template = await _discoveryService.GetEventJsonTemplateAsync(eventTypeName);
            return Ok(new { eventTypeName, template });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting JSON template for event type {EventTypeName}", eventTypeName);
            return StatusCode(500, new { error = "Failed to get JSON template", details = ex.Message });
        }
    }

    /// <summary>
    /// Get supported event types for a specific GAgent
    /// </summary>
    [HttpGet("{gagentTypeName}/events")]
    public async Task<ActionResult<List<EventTypeInfo>>> GetSupportedEventTypes(string gagentTypeName)
    {
        try
        {
            _logger.LogInformation("Getting supported event types for GAgent {GAgentTypeName}", gagentTypeName);
            
            // Get all available event types and return a subset for the selected GAgent
            var allEventTypes = await _discoveryService.DiscoverEventTypesAsync();
            
            // For now, return all event types - this should be enhanced to use IGAgent.GetAllSubscribedEventsAsync
            // when Host-side implementation is available
            return Ok(allEventTypes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting supported event types for GAgent {GAgentTypeName}", gagentTypeName);
            return Ok(new List<EventTypeInfo>()); // Return empty list to prevent UI issues
        }
    }
}