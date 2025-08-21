using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orleans;
using Orleans.Hosting;
using Orleans.Configuration;
using OrleansDashboard;
using Aevatar.Core;
using Aevatar.Core.Abstractions;
using Aevatar.Core.Abstractions.Plugin;
using Aevatar.Plugins;
using Aevatar.Smith.Core;
using Aevatar.Smith.Core.Services;

Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");

var builder = Host.CreateDefaultBuilder(args);

builder.UseOrleans((ctx, siloBuilder) =>
{
    siloBuilder
        .UseLocalhostClustering()
        .ConfigureLogging(logging => logging.AddConsole())
        .UseDashboard(options => { })
        .AddMemoryGrainStorage("PubSubStore")
        .AddLogStorageBasedLogConsistencyProvider("LogStorage")
        .AddMemoryGrainStorage("MemoryStore")
        .ConfigureServices(services =>
        {
            // Add Smith services
            services.AddSingleton<IGAgentFactory, GAgentFactory>();
            services.AddSingleton<IPluginGAgentManager, PluginGAgentManager>();
            services.AddSingleton<IGAgentManager, GAgentManager>();
            services.AddSingleton<IGAgentDiscoveryService, GAgentDiscoveryService>();
            services.AddSingleton<ISmithDebugService, SmithDebugService>();
        });
});

var host = builder.Build();

Console.WriteLine("[Aevatar Smith Host] Starting Orleans Silo...");

try
{
    await host.StartAsync();
    Console.WriteLine("[Aevatar Smith Host] Orleans Silo is ready.");
    Console.WriteLine("[Aevatar Smith Host] Dashboard available at: http://localhost:8080");
    
    // Keep the host running
    await host.WaitForShutdownAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"[Aevatar Smith Host] Error: {ex}");
    throw;
}
finally
{
    await host.StopAsync();
    Console.WriteLine("[Aevatar Smith Host] Orleans Silo stopped.");
}