using Aevatar.Smith.Core.Models;

namespace Aevatar.Smith.Core.DTOs;

/// <summary>
/// Request to start a chat session
/// </summary>
public class StartChatSessionRequest
{
    /// <summary>
    /// Type name of the AI GAgent to chat with
    /// </summary>
    public string GAgentTypeName { get; set; } = string.Empty;

    /// <summary>
    /// Instance ID of the GAgent (optional, will create new if not provided)
    /// </summary>
    public string? GAgentInstanceId { get; set; }

    /// <summary>
    /// System prompt to use (optional)
    /// </summary>
    public string? SystemPrompt { get; set; }

    /// <summary>
    /// Chat configuration
    /// </summary>
    public ChatConfiguration Configuration { get; set; } = new();
}

/// <summary>
/// Request to send a chat message
/// </summary>
public class SendChatMessageRequest
{
    /// <summary>
    /// Session ID
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// User message content
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Whether to request streaming response
    /// </summary>
    public bool EnableStreaming { get; set; } = true;

    /// <summary>
    /// Additional context or metadata
    /// </summary>
    public Dictionary<string, object> Context { get; set; } = new();
}

/// <summary>
/// Response to a chat message
/// </summary>
public class ChatMessageResponse
{
    /// <summary>
    /// Message ID
    /// </summary>
    public string MessageId { get; set; } = string.Empty;

    /// <summary>
    /// Session ID
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// AI GAgent response content
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Whether this was a streaming response
    /// </summary>
    public bool IsStreaming { get; set; }

    /// <summary>
    /// Response timestamp
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Response metadata
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    /// <summary>
    /// Token usage information
    /// </summary>
    public TokenUsageInfo? TokenUsage { get; set; }

    /// <summary>
    /// Response generation time
    /// </summary>
    public TimeSpan GenerationTime { get; set; }
}

/// <summary>
/// Token usage information
/// </summary>
public class TokenUsageInfo
{
    /// <summary>
    /// Number of tokens in the prompt
    /// </summary>
    public int PromptTokens { get; set; }

    /// <summary>
    /// Number of tokens in the completion
    /// </summary>
    public int CompletionTokens { get; set; }

    /// <summary>
    /// Total number of tokens used
    /// </summary>
    public int TotalTokens { get; set; }
}