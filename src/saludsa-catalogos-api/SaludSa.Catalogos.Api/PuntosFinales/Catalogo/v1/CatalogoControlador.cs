using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Compartido.Logging.Abstractions;
using System.Reflection;

namespace SaludSa.Catalogos.Api.PuntosFinales.Catalogo.v1;

/// <summary>
/// Controlador para gestión de catálogos de Affinity
/// </summary>
[ApiController]
[Route("api/catalogos/v1")]
[Produces("application/json")]
public class CatalogoControlador : ControllerBase
{
    private readonly PrecargarCatalogosCasoDeUso _precargarCatalogos;
    private readonly ObtenerCatalogoCasoDeUso _obtenerCatalogo;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogoControlador(
        PrecargarCatalogosCasoDeUso precargarCatalogos,
        ObtenerCatalogoCasoDeUso obtenerCatalogo,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _precargarCatalogos = precargarCatalogos;
        _obtenerCatalogo = obtenerCatalogo;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Precargar TODOS los catálogos de Affinity en Redis de forma automática.
    /// Precarga planes para todos los sponsors activos y zonificación para todas las empresas activas.
    /// </summary>
    [HttpPost("precargar")]
    [ProducesResponseType(typeof(PrecargarCatalogosRespuesta), 200)]
    public async Task<IActionResult> PrecargarCatalogos(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando precarga COMPLETA de catálogos");

        _loggerEventGrid.Info("Iniciando precarga COMPLETA de catálogos de Affinity", new Dictionary<string, string>
        {
            { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
            { "Endpoint", HttpContext.Request.Path.Value ?? "" }
        });

        var resultado = await _precargarCatalogos.EjecutarAsync(cancellationToken);

        if (resultado.Exitoso)
        {
            _loggerEventGrid.Info($"Catálogos precargados exitosamente: {resultado.CatalogosActualizados}");
            return Ok(resultado);
        }
        else
        {
            _loggerEventGrid.Warning($"Precarga con errores: {resultado.Errores.Count}");
            return Ok(resultado); // Devolver 200 con detalles de errores
        }
    }

    /// <summary>
    /// Obtener provincias desde caché
    /// </summary>
    [HttpGet("provincias")]
    [ProducesResponseType(typeof(ObtenerCatalogoRespuesta<List<Provincia>>), 200)]
    public async Task<IActionResult> ObtenerProvincias(CancellationToken cancellationToken)
    {
        var resultado = await _obtenerCatalogo.EjecutarAsync<List<Provincia>>("provincias", cancellationToken);
        return resultado.Encontrado ? Ok(resultado) : NotFound(new { mensaje = "Catálogo no encontrado en caché" });
    }

    /// <summary>
    /// Obtener ciudades por provincia desde caché
    /// </summary>
    [HttpGet("ciudades/{provinciaId}")]
    [ProducesResponseType(typeof(ObtenerCatalogoRespuesta<List<Ciudad>>), 200)]
    public async Task<IActionResult> ObtenerCiudades(long provinciaId, CancellationToken cancellationToken)
    {
        var resultado = await _obtenerCatalogo.EjecutarAsync<List<Ciudad>>($"ciudades:{provinciaId}", cancellationToken);
        return resultado.Encontrado ? Ok(resultado) : NotFound(new { mensaje = "Catálogo no encontrado en caché" });
    }

    /// <summary>
    /// Obtener géneros desde caché
    /// </summary>
    [HttpGet("generos")]
    [ProducesResponseType(typeof(ObtenerCatalogoRespuesta<List<Genero>>), 200)]
    public async Task<IActionResult> ObtenerGeneros(CancellationToken cancellationToken)
    {
        var resultado = await _obtenerCatalogo.EjecutarAsync<List<Genero>>("generos", cancellationToken);
        return resultado.Encontrado ? Ok(resultado) : NotFound(new { mensaje = "Catálogo no encontrado en caché" });
    }

    /// <summary>
    /// Obtener tipos de identificación desde caché
    /// </summary>
    [HttpGet("tipos-identificacion")]
    [ProducesResponseType(typeof(ObtenerCatalogoRespuesta<List<TipoIdentificacion>>), 200)]
    public async Task<IActionResult> ObtenerTiposIdentificacion(CancellationToken cancellationToken)
    {
        var resultado = await _obtenerCatalogo.EjecutarAsync<List<TipoIdentificacion>>("tiposIdentificacion", cancellationToken);
        return resultado.Encontrado ? Ok(resultado) : NotFound(new { mensaje = "Catálogo no encontrado en caché" });
    }

    /// <summary>
    /// Obtener planes por sponsor desde caché
    /// </summary>
    [HttpGet("planes/{sponsorId}")]
    [ProducesResponseType(typeof(ObtenerCatalogoRespuesta<List<PlanProducto>>), 200)]
    public async Task<IActionResult> ObtenerPlanes(long sponsorId, CancellationToken cancellationToken)
    {
        var resultado = await _obtenerCatalogo.EjecutarAsync<List<PlanProducto>>($"planes:{sponsorId}", cancellationToken);
        return resultado.Encontrado ? Ok(resultado) : NotFound(new { mensaje = "Catálogo no encontrado en caché" });
    }

    /// <summary>
    /// Obtener empresas desde caché
    /// </summary>
    [HttpGet("empresas")]
    [ProducesResponseType(typeof(ObtenerCatalogoRespuesta<List<Empresa>>), 200)]
    public async Task<IActionResult> ObtenerEmpresas(CancellationToken cancellationToken)
    {
        var resultado = await _obtenerCatalogo.EjecutarAsync<List<Empresa>>("empresas", cancellationToken);
        return resultado.Encontrado ? Ok(resultado) : NotFound(new { mensaje = "Catálogo no encontrado en caché" });
    }

    /// <summary>
    /// Obtener zonificación por empresa desde caché
    /// </summary>
    [HttpGet("zonificacion/{empresaId}")]
    [ProducesResponseType(typeof(ObtenerCatalogoRespuesta<List<Zona>>), 200)]
    public async Task<IActionResult> ObtenerZonificacion(long empresaId, CancellationToken cancellationToken)
    {
        var resultado = await _obtenerCatalogo.EjecutarAsync<List<Zona>>($"zonificacion:{empresaId}", cancellationToken);
        return resultado.Encontrado ? Ok(resultado) : NotFound(new { mensaje = "Catálogo no encontrado en caché" });
    }
}


