namespace Aevatar.Smith.Core.Models;

/// <summary>
/// Information about a chat session
/// </summary>
public class ChatSessionInfo
{
    /// <summary>
    /// Unique session identifier
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// AI GAgent type being chatted with
    /// </summary>
    public string GAgentTypeName { get; set; } = string.Empty;

    /// <summary>
    /// AI GAgent instance ID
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
    public ChatSessionStatus Status { get; set; } = ChatSessionStatus.Active;

    /// <summary>
    /// Number of messages in this session
    /// </summary>
    public int MessageCount { get; set; }

    /// <summary>
    /// System prompt used for the session
    /// </summary>
    public string SystemPrompt { get; set; } = string.Empty;

    /// <summary>
    /// Chat configuration for this session
    /// </summary>
    public ChatConfiguration Configuration { get; set; } = new();
}

/// <summary>
/// Status of a chat session
/// </summary>
public enum ChatSessionStatus
{
    /// <summary>
    /// Session is active and ready for chat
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
/// Configuration for a chat session
/// </summary>
public class ChatConfiguration
{
    /// <summary>
    /// Maximum number of messages to keep in history
    /// </summary>
    public int MaxHistoryLength { get; set; } = 50;

    /// <summary>
    /// Whether to enable streaming responses
    /// </summary>
    public bool EnableStreaming { get; set; } = true;

    /// <summary>
    /// LLM provider to use (if applicable)
    /// </summary>
    public string LLMProvider { get; set; } = string.Empty;

    /// <summary>
    /// Model name to use
    /// </summary>
    public string ModelName { get; set; } = string.Empty;

    /// <summary>
    /// Temperature setting for generation
    /// </summary>
    public double Temperature { get; set; } = 0.7;

    /// <summary>
    /// Max tokens for response
    /// </summary>
    public int MaxTokens { get; set; } = 2000;
}

/// <summary>
/// A chat message in a session
/// </summary>
public class ChatMessage
{
    /// <summary>
    /// Unique message identifier
    /// </summary>
    public string MessageId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Session this message belongs to
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Message timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Message role (User, Assistant, System)
    /// </summary>
    public ChatMessageRole Role { get; set; }

    /// <summary>
    /// Message content
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Additional metadata about the message
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Role of a chat message
/// </summary>
public enum ChatMessageRole
{
    /// <summary>
    /// Message from user
    /// </summary>
    User,

    /// <summary>
    /// Message from AI GAgent
    /// </summary>
    Assistant,

    /// <summary>
    /// System message
    /// </summary>
    System
}

/// <summary>
/// A streaming chunk of a chat response
/// </summary>
public class ChatChunk
{
    /// <summary>
    /// Session ID
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Message ID this chunk belongs to
    /// </summary>
    public string MessageId { get; set; } = string.Empty;

    /// <summary>
    /// Chunk content
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Whether this is the final chunk
    /// </summary>
    public bool IsComplete { get; set; }

    /// <summary>
    /// Chunk timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// System prompt information
/// </summary>
public class SystemPromptInfo
{
    /// <summary>
    /// Prompt name/identifier
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Prompt content
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Prompt description
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Whether this is the default prompt
    /// </summary>
    public bool IsDefault { get; set; }
}