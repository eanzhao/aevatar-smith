using System.Reflection;
using System.ComponentModel;
using Aevatar.Smith.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

namespace Aevatar.Smith.Core.Services;

/// <summary>
/// Simplified implementation of GAgent discovery service for Client
/// </summary>
public class SimpleGAgentDiscoveryService : IGAgentDiscoveryService
{
    private readonly ILogger<SimpleGAgentDiscoveryService> _logger;
    private readonly List<GAgentMetadata> _discoveredGAgents = new();
    private readonly List<EventTypeInfo> _discoveredEventTypes = new();
    private readonly Dictionary<string, List<EventTypeInfo>> _gAgentEventMap = new();
    private readonly object _lockObject = new();
    private DateTime _lastDiscovery = DateTime.MinValue;
    private DateTime _lastEventDiscovery = DateTime.MinValue;
    private readonly TimeSpan _cacheExpiry = TimeSpan.FromMinutes(5);

    public SimpleGAgentDiscoveryService(ILogger<SimpleGAgentDiscoveryService> logger)
    {
        _logger = logger;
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
            _discoveredEventTypes.Clear();
            _lastEventDiscovery = DateTime.MinValue;
            _gAgentEventMap.Clear();
        }

        return await DiscoverGAgentsAsync();
    }

    public async Task<bool> IsGAgentAvailableAsync(string typeName)
    {
        var metadata = await GetGAgentMetadataAsync(typeName);
        return metadata?.IsAvailable == true;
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
        var type = GetTypeByName(eventTypeName);
        if (type != null)
        {
            return GenerateJsonTemplate(type);
        }

        return "{}";
    }

    public async Task<List<EventTypeInfo>> GetSupportedEventTypesAsync(string gagentTypeName)
    {
        // For Client-side discovery, we can't call IGAgent methods directly
        // This should be implemented in the Host-side service or via API calls
        _logger.LogWarning("GetSupportedEventTypesAsync should be called on Host-side service for GAgent {GAgentTypeName}", gagentTypeName);
        return new List<EventTypeInfo>();
    }

    private async Task PerformDiscoveryAsync()
    {
        _logger.LogInformation("Starting simplified GAgent discovery...");

        var discoveredGAgents = new List<GAgentMetadata>();
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();

        // Smart filtering - only scan assemblies that are likely to contain GAgents
        var relevantAssemblies = assemblies.Where(IsRelevantAssembly).ToList();

        _logger.LogInformation("Found {Count} relevant assemblies to scan: {Assemblies}", 
            relevantAssemblies.Count, 
            string.Join(", ", relevantAssemblies.Select(a => a.GetName().Name)));

        foreach (var assembly in relevantAssemblies)
        {
            try
            {
                var gagents = await DiscoverGAgentsInAssemblyAsync(assembly);
                discoveredGAgents.AddRange(gagents);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error discovering GAgents in assembly {AssemblyName}", 
                    assembly.GetName().Name);
            }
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

    private async Task PerformEventDiscoveryAsync()
    {
        _logger.LogInformation("Starting simplified event type discovery...");

        var discoveredEventTypes = new List<EventTypeInfo>();
        var gAgentEventMap = new Dictionary<string, List<EventTypeInfo>>();
        var assemblies = AppDomain.CurrentDomain.GetAssemblies().Where(IsRelevantAssembly);

        foreach (var assembly in assemblies)
        {
            try
            {
                var eventTypes = await DiscoverEventTypesInAssemblyAsync(assembly);
                discoveredEventTypes.AddRange(eventTypes);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error discovering event types in assembly {AssemblyName}", 
                    assembly.GetName().Name);
            }
        }

        // Build GAgent-Event mapping
        var gAgentTypes = _discoveredGAgents.ToList();
        foreach (var gAgent in gAgentTypes)
        {
            try
            {
                var gAgentType = GetTypeByName(gAgent.TypeName);
                if (gAgentType != null)
                {
                    var supportedEvents = AnalyzeGAgentEventHandlers(gAgentType, discoveredEventTypes);
                    gAgentEventMap[gAgent.TypeName] = supportedEvents;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error analyzing GAgent {GAgentType}", gAgent.TypeName);
            }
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

    private bool IsRelevantAssembly(Assembly assembly)
    {
        var assemblyName = assembly.GetName().Name;
        if (string.IsNullOrEmpty(assemblyName))
            return false;

        // Include Aevatar-related assemblies
        if (assemblyName.StartsWith("Aevatar", StringComparison.OrdinalIgnoreCase))
            return true;

        // Skip system assemblies
        if (assemblyName.StartsWith("System", StringComparison.OrdinalIgnoreCase) ||
            assemblyName.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase) ||
            assemblyName.StartsWith("netstandard", StringComparison.OrdinalIgnoreCase))
            return false;

        // Include assemblies that might have GAgent attributes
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

    private bool IsGAgentType(Type type)
    {
        if (type.IsAbstract || type.IsInterface || !type.IsClass)
            return false;

        // Skip Orleans proxy classes
        if (type.FullName?.Contains("OrleansCodeGen") == true || type.Name.StartsWith("Proxy_"))
            return false;

        // Skip service classes and non-GAgent classes
        if (type.Name.Contains("Service") || type.Name.Contains("Executor") || type.Name.Contains("Manager"))
            return false;

        // Must have the GAgent attribute to be considered a valid GAgent
        var gAgentAttr = type.GetCustomAttribute<Aevatar.Core.Abstractions.GAgentAttribute>();
        if (gAgentAttr == null)
            return false;

        // Additional check: must implement IGAgent interface or inherit from GAgent base classes
        var implementsIGAgent = type.GetInterfaces().Any(i => i.Name.Contains("IGAgent"));
        var inheritsFromGAgentBase = false;
        
        var baseType = type.BaseType;
        while (baseType != null)
        {
            if (baseType.Name.Contains("GAgentBase") || 
                baseType.Name.Contains("MCPGAgentBase") ||
                baseType.Name.Contains("AIGAgentBase") ||
                baseType.Name.Contains("MemberGAgentBase"))
            {
                inheritsFromGAgentBase = true;
                break;
            }
            baseType = baseType.BaseType;
        }

        return implementsIGAgent || inheritsFromGAgentBase;
    }

    private bool IsEventType(Type type)
    {
        if (type.IsAbstract || type.IsInterface || !type.IsClass)
            return false;

        // Must end with Event or GEvent and inherit from EventBase
        if (!type.Name.EndsWith("Event") && !type.Name.EndsWith("GEvent"))
            return false;

        // Check if it inherits from EventBase
        return IsEventBaseType(type);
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

    // Helper methods (same as in GAgentDiscoveryService)
    private string GetDisplayName(Type type)
    {
        var displayAttr = type.GetCustomAttribute<DisplayNameAttribute>();
        if (displayAttr != null)
            return displayAttr.DisplayName;

        var name = type.Name;
        if (name.EndsWith("GAgent"))
            name = name[..^6];
        return name;
    }

    private string GetDescription(Type type)
    {
        var descAttr = type.GetCustomAttribute<DescriptionAttribute>();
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
        
        if (type.Namespace?.Contains("MCP") == true)
            tags.Add("MCP");
        if (type.Namespace?.Contains("AI") == true)
            tags.Add("AI");
        if (type.Namespace?.Contains("Chat") == true)
            tags.Add("Chat");
        
        return tags;
    }

    private string? GetStateType(Type type)
    {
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
        return DetermineCategory(type) == GAgentCategory.ChatAI;
    }

    private string GetEventDisplayName(Type type)
    {
        var displayAttr = type.GetCustomAttribute<DisplayNameAttribute>();
        if (displayAttr != null)
            return displayAttr.DisplayName;

        var name = type.Name;
        if (name.EndsWith("Event"))
            name = name[..^5];
        else if (name.EndsWith("GEvent"))
            name = name[..^6];
        return name;
    }

    private string GetEventDescription(Type type)
    {
        var descAttr = type.GetCustomAttribute<DescriptionAttribute>();
        return descAttr?.Description ?? "";
    }

    private string GenerateJsonTemplate(Type type)
    {
        try
        {
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite)
                .ToDictionary(p => p.Name, p => GetDefaultValue(p.PropertyType));

            return JsonConvert.SerializeObject(properties, Formatting.Indented);
        }
        catch
        {
            return "{}";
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
        var descAttr = prop.GetCustomAttribute<DescriptionAttribute>();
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
}