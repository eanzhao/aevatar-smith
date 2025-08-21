namespace Aevatar.Smith.Core.Models;

/// <summary>
/// Information about an event type
/// </summary>
public class EventTypeInfo
{
    /// <summary>
    /// Full type name of the event
    /// </summary>
    public string TypeName { get; set; } = string.Empty;

    /// <summary>
    /// Display name for the event
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Description of the event
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Assembly where the event is defined
    /// </summary>
    public string AssemblyName { get; set; } = string.Empty;

    /// <summary>
    /// Namespace of the event type
    /// </summary>
    public string Namespace { get; set; } = string.Empty;

    /// <summary>
    /// JSON template for creating instances of this event
    /// </summary>
    public string JsonTemplate { get; set; } = string.Empty;

    /// <summary>
    /// Property information for the event
    /// </summary>
    public List<EventPropertyInfo> Properties { get; set; } = new();

    /// <summary>
    /// Whether this is a base event type
    /// </summary>
    public bool IsBaseType { get; set; }

    /// <summary>
    /// Tags associated with the event
    /// </summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// GAgents that can handle this event type
    /// </summary>
    public List<string> HandlerGAgents { get; set; } = new();
}

/// <summary>
/// Information about an event property
/// </summary>
public class EventPropertyInfo
{
    /// <summary>
    /// Property name
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Property type name
    /// </summary>
    public string TypeName { get; set; } = string.Empty;

    /// <summary>
    /// Whether the property is required
    /// </summary>
    public bool IsRequired { get; set; }

    /// <summary>
    /// Default value for the property
    /// </summary>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Property description
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Example value for the property
    /// </summary>
    public string? ExampleValue { get; set; }
}