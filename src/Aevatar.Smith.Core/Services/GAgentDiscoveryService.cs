using System.Reflection;
using System.ComponentModel;
using Aevatar.Smith.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

namespace Aevatar.Smith.Core.Services;

/// <summary>
/// Implementation of GAgent discovery service using GAgentManager
/// </summary>
public class GAgentDiscoveryService : IGAgentDiscoveryService
{
    private readonly ILogger<GAgentDiscoveryService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IGAgentManager _gAgentManager;
    private readonly List<GAgentMetadata> _discoveredGAgents = new();
    private readonly List<EventTypeInfo> _discoveredEventTypes = new();
    private readonly Dictionary<string, List<EventTypeInfo>> _gAgentEventMap = new();
    private readonly object _lockObject = new();
    private DateTime _lastDiscovery = DateTime.MinValue;
    private DateTime _lastEventDiscovery = DateTime.MinValue;
    private readonly TimeSpan _cacheExpiry = TimeSpan.FromMinutes(5);

    public GAgentDiscoveryService(
        ILogger<GAgentDiscoveryService> logger,
        IConfiguration configuration,
        IGAgentManager gAgentManager)
    {
        _logger = logger;
        _configuration = configuration;
        _gAgentManager = gAgentManager;
    }

    public async Task<List<GAgentMetadata>> DiscoverGAgentsAsync()
    {
        lock (_lockObject)
        {
            // Return cached results if still valid
            if (_discoveredGAgents.Any() && 
                DateTime.UtcNow - _lastDiscovery < _cacheExpiry)
            {
                return _discoveredGAgents.ToList();
            }
        }

        // Perform discovery
        await PerformDiscoveryAsync();

        lock (_lockObject)
        {
            return _discoveredGAgents.ToList();
        }
    }

    public async Task<GAgentMetadata?> GetGAgentMetadataAsync(string typeName)
    {
        var allGAgents = await DiscoverGAgentsAsync();
        return allGAgents.FirstOrDefault(g => g.TypeName == typeName);
    }

    public async Task<List<GAgentMetadata>> GetToolGAgentsAsync()
    {
        var allGAgents = await DiscoverGAgentsAsync();
        return allGAgents
            .Where(g => g.Category == GAgentCategory.Tool)
            .ToList();
    }

    public async Task<List<GAgentMetadata>> GetChatAIGAgentsAsync()
    {
        var allGAgents = await DiscoverGAgentsAsync();
        return allGAgents
            .Where(g => g.Category == GAgentCategory.ChatAI)
            .ToList();
    }

    public async Task<List<GAgentMetadata>> RefreshDiscoveryAsync()
    {
        lock (_lockObject)
        {
            _discoveredGAgents.Clear();
            _lastDiscovery = DateTime.MinValue;
        }

        return await DiscoverGAgentsAsync();
    }

    public async Task<bool> IsGAgentAvailableAsync(string typeName)
    {
        var metadata = await GetGAgentMetadataAsync(typeName);
        return metadata?.IsAvailable == true;
    }

    private async Task PerformDiscoveryAsync()
    {
        _logger.LogInformation("Starting GAgent discovery using GAgentManager...");

        var discoveredGAgents = new List<GAgentMetadata>();

        try
        {
            // Use GAgentManager to get all available GAgent types
            var gAgentTypes = _gAgentManager.GetAvailableGAgentTypes();
            
            _logger.LogInformation("Found {Count} GAgent types: {Types}", 
                gAgentTypes.Count, 
                string.Join(", ", gAgentTypes.Select(t => t.Name)));

            foreach (var gAgentType in gAgentTypes)
            {
                try
                {
                    var metadata = CreateGAgentMetadata(gAgentType);
                    if (metadata != null)
                    {
                        discoveredGAgents.Add(metadata);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error creating metadata for GAgent type {TypeName}", gAgentType.Name);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during GAgent discovery");
        }

        lock (_lockObject)
        {
            _discoveredGAgents.Clear();
            _discoveredGAgents.AddRange(discoveredGAgents);
            _lastDiscovery = DateTime.UtcNow;
        }

        _logger.LogInformation("GAgent discovery completed. Found {Count} GAgents", 
            discoveredGAgents.Count);
    }

    /// <summary>
    /// Determines if an assembly is relevant for GAgent discovery
    /// </summary>
    private bool IsRelevantAssembly(Assembly assembly)
    {
        var assemblyName = assembly.GetName().Name;
        if (string.IsNullOrEmpty(assemblyName))
            return false;

        // Include Aevatar-related assemblies
        if (assemblyName.StartsWith("Aevatar", StringComparison.OrdinalIgnoreCase))
            return true;

        // Include assemblies that reference Orleans or have GAgent attributes
        try
        {
            var types = assembly.GetTypes();
            return types.Any(type => 
                type.GetCustomAttribute<Aevatar.Core.Abstractions.GAgentAttribute>() != null ||
                type.Name.Contains("GAgent") ||
                type.BaseType?.Name.Contains("GAgentBase") == true);
        }
        catch
        {
            // If we can't load types, assume it's not relevant
            return false;
        }
    }

    private async Task<List<GAgentMetadata>> DiscoverGAgentsInAssemblyAsync(Assembly assembly)
    {
        var gagents = new List<GAgentMetadata>();

        try
        {
            var types = assembly.GetTypes();

            foreach (var type in types)
            {
                if (IsGAgentType(type))
                {
                    var metadata = CreateGAgentMetadata(type);
                    if (metadata != null)
                    {
                        gagents.Add(metadata);
                    }
                }
            }
        }
        catch (ReflectionTypeLoadException ex)
        {
            _logger.LogWarning(ex, "Could not load some types from assembly {AssemblyName}", 
                assembly.GetName().Name);
        }

        return gagents;
    }

    private bool IsGAgentType(Type type)
    {
        if (type.IsAbstract || type.IsInterface || !type.IsClass)
            return false;

        // Check if it has the GAgent attribute or inherits from known base types
        if (type.GetCustomAttribute<Aevatar.Core.Abstractions.GAgentAttribute>() != null)
            return true;

        // Check inheritance
        var baseType = type.BaseType;
        while (baseType != null)
        {
            if (baseType.Name.Contains("GAgentBase"))
                return true;
            baseType = baseType.BaseType;
        }

        return false;
    }

    private GAgentMetadata? CreateGAgentMetadata(Type type)
    {
        try
        {
            var metadata = new GAgentMetadata
            {
                TypeName = type.FullName ?? type.Name,
                DisplayName = GetDisplayName(type),
                Description = GetDescription(type),
                Category = DetermineCategory(type),
                BaseType = GetBaseTypeName(type),
                AssemblyName = type.Assembly.GetName().Name ?? "",
                IsAvailable = true,
                Tags = GetTags(type),
                HandledEventTypes = GetHandledEventTypes(type),
                StateType = GetStateType(type),
                ConfigurationType = GetConfigurationType(type),
                SupportsStreaming = DetermineStreamingSupport(type)
            };

            return metadata;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error creating metadata for type {TypeName}", type.Name);
            return null;
        }
    }

    private string GetDisplayName(Type type)
    {
        // Try to get display name from attribute
        var displayAttr = type.GetCustomAttribute<System.ComponentModel.DisplayNameAttribute>();
        if (displayAttr != null)
            return displayAttr.DisplayName;

        // Use type name without GAgent suffix
        var name = type.Name;
        if (name.EndsWith("GAgent"))
            name = name[..^6]; // Remove "GAgent"
        return name;
    }

    private string GetDescription(Type type)
    {
        var descAttr = type.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();
        return descAttr?.Description ?? "";
    }

    private GAgentCategory DetermineCategory(Type type)
    {
        var baseTypeName = GetBaseTypeName(type);

        if (baseTypeName.Contains("AIGAgentBase"))
            return GAgentCategory.ChatAI;
        else if (baseTypeName.Contains("MCPGAgentBase"))
            return GAgentCategory.MCP;
        else if (baseTypeName.Contains("GAgentBase"))
            return GAgentCategory.Tool;
        else
            return GAgentCategory.Unknown;
    }

    private string GetBaseTypeName(Type type)
    {
        var baseType = type.BaseType;
        while (baseType != null)
        {
            if (baseType.Name.Contains("GAgentBase"))
                return baseType.Name;
            baseType = baseType.BaseType;
        }
        return "";
    }

    private List<string> GetTags(Type type)
    {
        var tags = new List<string>();
        
        // Add tags based on namespace
        if (type.Namespace?.Contains("MCP") == true)
            tags.Add("MCP");
        if (type.Namespace?.Contains("AI") == true)
            tags.Add("AI");
        if (type.Namespace?.Contains("Chat") == true)
            tags.Add("Chat");
        
        return tags;
    }

    private List<string> GetHandledEventTypes(Type type)
    {
        var eventTypes = new List<string>();
        
        // This would need to be implemented based on how event handling is defined
        // For now, return empty list
        
        return eventTypes;
    }

    private string? GetStateType(Type type)
    {
        // Try to find state type from generic parameters
        var baseType = type.BaseType;
        while (baseType != null)
        {
            if (baseType.IsGenericType && baseType.GetGenericArguments().Length > 0)
            {
                var stateType = baseType.GetGenericArguments()[0];
                if (stateType.Name.Contains("State"))
                    return stateType.FullName ?? stateType.Name;
            }
            baseType = baseType.BaseType;
        }
        return null;
    }

    private string? GetConfigurationType(Type type)
    {
        // Try to find configuration type from generic parameters
        var baseType = type.BaseType;
        while (baseType != null)
        {
            if (baseType.IsGenericType && baseType.GetGenericArguments().Length > 3)
            {
                var configType = baseType.GetGenericArguments()[3];
                if (configType.Name.Contains("Configuration"))
                    return configType.FullName ?? configType.Name;
            }
            baseType = baseType.BaseType;
        }
        return null;
    }

    private bool DetermineStreamingSupport(Type type)
    {
        // AI GAgents typically support streaming
        return DetermineCategory(type) == GAgentCategory.ChatAI;
    }

    public async Task<List<EventTypeInfo>> DiscoverEventTypesAsync()
    {
        lock (_lockObject)
        {
            // Return cached results if still valid
            if (_discoveredEventTypes.Any() && 
                DateTime.UtcNow - _lastEventDiscovery < _cacheExpiry)
            {
                return _discoveredEventTypes.ToList();
            }
        }

        // Perform event discovery
        await PerformEventDiscoveryAsync();

        lock (_lockObject)
        {
            return _discoveredEventTypes.ToList();
        }
    }

    public async Task<string> GetEventJsonTemplateAsync(string eventTypeName)
    {
        var eventTypes = await DiscoverEventTypesAsync();
        var eventType = eventTypes.FirstOrDefault(e => e.TypeName == eventTypeName);
        
        if (eventType != null && !string.IsNullOrEmpty(eventType.JsonTemplate))
        {
            return eventType.JsonTemplate;
        }

        // Generate template on the fly if not cached
        var type = Type.GetType(eventTypeName);
        if (type != null)
        {
            return GenerateJsonTemplate(type);
        }

        return "{}";
    }

    public async Task<List<EventTypeInfo>> GetSupportedEventTypesAsync(string gagentTypeName)
    {
        try
        {
            // Get the GAgent type
            var gAgentType = GetTypeByName(gagentTypeName);
            if (gAgentType == null)
            {
                _logger.LogWarning("GAgent type {GAgentTypeName} not found", gagentTypeName);
                return new List<EventTypeInfo>();
            }

            // Get a GAgent instance using GAgentManager to call GetAllSubscribedEventsAsync
            var gAgentTypes = _gAgentManager.GetAvailableGAgentTypes();
            var matchingType = gAgentTypes.FirstOrDefault(t => t.FullName == gagentTypeName || t.Name == gagentTypeName);
            if (matchingType == null)
            {
                _logger.LogWarning("No matching GAgent type found for {GAgentTypeName}", gagentTypeName);
                return new List<EventTypeInfo>();
            }

            // For now, return a simplified list - this should be enhanced to call the actual GAgent
            // via IGAgentFactory.GetGAgent() and then call GetAllSubscribedEventsAsync()
            _logger.LogInformation("Would call GetAllSubscribedEventsAsync for {GAgentTypeName}", gagentTypeName);
            
            // Get all available event types and filter to basic ones for now
            var allEventTypes = _gAgentManager.GetAvailableEventTypes();
            var eventTypeInfos = new List<EventTypeInfo>();
            
            foreach (var eventType in allEventTypes.Take(5)) // Limit to prevent too many results
            {
                var eventTypeInfo = CreateEventTypeInfo(eventType);
                if (eventTypeInfo != null)
                {
                    eventTypeInfos.Add(eventTypeInfo);
                }
            }
            
            return eventTypeInfos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting supported event types for GAgent {GAgentTypeName}", gagentTypeName);
            return new List<EventTypeInfo>();
        }
    }
    
    private Type? GetTypeByName(string typeName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                var type = assembly.GetType(typeName);
                if (type != null)
                    return type;
            }
            catch
            {
                // Continue searching in other assemblies
            }
        }
        return null;
    }

    private async Task PerformEventDiscoveryAsync()
    {
        _logger.LogInformation("Starting event type discovery using GAgentManager...");

        var discoveredEventTypes = new List<EventTypeInfo>();
        var gAgentEventMap = new Dictionary<string, List<EventTypeInfo>>();

        try
        {
            // Use GAgentManager to get all available event types that inherit from EventBase
            var eventTypes = _gAgentManager.GetAvailableEventTypes();
            
            _logger.LogInformation("Found {Count} EventBase-derived types", eventTypes.Count);

            foreach (var eventType in eventTypes)
            {
                try
                {
                    var eventTypeInfo = CreateEventTypeInfo(eventType);
                    if (eventTypeInfo != null)
                    {
                        discoveredEventTypes.Add(eventTypeInfo);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error creating event type info for {TypeName}", eventType.Name);
                }
            }

            // Build GAgent-Event mapping
            var gAgentTypes = _gAgentManager.GetAvailableGAgentTypes();
            foreach (var gAgentType in gAgentTypes)
            {
                var supportedEvents = AnalyzeGAgentEventHandlers(gAgentType, discoveredEventTypes);
                gAgentEventMap[gAgentType.FullName ?? gAgentType.Name] = supportedEvents;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during event type discovery");
        }

        lock (_lockObject)
        {
            _discoveredEventTypes.Clear();
            _discoveredEventTypes.AddRange(discoveredEventTypes);
            _gAgentEventMap.Clear();
            foreach (var kvp in gAgentEventMap)
            {
                _gAgentEventMap[kvp.Key] = kvp.Value;
            }
            _lastEventDiscovery = DateTime.UtcNow;
        }

        _logger.LogInformation("Event type discovery completed. Found {Count} event types", 
            discoveredEventTypes.Count);
    }

    private async Task<List<EventTypeInfo>> DiscoverEventTypesInAssemblyAsync(Assembly assembly)
    {
        var eventTypes = new List<EventTypeInfo>();

        try
        {
            var types = assembly.GetTypes();

            foreach (var type in types)
            {
                if (IsEventType(type))
                {
                    var eventTypeInfo = CreateEventTypeInfo(type);
                    if (eventTypeInfo != null)
                    {
                        eventTypes.Add(eventTypeInfo);
                    }
                }
            }
        }
        catch (ReflectionTypeLoadException ex)
        {
            _logger.LogWarning(ex, "Could not load some event types from assembly {AssemblyName}", 
                assembly.GetName().Name);
        }

        return eventTypes;
    }

    private bool IsEventType(Type type)
    {
        if (type.IsAbstract || type.IsInterface || !type.IsClass)
            return false;

        // Check if it inherits from EventBase
        var baseType = type.BaseType;
        while (baseType != null)
        {
            if (baseType.Name == "EventBase" || baseType.Name.Contains("Event"))
                return true;
            baseType = baseType.BaseType;
        }

        // Check if type name suggests it's an event
        return type.Name.EndsWith("Event") || type.Name.EndsWith("GEvent");
    }

    private EventTypeInfo? CreateEventTypeInfo(Type type)
    {
        try
        {
            var eventTypeInfo = new EventTypeInfo
            {
                TypeName = type.FullName ?? type.Name,
                DisplayName = GetEventDisplayName(type),
                Description = GetEventDescription(type),
                AssemblyName = type.Assembly.GetName().Name ?? "",
                Namespace = type.Namespace ?? "",
                JsonTemplate = GenerateJsonTemplate(type),
                Properties = GetEventProperties(type),
                IsBaseType = type.IsAbstract,
                Tags = GetEventTags(type)
            };

            return eventTypeInfo;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error creating event type info for type {TypeName}", type.Name);
            return null;
        }
    }

    private string GetEventDisplayName(Type type)
    {
        // Try to get display name from attribute
        var displayAttr = type.GetCustomAttribute<System.ComponentModel.DisplayNameAttribute>();
        if (displayAttr != null)
            return displayAttr.DisplayName;

        // Use type name without Event suffix
        var name = type.Name;
        if (name.EndsWith("Event"))
            name = name[..^5]; // Remove "Event"
        else if (name.EndsWith("GEvent"))
            name = name[..^6]; // Remove "GEvent"
        return name;
    }

    private string GetEventDescription(Type type)
    {
        var descAttr = type.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();
        return descAttr?.Description ?? "";
    }

    private string GenerateJsonTemplate(Type type)
    {
        try
        {
            // Create instance with default values
            var instance = Activator.CreateInstance(type);
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite)
                .ToDictionary(p => p.Name, p => GetDefaultValue(p.PropertyType));

            return Newtonsoft.Json.JsonConvert.SerializeObject(properties, Newtonsoft.Json.Formatting.Indented);
        }
        catch
        {
            // Fallback to simple template
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite)
                .ToDictionary(p => p.Name, p => $"<{p.PropertyType.Name}>");

            return Newtonsoft.Json.JsonConvert.SerializeObject(properties, Newtonsoft.Json.Formatting.Indented);
        }
    }

    private List<EventPropertyInfo> GetEventProperties(Type type)
    {
        var properties = new List<EventPropertyInfo>();

        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.CanWrite)
            {
                var propInfo = new EventPropertyInfo
                {
                    Name = prop.Name,
                    TypeName = prop.PropertyType.Name,
                    IsRequired = !IsNullable(prop.PropertyType),
                    DefaultValue = GetDefaultValue(prop.PropertyType),
                    Description = GetPropertyDescription(prop),
                    ExampleValue = GetExampleValue(prop.PropertyType)
                };
                properties.Add(propInfo);
            }
        }

        return properties;
    }

    private List<string> GetEventTags(Type type)
    {
        var tags = new List<string>();
        
        // Add tags based on namespace
        if (type.Namespace?.Contains("AI") == true)
            tags.Add("AI");
        if (type.Namespace?.Contains("MCP") == true)
            tags.Add("MCP");
        if (type.Namespace?.Contains("Social") == true)
            tags.Add("Social");
        if (type.Namespace?.Contains("Chat") == true)
            tags.Add("Chat");
        
        return tags;
    }

    private object? GetDefaultValue(Type type)
    {
        if (type.IsValueType)
            return Activator.CreateInstance(type);
        
        if (type == typeof(string))
            return "";
        
        if (type == typeof(Guid))
            return Guid.NewGuid();
        
        if (type == typeof(DateTime))
            return DateTime.UtcNow;
        
        return null;
    }

    private bool IsNullable(Type type)
    {
        return !type.IsValueType || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>));
    }

    private string GetPropertyDescription(PropertyInfo prop)
    {
        var descAttr = prop.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>();
        return descAttr?.Description ?? "";
    }

    private string? GetExampleValue(Type type)
    {
        if (type == typeof(string))
            return "example text";
        if (type == typeof(int))
            return "42";
        if (type == typeof(bool))
            return "true";
        if (type == typeof(Guid))
            return Guid.NewGuid().ToString();
        if (type == typeof(DateTime))
            return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            
        return null;
    }

    /// <summary>
    /// Analyze GAgent to find which event types it can handle
    /// </summary>
    private List<EventTypeInfo> AnalyzeGAgentEventHandlers(Type gAgentType, List<EventTypeInfo> allEventTypes)
    {
        var supportedEvents = new List<EventTypeInfo>();
        
        try
        {
            // Get all methods that could be event handlers
            var methods = gAgentType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            
            foreach (var method in methods)
            {
                // Look for methods that accept EventBase parameters
                var parameters = method.GetParameters();
                
                foreach (var param in parameters)
                {
                    var paramType = param.ParameterType;
                    
                    // Check if parameter type is an EventBase-derived type
                    if (IsEventBaseType(paramType))
                    {
                        var matchingEvent = allEventTypes.FirstOrDefault(e => 
                            e.TypeName == paramType.FullName || e.TypeName == paramType.Name);
                        
                        if (matchingEvent != null && !supportedEvents.Any(se => se.TypeName == matchingEvent.TypeName))
                        {
                            supportedEvents.Add(matchingEvent);
                        }
                    }
                }
            }
            
            _logger.LogDebug("GAgent {GAgentType} supports {Count} event types", 
                gAgentType.Name, supportedEvents.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error analyzing event handlers for GAgent {GAgentType}", gAgentType.Name);
        }
        
        return supportedEvents;
    }
    
    /// <summary>
    /// Check if a type is derived from EventBase
    /// </summary>
    private bool IsEventBaseType(Type type)
    {
        if (type.Name == "EventBase")
            return true;
            
        var baseType = type.BaseType;
        while (baseType != null)
        {
            if (baseType.Name == "EventBase")
                return true;
            baseType = baseType.BaseType;
        }
        
        return false;
    }
}