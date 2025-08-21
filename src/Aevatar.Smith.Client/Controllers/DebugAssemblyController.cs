using Microsoft.AspNetCore.Mvc;
using System.Reflection;

namespace Aevatar.Smith.Client.Controllers;

/// <summary>
/// Debug controller for assembly inspection
/// </summary>
[ApiController]
[Route("api/debug")]
public class DebugAssemblyController : ControllerBase
{
    /// <summary>
    /// List all loaded assemblies
    /// </summary>
    [HttpGet("assemblies")]
    public ActionResult GetLoadedAssemblies()
    {
        try
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => new
                {
                    Name = a.GetName().Name,
                    FullName = a.FullName,
                    Location = a.Location,
                    IsGAC = a.GlobalAssemblyCache,
                    IsDynamic = a.IsDynamic
                })
                .OrderBy(a => a.Name)
                .ToList();

            return Ok(assemblies);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get types from a specific assembly
    /// </summary>
    [HttpGet("assemblies/{assemblyName}/types")]
    public ActionResult GetAssemblyTypes(string assemblyName)
    {
        try
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == assemblyName);

            if (assembly == null)
                return NotFound(new { error = $"Assembly {assemblyName} not found" });

            var types = assembly.GetTypes()
                .Select(t => new
                {
                    Name = t.Name,
                    FullName = t.FullName,
                    IsClass = t.IsClass,
                    IsAbstract = t.IsAbstract,
                    IsInterface = t.IsInterface,
                    BaseType = t.BaseType?.Name,
                    Interfaces = t.GetInterfaces().Select(i => i.Name).ToArray(),
                    Attributes = t.GetCustomAttributes().Select(a => a.GetType().Name).ToArray()
                })
                .OrderBy(t => t.Name)
                .ToList();

            return Ok(types);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Check MCP GAgent specifically
    /// </summary>
    [HttpGet("mcp-check")]
    public ActionResult CheckMCPGAgent()
    {
        try
        {
            var result = new
            {
                MCPAssemblies = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(a => a.GetName().Name?.Contains("MCP") == true)
                    .Select(a => new
                    {
                        Name = a.GetName().Name,
                        Location = a.Location,
                        Types = a.GetTypes()
                            .Where(t => t.Name.Contains("MCPGAgent"))
                            .Select(t => new
                            {
                                Name = t.Name,
                                FullName = t.FullName,
                                HasGAgentAttribute = t.GetCustomAttribute<Aevatar.Core.Abstractions.GAgentAttribute>() != null,
                                BaseType = t.BaseType?.Name
                            })
                            .ToArray()
                    })
                    .ToArray()
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}