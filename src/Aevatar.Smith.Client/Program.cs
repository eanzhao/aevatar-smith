using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Orleans;
using Aevatar.Core;
using Aevatar.Core.Abstractions;
using Aevatar.Core.Abstractions.Plugin;
using Aevatar.Plugins;
using Aevatar.GAgents.Executor;
using Aevatar.Smith.Client;
using Aevatar.Smith.Core;
using Aevatar.Smith.Core.Services;
using Aevatar.Smith.Client.Hubs;
using Microsoft.Extensions.Configuration;

Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");

var builder = WebApplication.CreateBuilder(args);

// Add configuration files
builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

// Add secrets file with error handling
try
{
    builder.Configuration.AddJsonFile("appsettings.secrets.json", optional: true, reloadOnChange: true);
}
catch (Exception ex)
{
    Console.WriteLine($"Warning: Failed to load appsettings.secrets.json: {ex.Message}");
    Console.WriteLine("The application will continue without this configuration file.");
}

builder.Configuration.AddEnvironmentVariables();

// Add services
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(builder =>
    {
        builder.WithOrigins("http://localhost:3000", "http://localhost:8080", "http://localhost:5001")
               .AllowAnyHeader()
               .AllowAnyMethod()
               .AllowCredentials();
    });
});

// Simplified configuration - no Orleans client for now
// Force load GAgent assemblies to ensure they are discoverable
ForceLoadGAgentAssemblies();

// Add Smith-specific services (simplified for Client)
builder.Services.AddSingleton<IGAgentDiscoveryService, SimpleGAgentDiscoveryService>();
builder.Services.AddSingleton<ISmithDebugService, SmithDebugService>();
builder.Services.AddSingleton<ISmithChatService, SmithChatService>();
builder.Services.AddSingleton<SmithHubNotificationService>();

// Add placeholder Orleans services (will connect to Host via HTTP)
builder.Services.AddSingleton<IClusterClient>(sp => 
{
    // Return null for now - will use HTTP API calls
    return null!;
});
builder.Services.AddSingleton<IGAgentExecutor>(sp => 
{
    // Return null for now - will use HTTP API calls
    return null!;
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();

// Map controllers and SignalR hubs
app.MapControllers();
app.MapHub<SmithDebugHub>("/smithHub");

// Map fallback to frontend
app.MapFallbackToFile("index.html");

// Launch browser on startup
app.Lifetime.ApplicationStarted.Register(() =>
{
    var urls = app.Urls;
    var url = urls.FirstOrDefault() ?? "http://localhost:5001";

    Console.WriteLine($"[Smith Client] Application started. Access Smith at: {url}");

    // Try to open browser (may not work in Docker)
    try
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }
    catch
    {
        Console.WriteLine($"[Smith Client] Could not launch browser. Please open {url} manually.");
    }
});

Console.WriteLine("[Smith Client] Starting Web API server...");
await app.RunAsync();

/// <summary>
/// Force load GAgent assemblies to ensure they are discoverable
/// </summary>
static void ForceLoadGAgentAssemblies()
{
    try
    {
        // Reference types from each GAgent assembly to force loading
        var mcpType = typeof(Aevatar.GAgents.MCP.GAgents.MCPGAgent);
        var executorType = typeof(Aevatar.GAgents.Executor.EventHandlerExecutorGAgent);
        var aiGAgentType = typeof(Aevatar.GAgents.AIGAgent.Agent.AIGAgentBase<,,>);
        
        Console.WriteLine($"[Smith Client] Force loaded assemblies: {mcpType.Assembly.GetName().Name}, {executorType.Assembly.GetName().Name}, {aiGAgentType.Assembly.GetName().Name}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Smith Client] Error force loading GAgent assemblies: {ex.Message}");
    }
}