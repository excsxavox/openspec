using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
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
    private readonly IObtenerCatalogoDinamicoCasoDeUso _obtenerCatalogoCasoDeUso;
    private readonly IObtenerEmpresasCasoDeUso _obtenerEmpresasCasoDeUso;
    private readonly IObtenerGruposProductoCasoDeUso _obtenerGruposProductoCasoDeUso;
    private readonly IObtenerProductosCasoDeUso _obtenerProductosCasoDeUso;
    private readonly IObtenerPlanesCasoDeUso _obtenerPlanesCasoDeUso;
    private readonly IDeterminadorErrorServicio _determinadorError;
    private readonly IProveedorIdTrace _proveedorIdTrace;
    private readonly IProveedorParametrosQuery _proveedorParametrosQuery;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    private readonly IRegistrarPersonaCasoDeUso _registrarPersonaCasoDeUso;
    private readonly IRegistrarPropiedadCasoDeUso _registrarPropiedadCasoDeUso;

    public CatalogoControlador(
        IObtenerCatalogoDinamicoCasoDeUso obtenerCatalogoCasoDeUso,
        IObtenerEmpresasCasoDeUso obtenerEmpresasCasoDeUso,
        IObtenerGruposProductoCasoDeUso obtenerGruposProductoCasoDeUso,
        IObtenerProductosCasoDeUso obtenerProductosCasoDeUso,
        IObtenerPlanesCasoDeUso obtenerPlanesCasoDeUso,
        IRegistrarPersonaCasoDeUso registrarPersonaCasoDeUso,
        IRegistrarPropiedadCasoDeUso registrarPropiedadCasoDeUso,
        IDeterminadorErrorServicio determinadorError,
        IProveedorIdTrace proveedorIdTrace,
        IProveedorParametrosQuery proveedorParametrosQuery,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _obtenerCatalogoCasoDeUso = obtenerCatalogoCasoDeUso;
        _obtenerEmpresasCasoDeUso = obtenerEmpresasCasoDeUso;
        _obtenerGruposProductoCasoDeUso = obtenerGruposProductoCasoDeUso;
        _obtenerProductosCasoDeUso = obtenerProductosCasoDeUso;
        _obtenerPlanesCasoDeUso = obtenerPlanesCasoDeUso;
        _registrarPersonaCasoDeUso = registrarPersonaCasoDeUso;
        _registrarPropiedadCasoDeUso = registrarPropiedadCasoDeUso;
        _determinadorError = determinadorError;
        _proveedorIdTrace = proveedorIdTrace;
        _proveedorParametrosQuery = proveedorParametrosQuery;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Obtener catálogo dinámico desde caché
    /// </summary>
    [HttpGet("catalogo/{tipoCatalogo}")]
    [ProducesResponseType(typeof(RespuestaApi<object>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerCatalogo(
        [FromRoute] string tipoCatalogo,
        [FromQuery] int? classificationId = null,
        CancellationToken cancellationToken = default)
    {
        // Si classificationId viene en query param, usarlo directamente
        // Si no, intentar leerlo del body (para compatibilidad con clientes que envían body en GET)
        if (!classificationId.HasValue && Request.ContentLength > 0)
        {
            try
            {
                Request.EnableBuffering();
                Request.Body.Position = 0;
                using var reader = new System.IO.StreamReader(Request.Body, leaveOpen: true);
                var bodyContent = await reader.ReadToEndAsync();
                Request.Body.Position = 0;

                if (!string.IsNullOrWhiteSpace(bodyContent))
                {
                    var bodyJson = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(bodyContent);
                    if (bodyJson.TryGetProperty("classificationId", out var classificationIdProp))
                    {
                        if (classificationIdProp.ValueKind == System.Text.Json.JsonValueKind.Number)
                        {
                            if (classificationIdProp.TryGetInt32(out var id))
                            {
                                classificationId = id;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al leer classificationId del body en GET request");
            }
        }

        var parametros = _proveedorParametrosQuery.ObtenerParametros();
        // Excluir classificationId de los parámetros porque es un filtro especial, no un parámetro para Affinity
        parametros.Remove("classificationId");
        var request = new ObtenerCatalogoDinamicoRequest(tipoCatalogo, parametros, classificationId);

        _loggerEventGrid.Info($"Consultando catálogo: {tipoCatalogo} con classificationId: {classificationId?.ToString() ?? "sin filtro"}");
        _logger.LogInformation("GET /catalogo/{TipoCatalogo} recibido. ClassificationId: {ClassificationId}", tipoCatalogo, classificationId?.ToString() ?? "null");

        var resultado = await _obtenerCatalogoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener catálogo {tipoCatalogo}: {resultado.Mensaje}");

            var respuesta = new RespuestaError(resultado.Mensaje ?? "Error", resultado.CodigoError ?? "ERROR")
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _proveedorIdTrace.ObtenerIdTrace()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuesta.Errores.Add(new ErrorDetalle(error, "ERROR_NEGOCIO"));
                }
            }

            return StatusCode(resultado.CodigoHttp, respuesta);
        }

        _loggerEventGrid.Info($"Catálogo {tipoCatalogo} obtenido exitosamente");
        return Ok(RespuestaApi<object>.Exito(resultado.Datos, resultado.Mensaje));
    }

    /// <summary>
    /// Obtener empresas con filtro opcional por classification_id
    /// </summary>
    [HttpPost("catalogo/empresas")]
    [ProducesResponseType(typeof(RespuestaApi<object>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerEmpresas(
        [FromBody] ObtenerEmpresasRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var requestFinal = request ?? new ObtenerEmpresasRequest();

        _logger.LogInformation("POST /catalogo/empresas recibido. ClassificationId: {ClassificationId}", 
            requestFinal.ClassificationId?.ToString() ?? "null");

        _loggerEventGrid.Info($"Consultando empresas con classification_id: {requestFinal.ClassificationId?.ToString() ?? "sin filtro"}");

        var resultado = await _obtenerEmpresasCasoDeUso.EjecutarAsync(requestFinal, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener empresas: {resultado.Mensaje}");

            var respuesta = new RespuestaError(resultado.Mensaje ?? "Error", resultado.CodigoError ?? "ERROR")
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _proveedorIdTrace.ObtenerIdTrace()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuesta.Errores.Add(new ErrorDetalle(error, "ERROR_NEGOCIO"));
                }
            }

            return StatusCode(resultado.CodigoHttp, respuesta);
        }

        _loggerEventGrid.Info($"Empresas obtenidas exitosamente");
        return Ok(RespuestaApi<object>.Exito(resultado.Datos, resultado.Mensaje));
    }

    /// <summary>
    /// Obtener grupos de productos filtrados por sponsor y tipo de cliente
    /// </summary>
    /// <param name="idSponsor">Identificador del sponsor</param>
    /// <param name="tipoCliente">Tipo de cliente: NATURAL, JURIDICO o vacío para todos</param>
    [HttpGet("catalogo/grupos-producto")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerGruposProductoResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerGruposProducto(
        [FromQuery] long idSponsor,
        [FromQuery] string? tipoCliente = null,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud grupos de producto. idSponsor: {idSponsor}, tipoCliente: {tipoCliente ?? "todos"}");

        var request = new ObtenerGruposProductoRequest(idSponsor, tipoCliente);
        var resultado = await _obtenerGruposProductoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            var codigoError = _determinadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _determinadorError.DeterminarStatusCode(codigoError);

            _loggerEventGrid.Warning($"Error al obtener grupos: {resultado.MensajeError}");

            var respuesta = new RespuestaError(resultado.MensajeError ?? "Error", codigoError)
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _proveedorIdTrace.ObtenerIdTrace()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuesta.Errores.Add(new ErrorDetalle(error, "ERROR_NEGOCIO"));
                }
            }

            return StatusCode(statusCode, respuesta);
        }

        _loggerEventGrid.Info($"Grupos obtenidos exitosamente para sponsor {request.idSponsor}");
        return Ok(RespuestaApi<ObtenerGruposProductoResponse>.Exito(resultado.Data));
    }

    /// <summary>
    /// Obtener productos filtrados por sponsor y grupos de productos
    /// </summary>
    [HttpPost("catalogo/productos")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerProductosResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerProductos(
        [FromBody] ObtenerProductosRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud productos. idSponsor: {request.idSponsor}, idGruposProducto: {string.Join(",", request.idGruposProducto)}");

        var resultado = await _obtenerProductosCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            var codigoError = _determinadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _determinadorError.DeterminarStatusCode(codigoError);

            _loggerEventGrid.Warning($"Error al obtener productos: {resultado.MensajeError}");

            var respuesta = new RespuestaError(resultado.MensajeError ?? "Error", codigoError)
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _proveedorIdTrace.ObtenerIdTrace()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuesta.Errores.Add(new ErrorDetalle(error, "ERROR_NEGOCIO"));
                }
            }

            return StatusCode(statusCode, respuesta);
        }

        _loggerEventGrid.Info($"Productos obtenidos exitosamente para sponsor {request.idSponsor}");
        return Ok(RespuestaApi<ObtenerProductosResponse>.Exito(resultado.Data));
    }

    /// <summary>
    /// Obtener planes filtrados por sponsor y productos
    /// </summary>
    [HttpPost("catalogo/planes")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerPlanesResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerPlanes(
        [FromBody] ObtenerPlanesRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud planes. idSponsor: {request.idSponsor}, idProductos: {string.Join(",", request.idProductos)}");

        var resultado = await _obtenerPlanesCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            var codigoError = _determinadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _determinadorError.DeterminarStatusCode(codigoError);

            _loggerEventGrid.Warning($"Error al obtener planes: {resultado.MensajeError}");

            var respuesta = new RespuestaError(resultado.MensajeError ?? "Error", codigoError)
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _proveedorIdTrace.ObtenerIdTrace()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuesta.Errores.Add(new ErrorDetalle(error, "ERROR_NEGOCIO"));
                }
            }

            return StatusCode(statusCode, respuesta);
        }

        _loggerEventGrid.Info($"Planes obtenidos exitosamente para sponsor {request.idSponsor}");
        return Ok(RespuestaApi<ObtenerPlanesResponse>.Exito(resultado.Data));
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
        _logger.LogInformation("POST /api/catalogos/v1/registrar-persona - Identificación: {Identificacion}", request.Identificacion);

        var resultado = await _registrarPersonaCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al registrar persona: {resultado.MensajeError}");

            var respuestaError = new RespuestaError(resultado.MensajeError ?? "Error", "AFFINITY_ERROR")
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _proveedorIdTrace.ObtenerIdTrace()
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
        _logger.LogInformation("POST /api/catalogos/v1/registrar-propiedad - Identificación: {Identificacion}", request.Identificacion);

        var resultado = await _registrarPropiedadCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al registrar propiedad: {resultado.MensajeError}");

            var respuestaError = new RespuestaError(resultado.MensajeError ?? "Error", "AFFINITY_ERROR")
            {
                IdTraza = Activity.Current?.TraceId.ToString() ?? _proveedorIdTrace.ObtenerIdTrace()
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
