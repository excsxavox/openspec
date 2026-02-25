using System.Reflection;
using Microsoft.AspNetCore.Mvc;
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
    private const string ValorNoConfigurado = "NO CONFIGURADO";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly FabricConnectionOptions _fabricOptions;

    /// <summary>
    /// Inicializa el controlador de salud del servicio de reportes.
    /// </summary>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="fabricOptions">Opciones de conexión Fabric</param>
    public SaludControlador(
        ILoggerPort loggerEventGrid,
        FabricConnectionOptions fabricOptions)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _fabricOptions = fabricOptions ?? throw new ArgumentNullException(nameof(fabricOptions));
    }

    /// <summary>
    /// Endpoint de salud para verificar que el servicio está funcionando
    /// </summary>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(RespuestaApi<object>), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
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
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = HttpContext.Request.Path.Value ?? "/";

        _loggerEventGrid.Info("Verificación de configuración Fabric", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        var configInfo = new
        {
            Server = _fabricOptions.Server ?? ValorNoConfigurado,
            Database = _fabricOptions.Database ?? ValorNoConfigurado,
            TenantId = _fabricOptions.TenantId ?? ValorNoConfigurado,
            ClientId = _fabricOptions.ClientId ?? ValorNoConfigurado,
            ClientSecret = string.IsNullOrEmpty(_fabricOptions.ClientSecret) ? ValorNoConfigurado : "***CONFIGURADO***",
            UseManagedIdentity = _fabricOptions.UseManagedIdentity,
            CommandTimeout = _fabricOptions.CommandTimeout,
            Encrypt = _fabricOptions.Encrypt,
            TrustServerCertificate = _fabricOptions.TrustServerCertificate,
            ConnectionString = _fabricOptions.BuildConnectionString()
        };

        return this.Ok(configInfo, "Configuración de Fabric obtenida correctamente");
    }
}
