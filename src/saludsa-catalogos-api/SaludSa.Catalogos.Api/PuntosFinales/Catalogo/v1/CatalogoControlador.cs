using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;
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
    private readonly IDeterminadorErrorServicio _determinadorError;
    private readonly IProveedorIdTrace _proveedorIdTrace;
    private readonly IProveedorParametrosQuery _proveedorParametrosQuery;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogoControlador(
        IObtenerCatalogoDinamicoCasoDeUso obtenerCatalogoCasoDeUso,
        IObtenerGruposProductoCasoDeUso obtenerGruposProductoCasoDeUso,
        IDeterminadorErrorServicio determinadorError,
        IProveedorIdTrace proveedorIdTrace,
        IProveedorParametrosQuery proveedorParametrosQuery,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _obtenerCatalogoCasoDeUso = obtenerCatalogoCasoDeUso;
        _obtenerGruposProductoCasoDeUso = obtenerGruposProductoCasoDeUso;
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
        CancellationToken cancellationToken = default)
    {
        var parametros = _proveedorParametrosQuery.ObtenerParametros();
        var request = new ObtenerCatalogoDinamicoRequest(tipoCatalogo, parametros);

        _loggerEventGrid.Info($"Consultando catálogo: {tipoCatalogo}");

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
    /// Obtener grupos de productos filtrados por sponsor y tipo de cliente
    /// </summary>
    [HttpPost("catalogo/grupos-producto")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerGruposProductoResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaError), 400)]
    [ProducesResponseType(typeof(RespuestaError), 404)]
    [ProducesResponseType(typeof(RespuestaError), 500)]
    public async Task<IActionResult> ObtenerGruposProducto(
        [FromBody] ObtenerGruposProductoRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud grupos de producto. SponsorId: {request.SponsorId}, TipoDocId: {request.TipoDocumentoId}");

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

        _loggerEventGrid.Info($"Grupos obtenidos exitosamente para sponsor {request.SponsorId}");
        return Ok(RespuestaApi<ObtenerGruposProductoResponse>.Exito(resultado.Data));
    }
}
