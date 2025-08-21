# Aevatar Smith 

**Aevatar Smith** 是一个专为Aevatar生态系统中GAgents（基于Grain的代理）设计的高级调试和开发工具。它为测试、调试和完善Tool GAgents和Chat AI GAgents提供了交互式环境。

## 功能特性

### 🔧 Tool GAgent 调试
- **事件执行**: 使用GAgentExecutor执行事件
- **结果监控**: 实时观察ResultGAgent事件
- **状态检查**: 查看和跟踪GAgent状态变化
- **执行历史**: 维护所有事件执行的详细日志

### 💬 Chat AI GAgent 界面
- **交互式聊天**: 与AI GAgents进行实时对话
- **系统提示管理**: 配置和切换不同的系统提示
- **流式响应**: 支持实时流式AI响应
- **聊天历史**: 完整的对话历史记录和导出功能

### 🔍 GAgent 发现
- **自动发现**: 扫描和分类所有可用的GAgents
- **类型分类**: 区分Tool和AI GAgents
- **元数据检查**: 查看每个GAgent的详细信息
- **可用性检查**: 验证哪些GAgents可以进行调试

### 🌐 现代前端 (Moonbit)
- **Moonbit集成**: 使用Moonbit语言构建的现代前端
- **实时更新**: SignalR集成，提供实时调试反馈
- **响应式设计**: 在桌面和移动端无缝运行
- **交互式UI**: 为两种调试模式提供直观界面

## 项目架构

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Frontend      │    │     Client      │    │      Host       │
│   (Moonbit)     │◄──►│   (Web API)     │◄──►│   (Orleans)     │
│                 │    │                 │    │                 │
│ • GAgent列表    │    │ • 控制器        │    │ • GAgent Silo   │
│ • 调试界面      │    │ • SignalR Hub   │    │ • 发现服务      │
│ • 聊天界面      │    │ • API服务       │    │ • 执行器        │
└─────────────────┘    └─────────────────┘    └─────────────────┘
```

### 核心组件

1. **Aevatar.Smith.Core**: 核心接口和模型
2. **Aevatar.Smith.Host**: 托管GAgents的Orleans silo
3. **Aevatar.Smith.Client**: 包含SignalR的Web API服务器
4. **Frontend**: 基于Moonbit的交互式界面

## 快速开始

### 先决条件

- .NET 9.0 或更高版本
- 兼容Orleans的数据库（生产环境）
- Moonbit编译器（前端开发）

### 安装

1. **克隆和设置**:
   ```bash
   git clone <仓库地址>
   cd aevatar-smith
   ```

2. **启动Smith**:
   ```bash
   chmod +x quickstart.sh
   ./quickstart.sh
   ```

3. **在浏览器中打开**:
   访问 `http://localhost:5000`

### 手动设置

1. **构建项目**:
   ```bash
   dotnet build aevatar-smith.sln
   ```

2. **启动Host**（终端1）:
   ```bash
   cd src/Aevatar.Smith.Host
   dotnet run
   ```

3. **启动Client**（终端2）:
   ```bash
   cd src/Aevatar.Smith.Client  
   dotnet run
   ```

## 使用方法

### 调试Tool GAgents

1. **发现GAgents**: 在发现面板中查看所有可用的Tool GAgents
2. **启动调试会话**: 选择一个GAgent并创建新的调试会话
3. **执行事件**: 使用事件执行器向GAgent发送事件
4. **监控结果**: 观察ResultGAgent事件和状态变化
5. **检查历史**: 查看执行历史和性能指标

### 与AI GAgents聊天

1. **选择AI GAgent**: 从可用的Chat AI GAgents中选择
2. **配置会话**: 设置系统提示和聊天参数
3. **开始对话**: 与AI GAgent开始实时聊天
4. **流式响应**: 接收流式响应以获得更好的交互性
5. **管理历史**: 清除、导出或搜索聊天历史

## API 文档

### 发现 API
- `GET /api/gagentdiscovery` - 列出所有GAgents
- `GET /api/gagentdiscovery/tool` - 列出Tool GAgents  
- `GET /api/gagentdiscovery/chatai` - 列出Chat AI GAgents
- `POST /api/gagentdiscovery/refresh` - 刷新发现缓存

### 调试 API
- `POST /api/debug/sessions` - 启动调试会话
- `POST /api/debug/sessions/{id}/execute` - 执行事件
- `GET /api/debug/sessions/{id}/history` - 获取执行历史
- `GET /api/debug/sessions/{id}/state` - 获取当前状态

### 聊天 API  
- `POST /api/chat/sessions` - 启动聊天会话
- `POST /api/chat/sessions/{id}/messages` - 发送消息
- `GET /api/chat/sessions/{id}/history` - 获取聊天历史
- `PUT /api/chat/sessions/{id}/prompt` - 更新系统提示

### SignalR Hub
- **连接**: `ws://localhost:5000/smithHub`
- **事件**: `DebugEvent`, `ChatChunk`, `ExecutionResult`

## 配置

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

## 开发

### 前端开发 (Moonbit)

1. **安装Moonbit**:
   ```bash
   # 按照 https://www.moonbitlang.com/ 的说明操作
   ```

2. **构建前端**:
   ```bash
   cd frontend
   moon build --target js
   ```

3. **监视模式**:
   ```bash
   moon build --target js --watch
   ```

### 添加新的GAgents

Smith自动发现带有`[GAgent]`属性或继承自以下类的GAgents：
- `GAgentBase<TState, TStateLogEvent>` (Tool GAgents)
- `AIGAgentBase<TState, TStateLogEvent>` (Chat AI GAgents)

### 自定义事件类型

要调试自定义事件，确保它们继承自`EventBase`：

```csharp
public class CustomEvent : EventBase
{
    public string Data { get; set; }
    // ... 其他属性
}
```

## 监控

- **Orleans仪表板**: `http://localhost:8080`
- **Smith Web界面**: `http://localhost:5000`  
- **Host日志**: `host.log`
- **Client日志**: `client.log`

## 故障排除

### 常见问题

1. **端口冲突**: 在appsettings.json中修改端口
2. **找不到GAgent**: 检查程序集扫描配置
3. **Orleans连接问题**: 验证Orleans集群是否运行
4. **前端未加载**: 重新构建Moonbit前端

### 调试命令

```bash
# 检查运行的进程
ps aux | grep Aevatar.Smith

# 实时查看日志  
tail -f host.log
tail -f client.log

# 清理重启
./shutdown.sh && ./quickstart.sh
```

## 贡献

1. Fork仓库
2. 创建功能分支
3. 按照现有模式进行更改
4. 使用各种GAgent类型进行测试
5. 提交Pull Request

## 许可证

此项目是Aevatar生态系统的一部分。请参阅主要Aevatar许可证了解详情。

---

**快乐的GAgent调试！** 🚀

## 当前状态

✅ **已完成**:
- 项目结构初始化
- Host服务创建（Orleans silo）
- Client服务创建（Web API + SignalR）
- 核心服务接口和实现
- API控制器（发现、调试、聊天）
- 前端界面（HTML + JavaScript）
- quickstart.sh脚本
- .NET 9.0兼容性

⏳ **待完成**:
- Moonbit前端集成
- GAgent发现功能完善
- Tool GAgent调试界面优化
- Chat AI GAgent对话功能增强
- 包版本兼容性最终修复

当前项目已具备完整的架构和基础功能，可以开始使用和进一步开发。