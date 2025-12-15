using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Compartido.Aplicacion.Contratos;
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
    [ProducesResponseType(typeof(RespuestaApi<PrecargarCatalogosDto>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> PrecargarCatalogos(
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Iniciando precarga COMPLETA de catálogos");

            _loggerEventGrid.Info("Iniciando precarga COMPLETA de catálogos de Affinity", new Dictionary<string, string>
            {
                { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                { "Endpoint", HttpContext.Request.Path.Value ?? "" }
            });

            var resultado = await _precargarCatalogos.EjecutarAsync(cancellationToken);

            _loggerEventGrid.Info($"Catálogos precargados exitosamente: {resultado.CatalogosActualizados}");

            return Ok(RespuestaApi<PrecargarCatalogosDto>.Exito(
                resultado,
                $"Precarga completada: {resultado.CatalogosActualizados} catálogos actualizados"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al precargar catálogos");
            _loggerEventGrid.Error($"Error en precarga: {ex.Message}", ex);

            return StatusCode(500, RespuestaApi.Error(
                500,
                "Error al precargar catálogos de Affinity",
                ex.Message
            ));
        }
    }

    /// <summary>
    /// Obtener provincias desde caché
    /// </summary>
    [HttpGet("provincias")]
    [ProducesResponseType(typeof(RespuestaApi<List<Provincia>>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    public async Task<IActionResult> ObtenerProvincias(CancellationToken cancellationToken)
    {
        var datos = await _obtenerCatalogo.EjecutarAsync<List<Provincia>>("provincias", cancellationToken);
        
        if (datos == null)
            return NotFound(RespuestaApi.Error(404, "Catálogo no encontrado en caché", "Ejecuta POST /precargar primero"));
        
        return Ok(RespuestaApi<List<Provincia>>.Exito(datos, "Provincias obtenidas desde caché"));
    }

    /// <summary>
    /// Obtener ciudades por provincia desde caché
    /// </summary>
    [HttpGet("ciudades/{provinciaId}")]
    [ProducesResponseType(typeof(RespuestaApi<List<Ciudad>>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    public async Task<IActionResult> ObtenerCiudades(long provinciaId, CancellationToken cancellationToken)
    {
        var datos = await _obtenerCatalogo.EjecutarAsync<List<Ciudad>>($"ciudades:{provinciaId}", cancellationToken);
        
        if (datos == null)
            return NotFound(RespuestaApi.Error(404, $"Ciudades para provincia {provinciaId} no encontradas", "Ejecuta POST /precargar primero"));
        
        return Ok(RespuestaApi<List<Ciudad>>.Exito(datos, $"Ciudades de provincia {provinciaId} obtenidas desde caché"));
    }

    /// <summary>
    /// Obtener géneros desde caché
    /// </summary>
    [HttpGet("generos")]
    [ProducesResponseType(typeof(RespuestaApi<List<Genero>>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    public async Task<IActionResult> ObtenerGeneros(CancellationToken cancellationToken)
    {
        var datos = await _obtenerCatalogo.EjecutarAsync<List<Genero>>("generos", cancellationToken);
        
        if (datos == null)
            return NotFound(RespuestaApi.Error(404, "Catálogo no encontrado en caché", "Ejecuta POST /precargar primero"));
        
        return Ok(RespuestaApi<List<Genero>>.Exito(datos, "Géneros obtenidos desde caché"));
    }

    /// <summary>
    /// Obtener tipos de identificación desde caché
    /// </summary>
    [HttpGet("tipos-identificacion")]
    [ProducesResponseType(typeof(RespuestaApi<List<TipoIdentificacion>>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    public async Task<IActionResult> ObtenerTiposIdentificacion(CancellationToken cancellationToken)
    {
        var datos = await _obtenerCatalogo.EjecutarAsync<List<TipoIdentificacion>>("tiposIdentificacion", cancellationToken);
        
        if (datos == null)
            return NotFound(RespuestaApi.Error(404, "Catálogo no encontrado en caché", "Ejecuta POST /precargar primero"));
        
        return Ok(RespuestaApi<List<TipoIdentificacion>>.Exito(datos, "Tipos de identificación obtenidos desde caché"));
    }

    /// <summary>
    /// Obtener planes por sponsor desde caché
    /// </summary>
    [HttpGet("planes/{sponsorId}")]
    [ProducesResponseType(typeof(RespuestaApi<List<PlanProducto>>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    public async Task<IActionResult> ObtenerPlanes(long sponsorId, CancellationToken cancellationToken)
    {
        var datos = await _obtenerCatalogo.EjecutarAsync<List<PlanProducto>>($"planes:{sponsorId}", cancellationToken);
        
        if (datos == null)
            return NotFound(RespuestaApi.Error(404, $"Planes para sponsor {sponsorId} no encontrados", "Ejecuta POST /precargar primero"));
        
        return Ok(RespuestaApi<List<PlanProducto>>.Exito(datos, $"Planes de sponsor {sponsorId} obtenidos desde caché"));
    }

    /// <summary>
    /// Obtener empresas desde caché
    /// </summary>
    [HttpGet("empresas")]
    [ProducesResponseType(typeof(RespuestaApi<List<Empresa>>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    public async Task<IActionResult> ObtenerEmpresas(CancellationToken cancellationToken)
    {
        var datos = await _obtenerCatalogo.EjecutarAsync<List<Empresa>>("empresas", cancellationToken);
        
        if (datos == null)
            return NotFound(RespuestaApi.Error(404, "Catálogo no encontrado en caché", "Ejecuta POST /precargar primero"));
        
        return Ok(RespuestaApi<List<Empresa>>.Exito(datos, "Empresas obtenidas desde caché"));
    }

    /// <summary>
    /// Obtener zonificación por empresa desde caché
    /// </summary>
    [HttpGet("zonificacion/{empresaId}")]
    [ProducesResponseType(typeof(RespuestaApi<List<Zona>>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    public async Task<IActionResult> ObtenerZonificacion(long empresaId, CancellationToken cancellationToken)
    {
        var datos = await _obtenerCatalogo.EjecutarAsync<List<Zona>>($"zonificacion:{empresaId}", cancellationToken);
        
        if (datos == null)
            return NotFound(RespuestaApi.Error(404, $"Zonificación para empresa {empresaId} no encontrada", "Ejecuta POST /precargar primero"));
        
        return Ok(RespuestaApi<List<Zona>>.Exito(datos, $"Zonificación de empresa {empresaId} obtenida desde caché"));
    }
}


