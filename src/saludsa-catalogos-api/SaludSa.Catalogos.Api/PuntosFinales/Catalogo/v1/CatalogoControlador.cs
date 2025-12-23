using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Configuracion;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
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
    private readonly ObtenerGruposProductoCasoDeUso _obtenerGruposProductoCasoDeUso;

    public CatalogoControlador(
        IServicioCache cache,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid,
        IServicioAffinityCliente affinityCliente,
        IOptions<AffinityEndpointsOptions> catalogosOptions,
        ObtenerGruposProductoCasoDeUso obtenerGruposProductoCasoDeUso)
    {
        _cache = cache;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _affinityCliente = affinityCliente;
        _catalogosConfig = catalogosOptions.Value.Catalogos;
        _obtenerGruposProductoCasoDeUso = obtenerGruposProductoCasoDeUso;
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

    /// <summary>
    /// Obtiene los grupos de productos disponibles según sponsor y tipo de documento del cliente
    /// </summary>
    /// <param name="request">Datos del sponsor y tipo de documento</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de grupos de productos filtrados y ordenados</returns>
    /// <remarks>
    /// Este endpoint permite obtener los grupos de productos configurados para un sponsor específico,
    /// aplicando filtros según el tipo de cliente (persona natural o jurídica).
    /// 
    /// **Origen de datos:**
    /// - Los datos se obtienen de Affinity API `/planProduct/all?sponsor_id=X`
    /// - Están precargados en Redis al iniciar la API
    /// - Se procesan y agrupan los planes por `product_group_id`
    /// 
    /// **Validaciones:**
    /// - El sponsor debe existir y estar activo en el sistema
    /// - El sponsor debe ser de tipo 4 (Sponsor/Empresa activa)
    /// - El tipo de documento debe ser válido (ID > 0)
    /// 
    /// **Tipo de Documento:**
    /// - Se envía el ID numérico del catálogo tiposIdentificacion
    /// - Ejemplos: 1 = Cédula, 2 = Pasaporte, 3 = RUC
    /// - El sistema determina automáticamente si es persona Natural o Jurídica
    /// - Consultar catálogo: GET /api/catalogos/v1/catalogo/tiposIdentificacion
    /// 
    /// **Lógica de determinación de tipo de cliente:**
    /// 1. Busca el tipo de documento por ID en el catálogo tiposIdentificacion
    /// 2. Determina el tipo según campos: client_type, code o name
    /// 3. Si no se encuentra, asume NATURAL por defecto
    /// 
    /// **Filtros aplicados:**
    /// - Solo planes con `is_available_for_form = true`
    /// - Filtro por tipo de cliente:
    ///   - NATURAL: planes con `plan_product_type_code = "P"` (PERSONA)
    ///   - JURIDICO: planes con `plan_product_type_code = "B"` (BIENES)
    /// - Agrupación por `product_group_id`
    /// - Ordenamiento por ID de grupo (menor a mayor)
    /// 
    /// **Estructura de respuesta:**
    /// - `id`: ID del grupo de producto (`product_group_id` de Affinity)
    /// - `codigo`: Código de producto (si existe)
    /// - `nombre`: Nombre del grupo (`product_group_name` de Affinity)
    /// - `descripcion`: Siempre null (no viene en Affinity)
    /// - `orden`: ID del grupo (usado como orden por defecto)
    /// - `activo`: Siempre true (solo se incluyen grupos con planes disponibles)
    /// - `tipoCliente`: "NATURAL" o "JURIDICO" según el plan
    /// - `cantidadProductos`: Número de planes en el grupo
    /// - `metadata`: Información adicional como tipo de producto, digitalización requerida
    /// 
    /// **Códigos de error:**
    /// - SPONSOR_NO_ENCONTRADO: El sponsor no existe en el sistema
    /// - SPONSOR_INACTIVO: El sponsor no está activo
    /// - SPONSOR_INVALIDO: La empresa no es un sponsor válido (classification_id != 4)
    /// - TIPO_DOCUMENTO_NO_ENCONTRADO: El tipo de documento no existe en el catálogo
    /// - CATALOGO_NO_DISPONIBLE: El catálogo de tipos de identificación no está disponible
    /// - PLANES_NO_DISPONIBLES: No se encontraron planes para el sponsor
    /// - VALIDACION_FALLIDA: Error en validación de parámetros de entrada
    /// - ERROR_INTERNO: Error inesperado del servidor
    /// 
    /// **Ejemplo de request:**
    /// ```json
    /// {
    ///   "sponsorId": 9,
    ///   "tipoDocumentoId": 1
    /// }
    /// ```
    /// 
    /// **Ejemplo de response exitosa:**
    /// ```json
    /// {
    ///   "exitoso": true,
    ///   "mensaje": "Grupos de productos obtenidos exitosamente",
    ///   "data": {
    ///     "sponsorId": 9,
    ///     "nombreSponsor": "GRUPO NEXSA",
    ///     "tipoCliente": "NATURAL",
    ///     "grupos": [
    ///       {
    ///         "id": 3,
    ///         "codigo": "INT0001",
    ///         "nombre": "Familia Protegida",
    ///         "descripcion": null,
    ///         "orden": 3,
    ///         "activo": true,
    ///         "tipoCliente": "NATURAL",
    ///         "cantidadProductos": 2,
    ///         "metadata": {
    ///           "tipoProducto": "PERSONA",
    ///           "requiereDigitalizacion": true
    ///         }
    ///       },
    ///       {
    ///         "id": 39,
    ///         "codigo": "FPEMP",
    ///         "nombre": "FAMILIA PROTEGIDA NOMINA",
    ///         "descripcion": null,
    ///         "orden": 39,
    ///         "activo": true,
    ///         "tipoCliente": "NATURAL",
    ///         "cantidadProductos": 1,
    ///         "metadata": {
    ///           "tipoProducto": "PERSONA",
    ///           "requiereDigitalizacion": false
    ///         }
    ///       }
    ///     ],
    ///     "totalGrupos": 2
    ///   },
    ///   "fecha": "2025-12-23T15:30:00Z"
    /// }
    /// ```
    /// </remarks>
    [HttpPost("catalogo/grupos-producto")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerGruposProductoResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerGruposProducto(
        [FromBody] ObtenerGruposProductoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar modelo
            if (!ModelState.IsValid)
            {
                var errores = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                _loggerEventGrid.Warning(
                    $"Validación fallida al obtener grupos de producto. Errores: {string.Join(", ", errores)}",
                    new Dictionary<string, string>
                    {
                        { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                        { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                        { "SponsorId", request.SponsorId.ToString() }
                    });

                var respuestaValidacion = new RespuestaError(
                    mensaje: "Error de validación en los datos de entrada",
                    codigoError: "VALIDACION_FALLIDA"
                );

                foreach (var error in errores)
                {
                    respuestaValidacion.Errores.Add(new ErrorDetalle(
                        mensaje: error,
                        codigo: "CAMPO_INVALIDO"
                    ));
                }

                return BadRequest(respuestaValidacion);
            }

            _loggerEventGrid.Info(
                $"Obteniendo grupos de producto para Sponsor {request.SponsorId}, TipoDocId: {request.TipoDocumentoId}",
                new Dictionary<string, string>
                {
                    { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                    { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                    { "SponsorId", request.SponsorId.ToString() },
                    { "TipoDocumentoId", request.TipoDocumentoId.ToString() }
                });

            // Ejecutar caso de uso
            var resultado = await _obtenerGruposProductoCasoDeUso.EjecutarAsync(request, cancellationToken);

            // Manejar resultado
            if (!resultado.Exitoso)
            {
                var codigoError = DeterminarCodigoError(resultado.MensajeError);
                var statusCode = DeterminarStatusCode(codigoError);

                _loggerEventGrid.Warning(
                    $"Error al obtener grupos de producto: {resultado.MensajeError}",
                    new Dictionary<string, string>
                    {
                        { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                        { "SponsorId", request.SponsorId.ToString() },
                        { "CodigoError", codigoError }
                    });

                var respuestaError = new RespuestaError(
                    mensaje: resultado.MensajeError ?? "Error al procesar la solicitud",
                    codigoError: codigoError
                );

                if (resultado.Errores != null && resultado.Errores.Any())
                {
                    foreach (var error in resultado.Errores)
                    {
                        respuestaError.Errores.Add(new ErrorDetalle(
                            mensaje: error,
                            codigo: "ERROR_NEGOCIO"
                        ));
                    }
                }

                return StatusCode(statusCode, respuestaError);
            }

            _loggerEventGrid.Info(
                $"Grupos de producto obtenidos exitosamente para Sponsor {request.SponsorId}. Total: {resultado.Data?.TotalGrupos ?? 0}",
                new Dictionary<string, string>
                {
                    { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                    { "SponsorId", request.SponsorId.ToString() },
                    { "TotalGrupos", resultado.Data?.TotalGrupos.ToString() ?? "0" }
                });

            return Ok(RespuestaApi<ObtenerGruposProductoResponse>.Exito(
                resultado.Data!,
                "Grupos de productos obtenidos exitosamente"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error inesperado al obtener grupos de producto para Sponsor {SponsorId}",
                request.SponsorId);

            _loggerEventGrid.Error(
                $"Error interno al obtener grupos de producto: {ex.Message}",
                ex,
                new Dictionary<string, string>
                {
                    { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                    { "SponsorId", request.SponsorId.ToString() }
                });

            var respuestaError = new RespuestaError(
                mensaje: "Error interno al procesar la solicitud",
                codigoError: "ERROR_INTERNO"
            );
            respuestaError.IdTraza = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;
            respuestaError.Errores.Add(new ErrorDetalle(
                mensaje: ex.Message,
                codigo: "EXCEPCION"
            ));

            return StatusCode(500, respuestaError);
        }
    }

    /// <summary>
    /// Determina el código de error apropiado según el mensaje
    /// </summary>
    private string DeterminarCodigoError(string? mensajeError)
    {
        if (string.IsNullOrWhiteSpace(mensajeError))
        {
            return "ERROR_DESCONOCIDO";
        }

        var mensaje = mensajeError.ToLowerInvariant();

        if (mensaje.Contains("tipo de documento") && (mensaje.Contains("no existe") || mensaje.Contains("not found")))
        {
            return "TIPO_DOCUMENTO_NO_ENCONTRADO";
        }

        if (mensaje.Contains("catálogo") && mensaje.Contains("no está disponible"))
        {
            return "CATALOGO_NO_DISPONIBLE";
        }

        if (mensaje.Contains("sponsor") && (mensaje.Contains("no existe") || mensaje.Contains("not found")))
        {
            return "SPONSOR_NO_ENCONTRADO";
        }

        if (mensaje.Contains("no está activo") || mensaje.Contains("inactivo"))
        {
            return "SPONSOR_INACTIVO";
        }

        if (mensaje.Contains("no es un sponsor") || mensaje.Contains("no es válido"))
        {
            return "SPONSOR_INVALIDO";
        }

        if (mensaje.Contains("no se encontraron planes") || mensaje.Contains("planes no disponibles"))
        {
            return "PLANES_NO_DISPONIBLES";
        }

        if (mensaje.Contains("temporalmente no disponible") || mensaje.Contains("temporarily unavailable"))
        {
            return "SERVICIO_NO_DISPONIBLE";
        }

        return "ERROR_NEGOCIO";
    }

    /// <summary>
    /// Determina el status code HTTP apropiado según el código de error
    /// </summary>
    private int DeterminarStatusCode(string codigoError)
    {
        return codigoError switch
        {
            "SPONSOR_NO_ENCONTRADO" => 404,
            "TIPO_DOCUMENTO_NO_ENCONTRADO" => 404,
            "PLANES_NO_DISPONIBLES" => 404,
            "SPONSOR_INACTIVO" => 400,
            "SPONSOR_INVALIDO" => 400,
            "VALIDACION_FALLIDA" => 400,
            "CATALOGO_NO_DISPONIBLE" => 503,
            "SERVICIO_NO_DISPONIBLE" => 503,
            _ => 500
        };
    }
}


