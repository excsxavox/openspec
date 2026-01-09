using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;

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
    private readonly IObtenerPlanesConPreciosCasoDeUso _obtenerPlanesConPreciosCasoDeUso;
    private readonly IDeterminadorErrorServicio _determinadorError;
    private readonly IProveedorIdTrace _proveedorIdTrace;
    private readonly IProveedorParametrosQuery _proveedorParametrosQuery;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogoControlador(
        IObtenerCatalogoDinamicoCasoDeUso obtenerCatalogoCasoDeUso,
        IObtenerEmpresasCasoDeUso obtenerEmpresasCasoDeUso,
        IObtenerGruposProductoCasoDeUso obtenerGruposProductoCasoDeUso,
        IObtenerProductosCasoDeUso obtenerProductosCasoDeUso,
        IObtenerPlanesCasoDeUso obtenerPlanesCasoDeUso,
        IObtenerPlanesConPreciosCasoDeUso obtenerPlanesConPreciosCasoDeUso,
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
        _obtenerPlanesConPreciosCasoDeUso = obtenerPlanesConPreciosCasoDeUso;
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
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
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

        _logger.LogInformation("POST /catalogo/empresas recibido. ClassificationId: {ClassificationId}", 
            requestFinal.ClassificationId?.ToString() ?? "null");

        _loggerEventGrid.Info($"Consultando empresas con classification_id: {requestFinal.ClassificationId?.ToString() ?? "sin filtro"}");

        var resultado = await _obtenerEmpresasCasoDeUso.EjecutarAsync(requestFinal, cancellationToken);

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
        var resultado = await _obtenerGruposProductoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener grupos: {resultado.MensajeError}");

            // Determinar código de estado basado en el mensaje de error
            var codigoError = _determinadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _determinadorError.DeterminarStatusCode(codigoError);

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

        var resultado = await _obtenerProductosCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener productos: {resultado.MensajeError}");

            // Determinar código de estado basado en el mensaje de error
            var codigoError = _determinadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _determinadorError.DeterminarStatusCode(codigoError);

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

        var resultado = await _obtenerPlanesCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener planes: {resultado.MensajeError}");

            // Determinar código de estado basado en el mensaje de error
            var codigoError = _determinadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _determinadorError.DeterminarStatusCode(codigoError);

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
    /// </summary>
    /// <param name="request">
    /// - IdSponsor: Identificador del sponsor (requerido)
    /// - IdGruposProducto: Lista de IDs de grupos de productos (requerido)
    /// - Periodicidad: "MENSUAL", "ANUAL" o null para obtener ambas (opcional)
    /// </param>
    [HttpPost("catalogo/planes-con-precios")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerPlanesConPreciosResponse>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> ObtenerPlanesConPrecios(
        [FromBody] ObtenerPlanesConPreciosRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info($"Solicitud planes con precios. IdSponsor: {request.IdSponsor}, IdGruposProducto: {string.Join(",", request.IdGruposProducto)}, Periodicidad: {request.Periodicidad ?? "TODAS"}");

        var resultado = await _obtenerPlanesConPreciosCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _loggerEventGrid.Warning($"Error al obtener planes con precios: {resultado.MensajeError}");

            // Determinar código de estado basado en el mensaje de error
            var codigoError = _determinadorError.DeterminarCodigoError(resultado.MensajeError);
            var statusCode = _determinadorError.DeterminarStatusCode(codigoError);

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
}
