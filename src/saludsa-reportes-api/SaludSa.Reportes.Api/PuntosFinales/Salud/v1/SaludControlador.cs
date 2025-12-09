using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Reportes
/// </summary>
[ApiController]
[Route("api/reportes/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly FabricConnectionOptions _fabricOptions;

    public SaludControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        FabricConnectionOptions fabricOptions)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
        _fabricOptions = fabricOptions;
    }

    /// <summary>
    /// Endpoint de salud para verificar que el servicio está funcionando
    /// </summary>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(RespuestaApi<object>), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Verificando salud del servicio de reportes");

        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = HttpContext.Request.Path.Value ?? "/";

        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        return this.Ok(new
        {
            Timestamp = DateTime.Now,
            Version = "1.0.0",
            Servicio = servicioNombre
        }, "API de Reportes SaludSa funcionando correctamente");
    }

    /// <summary>
    /// Endpoint de diagnóstico para verificar la configuración de Fabric
    /// </summary>
    [HttpGet("salud/configuracion-fabric")]
    [ProducesResponseType(typeof(RespuestaApi<object>), StatusCodes.Status200OK)]
    public IActionResult VerificarConfiguracionFabric()
    {
        _logger.LogInformation("Verificando configuración de Fabric");

        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = HttpContext.Request.Path.Value ?? "/";

        _loggerEventGrid.Info("Verificación de configuración Fabric", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        var configInfo = new
        {
            Server = _fabricOptions.Server ?? "NO CONFIGURADO",
            Database = _fabricOptions.Database ?? "NO CONFIGURADO",
            TenantId = _fabricOptions.TenantId ?? "NO CONFIGURADO",
            ClientId = _fabricOptions.ClientId ?? "NO CONFIGURADO",
            ClientSecret = string.IsNullOrEmpty(_fabricOptions.ClientSecret) ? "NO CONFIGURADO" : "***CONFIGURADO***",
            UseManagedIdentity = _fabricOptions.UseManagedIdentity,
            CommandTimeout = _fabricOptions.CommandTimeout,
            Encrypt = _fabricOptions.Encrypt,
            TrustServerCertificate = _fabricOptions.TrustServerCertificate,
            ConnectionString = _fabricOptions.BuildConnectionString()
        };

        return this.Ok(configInfo, "Configuración de Fabric obtenida correctamente");
    }
}
