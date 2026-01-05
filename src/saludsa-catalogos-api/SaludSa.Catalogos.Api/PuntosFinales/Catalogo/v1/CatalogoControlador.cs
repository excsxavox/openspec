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
    private readonly IObtenerGruposProductoCasoDeUso _obtenerGruposProductoCasoDeUso;
    private readonly IObtenerProductosCasoDeUso _obtenerProductosCasoDeUso;
    private readonly IObtenerPlanesCasoDeUso _obtenerPlanesCasoDeUso;
    private readonly IDeterminadorErrorServicio _determinadorError;
    private readonly IProveedorIdTrace _proveedorIdTrace;
    private readonly IProveedorParametrosQuery _proveedorParametrosQuery;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogoControlador(
        IObtenerCatalogoDinamicoCasoDeUso obtenerCatalogoCasoDeUso,
        IObtenerGruposProductoCasoDeUso obtenerGruposProductoCasoDeUso,
        IObtenerProductosCasoDeUso obtenerProductosCasoDeUso,
        IObtenerPlanesCasoDeUso obtenerPlanesCasoDeUso,
        IDeterminadorErrorServicio determinadorError,
        IProveedorIdTrace proveedorIdTrace,
        IProveedorParametrosQuery proveedorParametrosQuery,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _obtenerCatalogoCasoDeUso = obtenerCatalogoCasoDeUso;
        _obtenerGruposProductoCasoDeUso = obtenerGruposProductoCasoDeUso;
        _obtenerProductosCasoDeUso = obtenerProductosCasoDeUso;
        _obtenerPlanesCasoDeUso = obtenerPlanesCasoDeUso;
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
        var parametros = _proveedorParametrosQuery.ObtenerParametros();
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
        var tipoCatalogo = "empresas";
        var parametros = new Dictionary<string, string>();
        var classificationId = request?.ClassificationId;

        _logger.LogInformation("POST /catalogo/empresas recibido. Request: {Request}, ClassificationId: {ClassificationId}", 
            request != null ? "no null" : "null", classificationId?.ToString() ?? "null");

        var obtenerRequest = new ObtenerCatalogoDinamicoRequest(tipoCatalogo, parametros, classificationId);

        _loggerEventGrid.Info($"Consultando empresas con classification_id: {classificationId?.ToString() ?? "sin filtro"}");
        _logger.LogInformation("ObtenerCatalogoDinamicoRequest creado. ClassificationId: {ClassificationId}", 
            obtenerRequest.ClassificationId?.ToString() ?? "null");

        var resultado = await _obtenerCatalogoCasoDeUso.EjecutarAsync(obtenerRequest, cancellationToken);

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
    /// Obtener grupos de productos filtrados por sponsor
    /// </summary>
    [HttpGet("catalogo/grupos-producto")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerGruposProductoResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerGruposProducto(
        [FromQuery] long idSponsor,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud grupos de producto. idSponsor: {idSponsor}");

        var request = new ObtenerGruposProductoRequest(idSponsor);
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
}
