using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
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
    private readonly IServicioCache _cache;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IServicioAffinityCliente _affinityCliente;
    private readonly Dictionary<string, CatalogoConfig> _catalogosConfig;

    public CatalogoControlador(
        IServicioCache cache,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid,
        IServicioAffinityCliente affinityCliente,
        IOptions<AffinityEndpointsOptions> catalogosOptions)
    {
        _cache = cache;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _affinityCliente = affinityCliente;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
    }

    /// <summary>
    /// Obtener cualquier catálogo desde caché de forma 100% dinámica.
    /// Retorna el JSON raw de Affinity sin deserializar a clases específicas,
    /// garantizando que NUNCA se pierdan campos por mapeos incorrectos.
    /// </summary>
    /// <param name="tipoCatalogo">Nombre del catálogo (debe existir en appsettings.json)</param>
    /// <remarks>
    /// ⚡ Sistema 100% dinámico - Los parámetros varían según el catálogo
    /// 
    /// Los query parameters se capturan automáticamente y se transforman según la configuración.
    /// No hay parámetros fijos - cada catálogo acepta los que necesite.
    /// 
    /// 📋 Ejemplos por tipo de catálogo:
    /// 
    /// Sin parámetros:
    ///   • GET /catalogo/provincias
    ///   • GET /catalogo/generos
    ///   • GET /catalogo/empresas
    /// 
    /// Con 1 parámetro (usar 'id' genérico, se transforma automáticamente):
    ///   • GET /catalogo/ciudades?id=3
    ///     (internamente se envía como: /catalogues/city?id=3)
    ///   
    ///   • GET /catalogo/planes?id=9
    ///     (internamente se envía como: /planProduct/all?sponsor_id=9)
    ///   
    ///   • GET /catalogo/zonificacion?id=9
    ///     (internamente se envía como: /companies/zoning?id_company=9)
    /// 
    /// Con múltiples parámetros (on-demand o precargados):
    ///   • GET /catalogo/ventas?SponsorId=9&StartDate=2025-01-01&EndDate=2025-12-31
    ///   • GET /catalogo/girosNegocio?industry_code=F421011
    /// 
    /// 💡 Tip: Usa el parámetro genérico 'id' para mayor simplicidad. El sistema lo transforma
    /// automáticamente al nombre que Affinity espera según el catálogo.
    /// 
    /// 📖 Para detalles de cada catálogo, consulta: docs/ejemplos-consultas-catalogos.md
    /// 
    /// ⚠️ Nota: Swagger no puede mostrar dinámicamente los parámetros específicos de cada catálogo
    /// porque son completamente configurables vía appsettings.json
    /// 
    /// Códigos de error:
    /// - CATALOGO_NO_CONFIGURADO: El catálogo solicitado no existe en appsettings.json
    /// - CATALOGO_NO_ENCONTRADO: El catálogo no está en caché ni disponible en Affinity
    /// - ERROR_DESERIALIZACION: Error al procesar datos desde Redis
    /// - ERROR_AFFINITY: Error al consultar Affinity API
    /// - ERROR_INTERNO: Error inesperado del servidor
    /// </remarks>
    [HttpGet("catalogo/{tipoCatalogo}")]
    [ProducesResponseType(typeof(RespuestaApi<object>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerCatalogo(
        [FromRoute] string tipoCatalogo,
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

            // Capturar todos los query parameters del request
            var parametrosOriginales = HttpContext.Request.Query
                .ToDictionary(p => p.Key, p => p.Value.ToString());

            // Transformar parámetros según configuración (soporta 1 o múltiples parámetros)
            var parametrosParaAffinity = TransformarParametros(parametrosOriginales, config);

            // Construir clave de Redis con parámetros ORIGINALES (para consistencia con precarga)
            string claveRedis;
            if (parametrosParaAffinity.Any())
            {
                var paramsOrdenados = string.Join("&", 
                    parametrosParaAffinity.OrderBy(p => p.Key)
                             .Select(p => $"{p.Key}={p.Value}"));
                claveRedis = $"affinity:catalogos:{tipoCatalogo}:{paramsOrdenados}";
            }
            else
            {
                claveRedis = $"affinity:catalogos:{tipoCatalogo}";
            }

            var paramsInfo = parametrosParaAffinity.Any() 
                ? $" ({string.Join(", ", parametrosParaAffinity.Select(p => $"{p.Key}={p.Value}"))})" 
                : "";

            _loggerEventGrid.Info($"Consultando catálogo: {tipoCatalogo}{paramsInfo}", new Dictionary<string, string>
            {
                { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                { "TipoCatalogo", tipoCatalogo }
            });

            // Intentar obtener desde Redis
            var jsonRaw = await _cache.ObtenerRawAsync(claveRedis, cancellationToken);

            // Si no está en cache, obtener desde Affinity
            if (string.IsNullOrEmpty(jsonRaw))
            {
                _loggerEventGrid.Info($"Catálogo {tipoCatalogo} no en caché, obteniendo desde Affinity{paramsInfo}");

                try
                {
                    // Obtener desde Affinity con los parámetros TRANSFORMADOS
                    jsonRaw = await _affinityCliente.ObtenerCatalogoAsync(
                        tipoCatalogo, 
                        parametrosParaAffinity.Any() ? parametrosParaAffinity : null, 
                        cancellationToken);

                    // Guardar en cache con TTL apropiado
                    var ttl = parametrosParaAffinity.Any() 
                        ? TimeSpan.FromMinutes(30)  // TTL corto para consultas con parámetros
                        : TimeSpan.FromHours(24);   // TTL largo para catálogos simples

                    await _cache.GuardarAsync(claveRedis, jsonRaw, ttl, cancellationToken);

                    _loggerEventGrid.Info($"Catálogo {tipoCatalogo} obtenido y cacheado{paramsInfo}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al obtener catálogo desde Affinity: {TipoCatalogo}", tipoCatalogo);
                    
                    var respuesta = new RespuestaError(
                        mensaje: $"Error al obtener catálogo '{tipoCatalogo}' desde Affinity",
                        codigoError: "ERROR_AFFINITY"
                    );
                    respuesta.Errores.Add(new ErrorDetalle(
                        mensaje: ex.Message,
                        codigo: "ERROR_EXTERNO"
                    ));
                    return StatusCode(500, respuesta);
                }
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

            var mensajeExito = parametrosParaAffinity.Any()
                ? $"{tipoCatalogo}{paramsInfo} obtenidos exitosamente"
                : $"{tipoCatalogo} obtenidos exitosamente";

            _loggerEventGrid.Info($"Catálogo {tipoCatalogo} obtenido exitosamente{paramsInfo}");

            return Ok(RespuestaApi<object>.Exito(datos, mensajeExito));
        }
        catch (Exception ex)
        {
            var parametros = HttpContext.Request.Query
                .ToDictionary(p => p.Key, p => p.Value.ToString());
            
            var paramsInfo = parametros.Any() 
                ? $" ({string.Join(", ", parametros.Select(p => $"{p.Key}={p.Value}"))})" 
                : "";

            _logger.LogError(ex, "Error al obtener catálogo: {TipoCatalogo}{Parametros}",
                tipoCatalogo, paramsInfo);

            _loggerEventGrid.Error($"Error al obtener catálogo {tipoCatalogo}: {ex.Message}", ex, new Dictionary<string, string>
            {
                { "TipoCatalogo", tipoCatalogo }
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

    /// <summary>
    /// Transforma los parámetros del request según la configuración del catálogo
    /// Soporta transformación para catálogos con 1 parámetro (legacy) o múltiples parámetros (nuevo)
    /// </summary>
    private Dictionary<string, string> TransformarParametros(
        Dictionary<string, string> parametrosOriginales, 
        CatalogoConfig config)
    {
        var parametrosParaAffinity = new Dictionary<string, string>();

        if (!parametrosOriginales.Any())
        {
            return parametrosParaAffinity; // Sin parámetros
        }

        // CASO 1: Catálogo con múltiples parámetros configurados
        if (config.Parametros != null && config.Parametros.Any())
        {
            // Buscar en Parametros si algún parámetro original necesita transformación
            foreach (var param in parametrosOriginales)
            {
                // Buscar si existe configuración para este parámetro
                var parametroConfig = config.Parametros
                    .FirstOrDefault(p => p.EnviarComo == param.Key);

                if (parametroConfig != null)
                {
                    // Ya está en el formato correcto
                    parametrosParaAffinity[param.Key] = param.Value;
                }
                else
                {
                    // Verificar si es un parámetro genérico que necesita transformarse
                    // Por ejemplo, si el frontend envía "param1=X" y debe ser "client_type_id=X"
                    var indiceParametro = int.TryParse(param.Key.Replace("param", ""), out var idx) ? idx - 1 : -1;
                    
                    if (indiceParametro >= 0 && indiceParametro < config.Parametros.Count)
                    {
                        var paramConfig = config.Parametros[indiceParametro];
                        parametrosParaAffinity[paramConfig.EnviarComo] = param.Value;
                    }
                    else
                    {
                        // Parámetro sin configuración, pasar tal cual
                        parametrosParaAffinity[param.Key] = param.Value;
                    }
                }
            }

            return parametrosParaAffinity;
        }

        // CASO 2: Catálogo con 1 parámetro (legacy - backward compatibility)
        foreach (var param in parametrosOriginales)
        {
            // Si el parámetro es 'id' y hay configuración EnviarComo, transformarlo
            if (param.Key == "id" && !string.IsNullOrEmpty(config.EnviarComo))
            {
                parametrosParaAffinity[config.EnviarComo] = param.Value;
            }
            else
            {
                // Parámetro ya está en formato correcto o no necesita transformación
                parametrosParaAffinity[param.Key] = param.Value;
            }
        }

        return parametrosParaAffinity;
    }
}


