using System.Collections.Concurrent;
using Aevatar.Smith.Core.Models;
using Aevatar.Smith.Core.DTOs;
using Aevatar.Core.Abstractions;
using Aevatar.GAgents.Executor;
using Microsoft.Extensions.Logging;
using Orleans;

namespace Aevatar.Smith.Core.Services;

/// <summary>
/// Implementation of Smith debug service
/// </summary>
public class SmithDebugService : ISmithDebugService
{
    private readonly ILogger<SmithDebugService> _logger;
    private readonly IClusterClient _clusterClient;
    private readonly IGAgentExecutor _gagentExecutor;
    private readonly ConcurrentDictionary<string, DebugSessionInfo> _activeSessions = new();
    private readonly ConcurrentDictionary<string, List<ExecutionHistoryEntry>> _executionHistory = new();
    private readonly ConcurrentDictionary<string, Func<DebugEvent, Task>> _eventSubscriptions = new();

    public SmithDebugService(
        ILogger<SmithDebugService> logger,
        IClusterClient clusterClient,
        IGAgentExecutor gagentExecutor)
    {
        _logger = logger;
        _clusterClient = clusterClient;
        _gagentExecutor = gagentExecutor;
    }

    public async Task<DebugSessionInfo> StartDebugSessionAsync(StartDebugSessionRequest request)
    {
        _logger.LogInformation("Starting debug session for GAgent {TypeName}", request.GAgentTypeName);

        var sessionId = Guid.NewGuid().ToString();
        var instanceId = request.GAgentInstanceId ?? Guid.NewGuid().ToString();

        var sessionInfo = new DebugSessionInfo
        {
            SessionId = sessionId,
            GAgentTypeName = request.GAgentTypeName,
            GAgentInstanceId = instanceId,
            Configuration = request.Configuration,
            Status = DebugSessionStatus.Active
        };

        _activeSessions[sessionId] = sessionInfo;
        _executionHistory[sessionId] = new List<ExecutionHistoryEntry>();

        _logger.LogInformation("Debug session {SessionId} started for GAgent {TypeName}", 
            sessionId, request.GAgentTypeName);

        // Notify subscribers
        await NotifyDebugEventAsync(sessionId, new DebugEvent
        {
            SessionId = sessionId,
            EventType = DebugEventType.SessionStarted,
            Data = Newtonsoft.Json.JsonConvert.SerializeObject(sessionInfo)
        });

        return sessionInfo;
    }

    public async Task<bool> StopDebugSessionAsync(string sessionId)
    {
        if (!_activeSessions.TryGetValue(sessionId, out var session))
        {
            _logger.LogWarning("Attempted to stop non-existent debug session {SessionId}", sessionId);
            return false;
        }

        session.Status = DebugSessionStatus.Stopped;
        
        _logger.LogInformation("Debug session {SessionId} stopped", sessionId);

        // Notify subscribers
        await NotifyDebugEventAsync(sessionId, new DebugEvent
        {
            SessionId = sessionId,
            EventType = DebugEventType.SessionStopped,
            Data = Newtonsoft.Json.JsonConvert.SerializeObject(session)
        });

        // Clean up after a delay
        Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromMinutes(5));
            _activeSessions.TryRemove(sessionId, out _);
            _executionHistory.TryRemove(sessionId, out _);
            
            // Remove event subscriptions for this session
            var subscriptionsToRemove = _eventSubscriptions.Keys
                .Where(k => k.StartsWith(sessionId))
                .ToList();
            
            foreach (var subId in subscriptionsToRemove)
            {
                _eventSubscriptions.TryRemove(subId, out _);
            }
        });

        return true;
    }

    public async Task<EventExecutionResult> ExecuteEventAsync(ExecuteEventRequest request)
    {
        if (!_activeSessions.TryGetValue(request.SessionId, out var session))
        {
            throw new InvalidOperationException($"Debug session {request.SessionId} not found");
        }

        var executionId = Guid.NewGuid().ToString();
        var startTime = DateTime.UtcNow;

        _logger.LogInformation("Executing event {EventType} in session {SessionId}", 
            request.Event.GetType().Name, request.SessionId);

        try
        {
            // Use GAgentExecutor to execute the event
            var resultEvents = new List<EventBase>();
            var stateChanges = new List<StateChangeInfo>();

            // This is a simplified implementation - in reality you'd need to:
            // 1. Create or get the GAgent instance
            // 2. Execute the event through GAgentExecutor
            // 3. Monitor for result events
            // 4. Track state changes

            // For now, simulate execution
            await Task.Delay(100); // Simulate processing time

            var result = new EventExecutionResult
            {
                ExecutionId = executionId,
                IsSuccess = true,
                Duration = DateTime.UtcNow - startTime,
                ResultEvents = resultEvents,
                StateChanges = stateChanges,
                Timestamp = startTime
            };

            // Add to execution history
            var historyEntry = new ExecutionHistoryEntry
            {
                ExecutionId = executionId,
                Event = request.Event,
                Result = result,
                Timestamp = startTime
            };

            if (_executionHistory.TryGetValue(request.SessionId, out var history))
            {
                history.Add(historyEntry);
                
                // Keep only the most recent entries
                if (history.Count > session.Configuration.MaxExecutionHistory)
                {
                    history.RemoveRange(0, history.Count - session.Configuration.MaxExecutionHistory);
                }
            }

            // Update session statistics
            session.ExecutedEventCount++;
            session.LastActivity = DateTime.UtcNow;

            // Notify subscribers
            await NotifyDebugEventAsync(request.SessionId, new DebugEvent
            {
                SessionId = request.SessionId,
                EventType = DebugEventType.EventExecuted,
                Data = Newtonsoft.Json.JsonConvert.SerializeObject(result)
            });

            _logger.LogInformation("Event execution {ExecutionId} completed successfully", executionId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing event in session {SessionId}", request.SessionId);

            var result = new EventExecutionResult
            {
                ExecutionId = executionId,
                IsSuccess = false,
                ErrorMessage = ex.Message,
                Duration = DateTime.UtcNow - startTime,
                Timestamp = startTime
            };

            // Notify subscribers of error
            await NotifyDebugEventAsync(request.SessionId, new DebugEvent
            {
                SessionId = request.SessionId,
                EventType = DebugEventType.ErrorOccurred,
                Data = Newtonsoft.Json.JsonConvert.SerializeObject(result),
                Severity = DebugEventSeverity.Error
            });

            return result;
        }
    }

    public async Task<List<ExecutionHistoryEntry>> GetExecutionHistoryAsync(string sessionId)
    {
        if (_executionHistory.TryGetValue(sessionId, out var history))
        {
            return history.ToList();
        }
        
        return new List<ExecutionHistoryEntry>();
    }

    public async Task<GAgentStateSnapshot> GetGAgentStateAsync(string sessionId)
    {
        if (!_activeSessions.TryGetValue(sessionId, out var session))
        {
            throw new InvalidOperationException($"Debug session {sessionId} not found");
        }

        // This would need to be implemented to get actual GAgent state
        // For now, return a placeholder
        return new GAgentStateSnapshot
        {
            SessionId = sessionId,
            GAgentInstanceId = session.GAgentInstanceId,
            StateData = "{}",  // Would contain actual state JSON
            StateTypeName = "Unknown",
            Timestamp = DateTime.UtcNow
        };
    }

    public async Task<List<DebugSessionInfo>> GetActiveSessionsAsync()
    {
        return _activeSessions.Values
            .Where(s => s.Status == DebugSessionStatus.Active)
            .ToList();
    }

    public async Task<string> SubscribeToDebugEventsAsync(string sessionId, Func<DebugEvent, Task> callback)
    {
        var subscriptionId = $"{sessionId}_{Guid.NewGuid()}";
        _eventSubscriptions[subscriptionId] = callback;
        
        _logger.LogInformation("Created debug event subscription {SubscriptionId} for session {SessionId}", 
            subscriptionId, sessionId);
        
        return subscriptionId;
    }

    public async Task<bool> UnsubscribeFromDebugEventsAsync(string subscriptionId)
    {
        var removed = _eventSubscriptions.TryRemove(subscriptionId, out _);
        
        if (removed)
        {
            _logger.LogInformation("Removed debug event subscription {SubscriptionId}", subscriptionId);
        }
        
        return removed;
    }

    private async Task NotifyDebugEventAsync(string sessionId, DebugEvent debugEvent)
    {
        var relevantSubscriptions = _eventSubscriptions
            .Where(kvp => kvp.Key.StartsWith(sessionId))
            .ToList();

        foreach (var subscription in relevantSubscriptions)
        {
            try
            {
                await subscription.Value(debugEvent);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error notifying debug event subscription {SubscriptionId}", 
                    subscription.Key);
            }
        }
    }
}