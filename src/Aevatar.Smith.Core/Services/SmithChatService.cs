using System.Collections.Concurrent;
using Aevatar.Smith.Core.Models;
using Aevatar.Smith.Core.DTOs;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Aevatar.Smith.Core.Services;

/// <summary>
/// Implementation of Smith chat service
/// </summary>
public class SmithChatService : ISmithChatService
{
    private readonly ILogger<SmithChatService> _logger;
    private readonly IClusterClient _clusterClient;
    private readonly ConcurrentDictionary<string, ChatSessionInfo> _activeSessions = new();
    private readonly ConcurrentDictionary<string, List<ChatMessage>> _chatHistories = new();

    public SmithChatService(
        ILogger<SmithChatService> logger,
        IClusterClient clusterClient)
    {
        _logger = logger;
        _clusterClient = clusterClient;
    }

    public async Task<ChatSessionInfo> StartChatSessionAsync(StartChatSessionRequest request)
    {
        _logger.LogInformation("Starting chat session with AI GAgent {TypeName}", request.GAgentTypeName);

        var sessionId = Guid.NewGuid().ToString();
        var instanceId = request.GAgentInstanceId ?? Guid.NewGuid().ToString();

        var sessionInfo = new ChatSessionInfo
        {
            SessionId = sessionId,
            GAgentTypeName = request.GAgentTypeName,
            GAgentInstanceId = instanceId,
            SystemPrompt = request.SystemPrompt ?? "",
            Configuration = request.Configuration,
            Status = ChatSessionStatus.Active
        };

        _activeSessions[sessionId] = sessionInfo;
        _chatHistories[sessionId] = new List<ChatMessage>();

        // Add system message if system prompt is provided
        if (!string.IsNullOrEmpty(request.SystemPrompt))
        {
            var systemMessage = new ChatMessage
            {
                SessionId = sessionId,
                Role = ChatMessageRole.System,
                Content = request.SystemPrompt
            };
            _chatHistories[sessionId].Add(systemMessage);
        }

        _logger.LogInformation("Chat session {SessionId} started with AI GAgent {TypeName}", 
            sessionId, request.GAgentTypeName);

        return sessionInfo;
    }

    public async Task<bool> StopChatSessionAsync(string sessionId)
    {
        if (!_activeSessions.TryGetValue(sessionId, out var session))
        {
            _logger.LogWarning("Attempted to stop non-existent chat session {SessionId}", sessionId);
            return false;
        }

        session.Status = ChatSessionStatus.Stopped;
        
        _logger.LogInformation("Chat session {SessionId} stopped", sessionId);

        // Clean up after a delay
        Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromMinutes(10));
            _activeSessions.TryRemove(sessionId, out _);
            _chatHistories.TryRemove(sessionId, out _);
        });

        return true;
    }

    public async Task<ChatMessageResponse> SendMessageAsync(SendChatMessageRequest request)
    {
        if (!_activeSessions.TryGetValue(request.SessionId, out var session))
        {
            throw new InvalidOperationException($"Chat session {request.SessionId} not found");
        }

        var startTime = DateTime.UtcNow;
        var messageId = Guid.NewGuid().ToString();

        _logger.LogInformation("Processing chat message in session {SessionId}", request.SessionId);

        try
        {
            // Add user message to history
            var userMessage = new ChatMessage
            {
                MessageId = messageId + "_user",
                SessionId = request.SessionId,
                Role = ChatMessageRole.User,
                Content = request.Message,
                Metadata = request.Context
            };

            if (_chatHistories.TryGetValue(request.SessionId, out var history))
            {
                history.Add(userMessage);
                
                // Keep only recent messages based on configuration
                if (history.Count > session.Configuration.MaxHistoryLength)
                {
                    var systemMessages = history.Where(m => m.Role == ChatMessageRole.System).ToList();
                    var otherMessages = history.Where(m => m.Role != ChatMessageRole.System).ToList();
                    
                    // Keep system messages + recent other messages
                    var keepCount = session.Configuration.MaxHistoryLength - systemMessages.Count;
                    var recentMessages = otherMessages.TakeLast(keepCount).ToList();
                    
                    history.Clear();
                    history.AddRange(systemMessages);
                    history.AddRange(recentMessages);
                }
            }

            // Get AI GAgent response
            var aiResponse = await GetAIGAgentResponseAsync(session, request);

            // Add AI response to history
            var assistantMessage = new ChatMessage
            {
                MessageId = messageId + "_assistant",
                SessionId = request.SessionId,
                Role = ChatMessageRole.Assistant,
                Content = aiResponse.Content,
                Metadata = aiResponse.Metadata
            };

            if (_chatHistories.TryGetValue(request.SessionId, out var historyAfter))
            {
                historyAfter.Add(assistantMessage);
            }

            // Update session statistics
            session.MessageCount++;
            session.LastActivity = DateTime.UtcNow;

            _logger.LogInformation("Chat message processed successfully in session {SessionId}", request.SessionId);

            return aiResponse;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message in session {SessionId}", request.SessionId);
            
            return new ChatMessageResponse
            {
                MessageId = messageId,
                SessionId = request.SessionId,
                Content = $"Error processing message: {ex.Message}",
                Timestamp = startTime,
                GenerationTime = DateTime.UtcNow - startTime
            };
        }
    }

    public async Task<ChatMessageResponse> SendMessageStreamingAsync(
        SendChatMessageRequest request, 
        Func<ChatChunk, Task> onChunk)
    {
        // For now, implement as non-streaming and send as single chunk
        var response = await SendMessageAsync(request);
        
        var chunk = new ChatChunk
        {
            SessionId = request.SessionId,
            MessageId = response.MessageId,
            Content = response.Content,
            IsComplete = true
        };

        await onChunk(chunk);

        response.IsStreaming = true;
        return response;
    }

    public async Task<List<ChatMessage>> GetChatHistoryAsync(string sessionId)
    {
        if (_chatHistories.TryGetValue(sessionId, out var history))
        {
            return history.ToList();
        }
        
        return new List<ChatMessage>();
    }

    public async Task<bool> ClearChatHistoryAsync(string sessionId)
    {
        if (!_activeSessions.TryGetValue(sessionId, out var session))
        {
            return false;
        }

        if (_chatHistories.TryGetValue(sessionId, out var history))
        {
            // Keep system messages, clear everything else
            var systemMessages = history.Where(m => m.Role == ChatMessageRole.System).ToList();
            history.Clear();
            history.AddRange(systemMessages);
            
            session.MessageCount = systemMessages.Count;
            
            _logger.LogInformation("Cleared chat history for session {SessionId}", sessionId);
            return true;
        }

        return false;
    }

    public async Task<List<ChatSessionInfo>> GetActiveSessionsAsync()
    {
        return _activeSessions.Values
            .Where(s => s.Status == ChatSessionStatus.Active)
            .ToList();
    }

    public async Task<List<SystemPromptInfo>> GetSystemPromptsAsync(string gagentTypeName)
    {
        // This would typically load from configuration or database
        // For now, return some default prompts
        return new List<SystemPromptInfo>
        {
            new SystemPromptInfo
            {
                Name = "Default",
                Content = "You are a helpful AI assistant. Respond clearly and concisely.",
                Description = "Default system prompt",
                IsDefault = true
            },
            new SystemPromptInfo
            {
                Name = "Debug Assistant",
                Content = "You are a debugging assistant. Help users understand and troubleshoot their code and systems.",
                Description = "Specialized for debugging tasks"
            },
            new SystemPromptInfo
            {
                Name = "Code Reviewer",
                Content = "You are a code reviewer. Analyze code for quality, performance, and best practices.",
                Description = "Specialized for code review"
            }
        };
    }

    public async Task<bool> UpdateSystemPromptAsync(string sessionId, string systemPrompt)
    {
        if (!_activeSessions.TryGetValue(sessionId, out var session))
        {
            return false;
        }

        session.SystemPrompt = systemPrompt;

        // Update system message in history
        if (_chatHistories.TryGetValue(sessionId, out var history))
        {
            var systemMessage = history.FirstOrDefault(m => m.Role == ChatMessageRole.System);
            if (systemMessage != null)
            {
                systemMessage.Content = systemPrompt;
            }
            else
            {
                // Add new system message at the beginning
                var newSystemMessage = new ChatMessage
                {
                    SessionId = sessionId,
                    Role = ChatMessageRole.System,
                    Content = systemPrompt
                };
                history.Insert(0, newSystemMessage);
            }
        }

        _logger.LogInformation("Updated system prompt for session {SessionId}", sessionId);
        return true;
    }

    private async Task<ChatMessageResponse> GetAIGAgentResponseAsync(
        ChatSessionInfo session, 
        SendChatMessageRequest request)
    {
        // This is where you would integrate with the actual AI GAgent
        // For now, return a placeholder response
        
        await Task.Delay(500); // Simulate processing time

        var response = new ChatMessageResponse
        {
            MessageId = Guid.NewGuid().ToString(),
            SessionId = request.SessionId,
            Content = $"This is a placeholder response to: '{request.Message}'",
            IsStreaming = request.EnableStreaming,
            GenerationTime = TimeSpan.FromMilliseconds(500),
            TokenUsage = new TokenUsageInfo
            {
                PromptTokens = 50,
                CompletionTokens = 20,
                TotalTokens = 70
            }
        };

        return response;
    }
}