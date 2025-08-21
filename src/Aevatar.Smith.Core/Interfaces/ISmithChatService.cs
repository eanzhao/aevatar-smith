using Aevatar.Smith.Core.Models;
using Aevatar.Smith.Core.DTOs;

namespace Aevatar.Smith.Core;

/// <summary>
/// Service for chatting with AI GAgents
/// </summary>
public interface ISmithChatService
{
    /// <summary>
    /// Start a chat session with an AI GAgent
    /// </summary>
    /// <param name="request">Chat session request</param>
    /// <returns>Chat session information</returns>
    Task<ChatSessionInfo> StartChatSessionAsync(StartChatSessionRequest request);

    /// <summary>
    /// Stop a chat session
    /// </summary>
    /// <param name="sessionId">Session ID</param>
    /// <returns>True if successfully stopped</returns>
    Task<bool> StopChatSessionAsync(string sessionId);

    /// <summary>
    /// Send a message to an AI GAgent
    /// </summary>
    /// <param name="request">Chat message request</param>
    /// <returns>AI GAgent response</returns>
    Task<ChatMessageResponse> SendMessageAsync(SendChatMessageRequest request);

    /// <summary>
    /// Send a message with streaming response
    /// </summary>
    /// <param name="request">Chat message request</param>
    /// <param name="onChunk">Callback for streaming chunks</param>
    /// <returns>Final response when streaming is complete</returns>
    Task<ChatMessageResponse> SendMessageStreamingAsync(
        SendChatMessageRequest request, 
        Func<ChatChunk, Task> onChunk);

    /// <summary>
    /// Get chat history for a session
    /// </summary>
    /// <param name="sessionId">Session ID</param>
    /// <returns>List of chat messages</returns>
    Task<List<ChatMessage>> GetChatHistoryAsync(string sessionId);

    /// <summary>
    /// Clear chat history for a session
    /// </summary>
    /// <param name="sessionId">Session ID</param>
    /// <returns>True if successfully cleared</returns>
    Task<bool> ClearChatHistoryAsync(string sessionId);

    /// <summary>
    /// Get all active chat sessions
    /// </summary>
    /// <returns>List of active chat sessions</returns>
    Task<List<ChatSessionInfo>> GetActiveSessionsAsync();

    /// <summary>
    /// Get available system prompts for an AI GAgent
    /// </summary>
    /// <param name="gagentTypeName">GAgent type name</param>
    /// <returns>List of system prompts</returns>
    Task<List<SystemPromptInfo>> GetSystemPromptsAsync(string gagentTypeName);

    /// <summary>
    /// Update system prompt for a chat session
    /// </summary>
    /// <param name="sessionId">Session ID</param>
    /// <param name="systemPrompt">New system prompt</param>
    /// <returns>True if successfully updated</returns>
    Task<bool> UpdateSystemPromptAsync(string sessionId, string systemPrompt);
}