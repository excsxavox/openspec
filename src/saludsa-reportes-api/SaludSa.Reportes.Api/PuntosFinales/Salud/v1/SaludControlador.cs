using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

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
    private readonly FabricConnectionOptions _fabricOptions;

    public SaludControlador(
        ILogger<SaludControlador> logger,
        FabricConnectionOptions fabricOptions)
    {
        _logger = logger;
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
        
        return this.Ok(new
        {
            Timestamp = DateTime.Now,
            Version = "1.0.0",
            Servicio = "Reportes.Api"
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
