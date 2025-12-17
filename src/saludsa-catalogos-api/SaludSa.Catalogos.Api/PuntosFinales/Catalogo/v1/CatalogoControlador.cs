using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

namespace SaludSa.Catalogos.Api.PuntosFinales.Catalogo.v1;

/// <summary>
/// Controlador para gestión de catálogos de Affinity.
/// La precarga se ejecuta automaticamente al iniciar la API y cada 24 horas.
/// Sistema 100% dinámico: retorna JSON raw sin pérdida de datos por mapeos incorrectos.
/// </summary>
[ApiController]
[Route("api/catalogos/v1")]
[Produces("application/json")]
public class CatalogoControlador : ControllerBase
{
    private readonly ICachePort _cache;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;

    public CatalogoControlador(
        ICachePort cache,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid,
        IOptions<AffinityEndpointsOptions> catalogosOptions)
    {
        _cache = cache;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
    }

    /// <summary>
    /// Obtener cualquier catálogo desde caché de forma 100% dinámica.
    /// Retorna el JSON raw de Affinity sin deserializar a clases específicas,
    /// garantizando que NUNCA se pierdan campos por mapeos incorrectos.
    /// </summary>
    /// <param name="tipoCatalogo">Nombre del catálogo (debe existir en appsettings.json)</param>
    /// <param name="id">ID opcional, requerido solo para catálogos con RequiereId=true</param>
    /// <remarks>
    /// Códigos de error:
    /// - CATALOGO_NO_CONFIGURADO: El catálogo solicitado no existe en appsettings.json
    /// - PARAMETRO_REQUERIDO: El catálogo requiere un ID pero no se proporcionó
    /// - CATALOGO_NO_ENCONTRADO: El catálogo no está en caché (precarga pendiente)
    /// - ERROR_DESERIALIZACION: Error al procesar datos desde Redis
    /// - ERROR_INTERNO: Error inesperado del servidor
    /// </remarks>
    [HttpGet("catalogo/{tipoCatalogo}")]
    [ProducesResponseType(typeof(RespuestaApi<object>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerCatalogo(
        [FromRoute] string tipoCatalogo,
        [FromQuery] long? id = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar que el catálogo esté configurado en appsettings.json
            if (!_catalogosConfig.ContainsKey(tipoCatalogo))
            {
                _loggerEventGrid.Warning($"Intento de acceso a catálogo no configurado: {tipoCatalogo}", new Dictionary<string, string>
                {
                    { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                    { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                    { "TipoCatalogo", tipoCatalogo }
                });

                var respuesta = new RespuestaError(
                    mensaje: $"Tipo de catálogo no válido: {tipoCatalogo}",
                    codigoError: "CATALOGO_NO_CONFIGURADO"
                );
                respuesta.Errores.Add(new ErrorDetalle(
                    mensaje: $"Los catálogos configurados son: {string.Join(", ", _catalogosConfig.Keys)}",
                    campo: "tipoCatalogo",
                    codigo: "VALOR_INVALIDO"
                ));
                return BadRequest(respuesta);
            }

            var config = _catalogosConfig[tipoCatalogo];

            // Validar si el catálogo requiere ID
            if (config.RequiereId && !id.HasValue)
            {
                _loggerEventGrid.Warning($"Catálogo {tipoCatalogo} requiere ID pero no se proporcionó", new Dictionary<string, string>
                {
                    { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                    { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                    { "TipoCatalogo", tipoCatalogo }
                });

                var respuesta = new RespuestaError(
                    mensaje: $"El catálogo '{tipoCatalogo}' requiere un parámetro ID",
                    codigoError: "PARAMETRO_REQUERIDO"
                );
                respuesta.Errores.Add(new ErrorDetalle(
                    mensaje: $"Uso correcto: GET /api/catalogos/v1/catalogo/{tipoCatalogo}?id={{valor}}",
                    campo: "id",
                    codigo: "PARAMETRO_FALTANTE"
                ));
                return BadRequest(respuesta);
            }

            // Construir clave de Redis
            string claveRedis = config.RequiereId && id.HasValue
                ? $"affinity:catalogos:{tipoCatalogo}:{id.Value}"
                : $"affinity:catalogos:{tipoCatalogo}";

            _logger.LogInformation("Obteniendo catálogo dinámico: {TipoCatalogo}, ID: {Id}, Clave: {Clave}",
                tipoCatalogo, id, claveRedis);

            _loggerEventGrid.Info($"Consultando catálogo: {tipoCatalogo}" + (id.HasValue ? $" (ID: {id})" : ""), new Dictionary<string, string>
            {
                { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                { "TipoCatalogo", tipoCatalogo },
                { "ID", id?.ToString() ?? "N/A" }
            });

            // Obtener JSON raw desde Redis (sin deserialización)
            var jsonRaw = await _cache.ObtenerRawAsync(claveRedis, cancellationToken);

            if (string.IsNullOrEmpty(jsonRaw))
            {
                var mensaje = id.HasValue
                    ? $"Catálogo '{tipoCatalogo}' con ID {id} no encontrado en caché"
                    : $"Catálogo '{tipoCatalogo}' no encontrado en caché";

                _loggerEventGrid.Warning($"Catálogo no encontrado en caché: {tipoCatalogo}" + (id.HasValue ? $" (ID: {id})" : ""), new Dictionary<string, string>
                {
                    { "TipoCatalogo", tipoCatalogo },
                    { "ID", id?.ToString() ?? "N/A" }
                });

                var respuesta = new RespuestaError(
                    mensaje: mensaje,
                    codigoError: "CATALOGO_NO_ENCONTRADO"
                );
                respuesta.Errores.Add(new ErrorDetalle(
                    mensaje: "El catálogo no ha sido precargado. Espera a que la precarga automática termine o reinicia la API",
                    codigo: "CACHE_VACIO"
                ));
                return NotFound(respuesta);
            }

            // Parsear JSON y convertir floats a ints (1.0 → 1)
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(jsonRaw);
            
            // Convertir floats a ints antes de retornar
            var opciones = new JsonSerializerOptions 
            { 
                Converters = { new SaludSa.Catalogos.Infraestructura.Adaptadores.JsonFloatToIntConverter() }
            };
            var jsonLimpio = JsonSerializer.Serialize(jsonElement, opciones);
            var datos = JsonSerializer.Deserialize<object>(jsonLimpio);

            if (datos == null)
            {
                var respuesta = new RespuestaError(
                    mensaje: "Error al procesar datos desde caché",
                    codigoError: "ERROR_DESERIALIZACION"
                );
                return StatusCode(500, respuesta);
            }

            var mensajeExito = id.HasValue
                ? $"{tipoCatalogo} con ID {id} obtenidos desde caché"
                : $"{tipoCatalogo} obtenidos desde caché";

            _loggerEventGrid.Info($"Catálogo {tipoCatalogo} obtenido exitosamente" + (id.HasValue ? $" (ID: {id})" : ""));

            return Ok(RespuestaApi<object>.Exito(datos, mensajeExito));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo dinámico: {TipoCatalogo}, ID: {Id}",
                tipoCatalogo, id);

            _loggerEventGrid.Error($"Error al obtener catálogo {tipoCatalogo}: {ex.Message}", ex, new Dictionary<string, string>
            {
                { "TipoCatalogo", tipoCatalogo },
                { "ID", id?.ToString() ?? "N/A" }
            });

            var respuesta = new RespuestaError(
                mensaje: "Error interno al obtener catálogo",
                codigoError: "ERROR_INTERNO"
            );
            respuesta.IdTraza = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;
            respuesta.Errores.Add(new ErrorDetalle(
                mensaje: ex.Message,
                codigo: "EXCEPCION"
            ));
            return StatusCode(500, respuesta);
        }
    }
}


