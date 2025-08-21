# Aevatar Smith

**Aevatar Smith** is a sophisticated debugging and development tool specifically designed for GAgents (Grain-based Agents) in the Aevatar ecosystem. It provides an interactive environment for testing, debugging, and refining both Tool GAgents and Chat AI GAgents.

## Features

### 🔧 Tool GAgent Debugging
- **Event Execution**: Execute events using GAgentExecutor
- **Result Monitoring**: Observe ResultGAgent events in real-time
- **State Inspection**: View and track GAgent state changes
- **Execution History**: Maintain detailed logs of all event executions

### 💬 Chat AI GAgent Interface  
- **Interactive Chat**: Real-time conversations with AI GAgents
- **System Prompt Management**: Configure and switch between different system prompts
- **Streaming Responses**: Support for real-time streaming AI responses
- **Chat History**: Full conversation history with export capabilities

### 🔍 GAgent Discovery
- **Automatic Discovery**: Scan and categorize all available GAgents
- **Type Classification**: Distinguish between Tool and AI GAgents
- **Metadata Inspection**: View detailed information about each GAgent
- **Availability Checking**: Verify which GAgents are ready for debugging

### 🌐 Modern Frontend (Moonbit)
- **Moonbit Integration**: Modern frontend built with Moonbit language
- **Real-time Updates**: SignalR integration for live debugging feedback
- **Responsive Design**: Works seamlessly across desktop and mobile
- **Interactive UI**: Intuitive interface for both debugging modes

## Architecture

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Frontend      │    │     Client      │    │      Host       │
│   (Moonbit)     │◄──►│   (Web API)     │◄──►│   (Orleans)     │
│                 │    │                 │    │                 │
│ • GAgent List   │    │ • Controllers   │    │ • GAgent Silo   │
│ • Debug UI      │    │ • SignalR Hub   │    │ • Discovery     │
│ • Chat Interface│    │ • API Services  │    │ • Executors     │
└─────────────────┘    └─────────────────┘    └─────────────────┘
```

### Components

1. **Aevatar.Smith.Core**: Core interfaces and models
2. **Aevatar.Smith.Host**: Orleans silo hosting GAgents  
3. **Aevatar.Smith.Client**: Web API server with SignalR
4. **Frontend**: Moonbit-based interactive interface

## Quick Start

### Prerequisites

- .NET 8.0 or later
- Orleans-compatible database (for production)
- Moonbit compiler (for frontend development)

### Installation

1. **Clone and setup**:
   ```bash
   git clone <repository>
   cd aevatar-smith
   ```

2. **Start Smith**:
   ```bash
   chmod +x quickstart.sh
   ./quickstart.sh
   ```

3. **Open in browser**:
   Navigate to `http://localhost:5000`

### Manual Setup

1. **Build projects**:
   ```bash
   dotnet build aevatar-smith.sln
   ```

2. **Start Host** (terminal 1):
   ```bash
   cd src/Aevatar.Smith.Host
   dotnet run
   ```

3. **Start Client** (terminal 2):
   ```bash
   cd src/Aevatar.Smith.Client  
   dotnet run
   ```

## Usage

### Debugging Tool GAgents

1. **Discover GAgents**: View all available Tool GAgents in the discovery panel
2. **Start Debug Session**: Select a GAgent and create a new debugging session
3. **Execute Events**: Send events to the GAgent using the event executor
4. **Monitor Results**: Watch for ResultGAgent events and state changes
5. **Inspect History**: Review execution history and performance metrics

### Chatting with AI GAgents

1. **Select AI GAgent**: Choose from available Chat AI GAgents
2. **Configure Session**: Set system prompts and chat parameters
3. **Start Conversation**: Begin real-time chat with the AI GAgent
4. **Stream Responses**: Receive streaming responses for better interactivity
5. **Manage History**: Clear, export, or search through chat history

## API Documentation

### Discovery API
- `GET /api/gagentdiscovery` - List all GAgents
- `GET /api/gagentdiscovery/tool` - List Tool GAgents  
- `GET /api/gagentdiscovery/chatai` - List Chat AI GAgents
- `POST /api/gagentdiscovery/refresh` - Refresh discovery cache

### Debug API
- `POST /api/debug/sessions` - Start debug session
- `POST /api/debug/sessions/{id}/execute` - Execute event
- `GET /api/debug/sessions/{id}/history` - Get execution history
- `GET /api/debug/sessions/{id}/state` - Get current state

### Chat API  
- `POST /api/chat/sessions` - Start chat session
- `POST /api/chat/sessions/{id}/messages` - Send message
- `GET /api/chat/sessions/{id}/history` - Get chat history
- `PUT /api/chat/sessions/{id}/prompt` - Update system prompt

### SignalR Hub
- **Connection**: `ws://localhost:5000/smithHub`
- **Events**: `DebugEvent`, `ChatChunk`, `ExecutionResult`

## Configuration

### appsettings.json (Host)
```json
{
  "Smith": {
    "GAgentDiscovery": {
      "ScanAssemblies": [
        "Aevatar.GAgents.MCP",
        "Aevatar.GAgents.AIGAgent"
      ]
    }
  }
}
```

### appsettings.json (Client)
```json
{
  "Smith": {
    "Frontend": {
      "MoonbitBuildOutput": "../../../frontend/target"
    },
    "Chat": {
      "MaxHistoryLength": 50,
      "EnableStreamingResponses": true
    }
  }
}
```

## Development

### Frontend Development (Moonbit)

1. **Install Moonbit**:
   ```bash
   # Follow instructions at https://www.moonbitlang.com/
   ```

2. **Build frontend**:
   ```bash
   cd frontend
   moon build --target js
   ```

3. **Watch mode**:
   ```bash
   moon build --target js --watch
   ```

### Adding New GAgents

Smith automatically discovers GAgents with the `[GAgent]` attribute or inheriting from:
- `GAgentBase<TState, TStateLogEvent>` (Tool GAgents)
- `AIGAgentBase<TState, TStateLogEvent>` (Chat AI GAgents)

### Custom Event Types

To debug custom events, ensure they inherit from `EventBase`:

```csharp
public class CustomEvent : EventBase
{
    public string Data { get; set; }
    // ... other properties
}
```

## Monitoring

- **Orleans Dashboard**: `http://localhost:8080`
- **Smith Web Interface**: `http://localhost:5000`  
- **Host Logs**: `host.log`
- **Client Logs**: `client.log`

## Troubleshooting

### Common Issues

1. **Port Conflicts**: Modify ports in appsettings.json
2. **GAgent Not Found**: Check assembly scanning configuration
3. **Orleans Connection Issues**: Verify Orleans cluster is running
4. **Frontend Not Loading**: Rebuild Moonbit frontend

### Debug Commands

```bash
# Check running processes
ps aux | grep Aevatar.Smith

# View logs in real-time  
tail -f host.log
tail -f client.log

# Clean restart
./shutdown.sh && ./quickstart.sh
```

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make changes following the existing patterns
4. Test with various GAgent types
5. Submit a pull request

## License

This project is part of the Aevatar ecosystem. See the main Aevatar license for details.

---

**Happy GAgent Debugging!** 🚀