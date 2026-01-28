using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using System.Diagnostics;

namespace SaludSa.Catalogos.Api.PuntosFinales.Catalogo.v1;

/// <summary>
/// Gestión de catálogos dinámicos de Affinity
/// </summary>
[ApiController]
[Route("api/catalogos/v1")]
[Produces("application/json")]
public class CatalogoControlador : ControllerBase
{
    private readonly CatalogoCasosDeUsoAgrupados _casosDeUso;
    private readonly CatalogoServiciosInfraestructuraAgrupados _serviciosInfraestructura;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogoControlador(
        CatalogoCasosDeUsoAgrupados casosDeUso,
        CatalogoServiciosInfraestructuraAgrupados serviciosInfraestructura,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        _serviciosInfraestructura = serviciosInfraestructura ?? throw new ArgumentNullException(nameof(serviciosInfraestructura));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtener catálogo dinámico desde caché
    /// </summary>
    [HttpGet("catalogo/{tipoCatalogo}")]
    [ProducesResponseType(typeof(RespuestaApi<object>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> ObtenerCatalogo(
        [FromRoute] string tipoCatalogo,
        [FromQuery] int? classificationId = null,
        CancellationToken cancellationToken = default)
    {
        var parametros = _serviciosInfraestructura.ProveedorParametrosQuery.ObtenerParametros();
        var request = new ObtenerCatalogoDinamicoRequest(tipoCatalogo, parametros, classificationId);

        _loggerEventGrid.Info($"Consultando catálogo: {tipoCatalogo} con classificationId: {classificationId?.ToString() ?? "sin filtro"}");

        var resultado = await _casosDeUso.Consultas.ObtenerCatalogo.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener catálogo {tipoCatalogo}: {resultado.Mensaje}");

            return resultado.CodigoHttp switch
            {
                400 => this.BadRequest(resultado.Mensaje ?? "Error al obtener catálogo", resultado.Errores),
                404 => this.NotFound(resultado.Mensaje ?? "Catálogo no encontrado", resultado.Errores),
                _ => this.InternalServerError(resultado.Mensaje ?? "Error interno al obtener catálogo", resultado.Errores)
            };
        }

        _loggerEventGrid.Info($"Catálogo {tipoCatalogo} obtenido exitosamente");
        return this.Ok(resultado.Datos, resultado.Mensaje ?? "Catálogo obtenido exitosamente");
    }

    /// <summary>
    /// Obtener empresas con filtro opcional por classification_id
    /// </summary>
    [HttpPost("catalogo/empresas")]
    [ProducesResponseType(typeof(RespuestaApi<object>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> ObtenerEmpresas(
        [FromBody] ObtenerEmpresasRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var requestFinal = request ?? new ObtenerEmpresasRequest();

        var classificationIdStr = requestFinal.ClassificationId?.ToString() ?? "sin filtro";
        _loggerEventGrid.Info($"Consultando empresas con classification_id: {classificationIdStr}");

        var resultado = await _casosDeUso.Consultas.ObtenerEmpresas.EjecutarAsync(requestFinal, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener empresas: {resultado.Mensaje}");

            return resultado.CodigoHttp switch
            {
                400 => this.BadRequest(resultado.Mensaje ?? "Error al obtener empresas", resultado.Errores),
                404 => this.NotFound(resultado.Mensaje ?? "Empresas no encontradas", resultado.Errores),
                _ => this.InternalServerError(resultado.Mensaje ?? "Error interno al obtener empresas", resultado.Errores)
            };
        }

        _loggerEventGrid.Info($"Empresas obtenidas exitosamente");
        return this.Ok(resultado.Datos, resultado.Mensaje ?? "Empresas obtenidas exitosamente");
    }

    /// <summary>
    /// Obtener grupos de productos filtrados por sponsor y tipo de cliente
    /// </summary>
    /// <param name="idSponsor">Identificador del sponsor</param>
    /// <param name="tipoCliente">Tipo de cliente: NATURAL, JURIDICO o vacío para todos</param>
    [HttpGet("catalogo/grupos-producto")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerGruposProductoResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> ObtenerGruposProducto(
        [FromQuery] long idSponsor,
        [FromQuery] string? tipoCliente = null,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud grupos de producto. idSponsor: {idSponsor}, tipoCliente: {tipoCliente ?? "todos"}");

        var request = new ObtenerGruposProductoRequest(idSponsor, tipoCliente);
        var resultado = await _casosDeUso.Consultas.ObtenerGruposProducto.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener grupos: {resultado.MensajeError}");

            // Determinar código de estado basado en el mensaje de error
            var codigoError = _serviciosInfraestructura.DeterminadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _serviciosInfraestructura.DeterminadorError.DeterminarStatusCode(codigoError);

            return statusCode switch
            {
                400 => this.BadRequest(resultado.MensajeError ?? "Error al obtener grupos de productos", resultado.Errores),
                404 => this.NotFound(resultado.MensajeError ?? "Grupos de productos no encontrados", resultado.Errores),
                _ => this.InternalServerError(resultado.MensajeError ?? "Error interno al obtener grupos de productos", resultado.Errores)
            };
        }

        _loggerEventGrid.Info($"Grupos obtenidos exitosamente para sponsor {request.idSponsor}");
        return this.Ok(resultado.Data, "Grupos de productos obtenidos exitosamente");
    }

    /// <summary>
    /// Obtener productos filtrados por sponsor y grupos de productos
    /// </summary>
    [HttpPost("catalogo/productos")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerProductosResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> ObtenerProductos(
        [FromBody] ObtenerProductosRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud productos. idSponsor: {request.idSponsor}, idGruposProducto: {string.Join(",", request.idGruposProducto)}");

        var resultado = await _casosDeUso.Consultas.ObtenerProductos.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener productos: {resultado.MensajeError}");

            // Determinar código de estado basado en el mensaje de error
            var codigoError = _serviciosInfraestructura.DeterminadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _serviciosInfraestructura.DeterminadorError.DeterminarStatusCode(codigoError);

            return statusCode switch
            {
                400 => this.BadRequest(resultado.MensajeError ?? "Error al obtener productos", resultado.Errores),
                404 => this.NotFound(resultado.MensajeError ?? "Productos no encontrados", resultado.Errores),
                _ => this.InternalServerError(resultado.MensajeError ?? "Error interno al obtener productos", resultado.Errores)
            };
        }

        _loggerEventGrid.Info($"Productos obtenidos exitosamente para sponsor {request.idSponsor}");
        return this.Ok(resultado.Data, "Productos obtenidos exitosamente");
    }

    /// <summary>
    /// Obtener planes filtrados por sponsor y productos
    /// </summary>
    [HttpPost("catalogo/planes")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerPlanesResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> ObtenerPlanes(
        [FromBody] ObtenerPlanesRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud planes. idSponsor: {request.idSponsor}, idProductos: {string.Join(",", request.idProductos)}");

        var resultado = await _casosDeUso.Consultas.ObtenerPlanes.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener planes: {resultado.MensajeError}");

            // Determinar código de estado basado en el mensaje de error
            var codigoError = _serviciosInfraestructura.DeterminadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _serviciosInfraestructura.DeterminadorError.DeterminarStatusCode(codigoError);

            return statusCode switch
            {
                400 => this.BadRequest(resultado.MensajeError ?? "Error al obtener planes", resultado.Errores),
                404 => this.NotFound(resultado.MensajeError ?? "Planes no encontrados", resultado.Errores),
                _ => this.InternalServerError(resultado.MensajeError ?? "Error interno al obtener planes", resultado.Errores)
            };
        }

        _loggerEventGrid.Info($"Planes obtenidos exitosamente para sponsor {request.idSponsor}");
        return this.Ok(resultado.Data, "Planes obtenidos exitosamente");
    }

    /// <summary>
    /// Obtener planes con precios organizados jerárquicamente por tipo de cobertura y periodicidad.
    /// Útil para llenar tablas comparativas de precios con columnas: Contenido, Estructura, Contenido+Estructura
    /// y filas filtradas por periodicidad (Mensual/Anual).
    /// Incluye información completa de los grupos de productos.
    /// </summary>
    /// <param name="request">
    /// - IdSponsor: Identificador del sponsor (requerido)
    /// - IdGruposProducto: Lista de IDs de grupos de productos (opcional si se proporciona TipoIdentificacion)
    /// - Periodicidad: "MENSUAL", "ANUAL" o null para obtener ambas (opcional)
    /// - TipoIdentificacion: 1=Cédula, 2=RUC, 3=Pasaporte. Filtra planes por allowed_identification_types (opcional)
    /// </param>
    /// <remarks>
    /// Si se proporciona TipoIdentificacion, el sistema filtra automáticamente los planes que permiten
    /// ese tipo de identificación y extrae los grupos de productos correspondientes.
    /// La respuesta incluye información completa de los grupos de productos (metadata, tipoCliente, etc.)
    /// </remarks>
    [HttpPost("catalogo/planes-con-precios")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerPlanesConPreciosResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> ObtenerPlanesConPrecios(
        [FromBody] ObtenerPlanesConPreciosRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud planes con precios. IdSponsor: {request.IdSponsor}, IdGruposProducto: {(request.IdGruposProducto != null ? string.Join(",", request.IdGruposProducto) : "AUTO")}, Periodicidad: {request.Periodicidad ?? "TODAS"}, TipoIdentificacion: {request.TipoIdentificacion?.ToString() ?? "SIN_FILTRO"}");

        var resultado = await _casosDeUso.Consultas.ObtenerPlanesConPrecios.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener planes con precios: {resultado.MensajeError}");

            // Determinar código de estado basado en el mensaje de error
            var codigoError = _serviciosInfraestructura.DeterminadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _serviciosInfraestructura.DeterminadorError.DeterminarStatusCode(codigoError);

            return statusCode switch
            {
                400 => this.BadRequest(resultado.MensajeError ?? "Error al obtener planes con precios", resultado.Errores),
                404 => this.NotFound(resultado.MensajeError ?? "Planes no encontrados", resultado.Errores),
                _ => this.InternalServerError(resultado.MensajeError ?? "Error interno al obtener planes con precios", resultado.Errores)
            };
        }

        _loggerEventGrid.Info($"Planes con precios obtenidos exitosamente para sponsor {request.IdSponsor}. Total grupos: {resultado.Data?.TotalPlanesUnicos}");
        return this.Ok(resultado.Data, "Planes con precios obtenidos exitosamente");
    }

    /// <summary>
    /// Registra una persona/venta en Affinity
    /// Llama a Affinity: POST /api/sales/person
    /// </summary>
    [HttpPost("registrar-persona")]
    [ProducesResponseType(typeof(RespuestaApi<RegistrarPersonaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegistrarPersona(
        [FromBody] RegistrarPersonaRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Registrando persona en Affinity - Identificación: {request.Identificacion}");
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("POST /api/catalogos/v1/registrar-persona - Identificación: {Identificacion}", request.Identificacion);
        }

        var resultado = await _casosDeUso.Registros.RegistrarPersona.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al registrar persona: {resultado.MensajeError}");

            var respuestaError = new RespuestaError(resultado.MensajeError ?? "Error", "AFFINITY_ERROR")
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _serviciosInfraestructura.ProveedorIdTrace.ObtenerIdTrace()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuestaError.Errores.Add(new ErrorDetalle(error, "ERROR_AFFINITY"));
                }
            }

            return BadRequest(respuestaError);
        }

        _loggerEventGrid.Info($"Persona registrada exitosamente - VentaId: {resultado.Data?.VentaId}");
        return Ok(RespuestaApi<RegistrarPersonaResponse>.Exito(resultado.Data!, "Persona registrada exitosamente"));
    }

    /// <summary>
    /// Registra una propiedad/venta en Affinity
    /// Llama a Affinity: POST /api/sales/property
    /// </summary>
    [HttpPost("registrar-propiedad")]
    [ProducesResponseType(typeof(RespuestaApi<RegistrarPropiedadResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegistrarPropiedad(
        [FromBody] RegistrarPropiedadRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Registrando propiedad en Affinity - Identificación: {request.Identificacion}");
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("POST /api/catalogos/v1/registrar-propiedad - Identificación: {Identificacion}", request.Identificacion);
        }

        var resultado = await _casosDeUso.Registros.RegistrarPropiedad.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al registrar propiedad: {resultado.MensajeError}");

            // Si el mensaje de error es un JSON de error de Affinity, devolverlo directamente
            var mensajeError = resultado.MensajeError ?? "Error";
            
            // Si el mensaje está vacío pero tenemos contenido de respuesta, usar ese contenido
            if (string.IsNullOrWhiteSpace(mensajeError) || mensajeError == "Error")
            {
                // Intentar obtener el contenido de respuesta si está disponible
                if (resultado is RegistrarPropiedadResultado resultadoPropiedad && 
                    !string.IsNullOrWhiteSpace(resultadoPropiedad.JsonRespuesta))
                {
                    var jsonRespuesta = resultadoPropiedad.JsonRespuesta;
                    // Si el contenido de respuesta es un JSON de error de Affinity, usarlo directamente
                    if (jsonRespuesta.TrimStart().StartsWith("{") && 
                        (jsonRespuesta.Contains("\"errors\"") || jsonRespuesta.Contains("\"error\"")) && 
                        jsonRespuesta.Contains("\"status\""))
                    {
                        return BadRequest(System.Text.Json.JsonSerializer.Deserialize<object>(jsonRespuesta));
                    }
                    // Si no es un JSON de error pero tiene contenido, usarlo como mensaje
                    if (!string.IsNullOrWhiteSpace(jsonRespuesta))
                    {
                        mensajeError = jsonRespuesta;
                    }
                }
            }
            
            // Si el mensaje es un JSON de error de Affinity, devolverlo directamente
            if (!string.IsNullOrWhiteSpace(mensajeError) && 
                mensajeError.TrimStart().StartsWith("{") && 
                (mensajeError.Contains("\"errors\"") || mensajeError.Contains("\"error\"")) && 
                mensajeError.Contains("\"status\""))
            {
                // Es un error de validación de Affinity, devolverlo directamente como JSON
                return BadRequest(System.Text.Json.JsonSerializer.Deserialize<object>(mensajeError));
            }

            var respuestaError = new RespuestaError(mensajeError, "AFFINITY_ERROR")
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _serviciosInfraestructura.ProveedorIdTrace.ObtenerIdTrace()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuestaError.Errores.Add(new ErrorDetalle(error, "ERROR_AFFINITY"));
                }
            }

            return BadRequest(respuestaError);
        }

        _loggerEventGrid.Info($"Propiedad registrada exitosamente - ContratoId: {resultado.Data?.ContratoId}");
        return Ok(RespuestaApi<RegistrarPropiedadResponse>.Exito(resultado.Data!, "Propiedad registrada exitosamente"));
    }
}
