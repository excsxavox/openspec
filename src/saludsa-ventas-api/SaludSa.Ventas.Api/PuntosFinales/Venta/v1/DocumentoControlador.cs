using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para gestión CRUD de documentos
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/ventas/{idVentas}/documentos")]
[Produces("application/json")]
public class DocumentoControlador : ControllerBase
{
    private readonly ILogger<DocumentoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ConsultarDocumentosCasoDeUso _consultarCasoDeUso;
    private readonly ObtenerDocumentoCasoDeUso _obtenerCasoDeUso;
    private readonly CrearDocumentoCasoDeUso _crearCasoDeUso;
    private readonly ActualizarDocumentoCasoDeUso _actualizarCasoDeUso;
    private readonly EliminarDocumentoCasoDeUso _eliminarCasoDeUso;

    public DocumentoControlador(
        ILogger<DocumentoControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ConsultarDocumentosCasoDeUso consultarCasoDeUso,
        ObtenerDocumentoCasoDeUso obtenerCasoDeUso,
        CrearDocumentoCasoDeUso crearCasoDeUso,
        ActualizarDocumentoCasoDeUso actualizarCasoDeUso,
        EliminarDocumentoCasoDeUso eliminarCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
        _obtenerCasoDeUso = obtenerCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerCasoDeUso));
        _crearCasoDeUso = crearCasoDeUso ?? throw new ArgumentNullException(nameof(crearCasoDeUso));
        _actualizarCasoDeUso = actualizarCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarCasoDeUso));
        _eliminarCasoDeUso = eliminarCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarCasoDeUso));
    }

    /// <summary>
    /// Consulta documentos con filtros opcionales y paginación opcional
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<DocumentoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<DocumentoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarDocumentos(
        int idVentas,
        [FromQuery] ConsultarDocumentosRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de documentos", new Dictionary<string, string>
            {
                { "Accion", "ConsultarDocumentos" },
                { "IdVentas", idVentas.ToString() },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            // Establecer IdVentas del request desde la ruta
            var requestConVenta = request with { IdVentas = idVentas };

            var respuestaRepositorio = await _consultarCasoDeUso.EjecutarAsync(
                requestConVenta,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar documentos", ex);
            _logger.LogError(ex, "Error al consultar documentos: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar documentos");
        }
    }

    /// <summary>
    /// Obtiene un documento por su ID
    /// </summary>
    [HttpGet("{idDocumentos}")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerDocumentoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerDocumento(
        int idVentas,
        Guid idDocumentos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerDocumentoRequest(IdDocumentos: idDocumentos);
            var resultado = await _obtenerCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.NotFound("Documento no encontrado", resultado.Errores);
            }

            // Validar que el documento pertenezca a la venta
            if (resultado.Valor.Documento.IdVentas != idVentas)
            {
                return this.NotFound("Documento no encontrado para la venta especificada");
            }

            return this.Ok(resultado.Valor, "Documento obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener documento", ex);
            _logger.LogError(ex, "Error al obtener documento: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener documento");
        }
    }

    /// <summary>
    /// Crea un nuevo documento
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<CrearDocumentoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearDocumento(
        int idVentas,
        [FromBody] CrearDocumentoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdVentas != idVentas)
            {
                return this.BadRequest("El ID de la venta en la ruta no coincide con el del body");
            }

            _loggerEventGrid.Info("Creación de documento", new Dictionary<string, string>
            {
                { "Accion", "CrearDocumento" },
                { "IdVentas", idVentas.ToString() }
            });

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _crearCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear documento", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Documento creado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear documento", ex);
            _logger.LogError(ex, "Error al crear documento: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al crear documento");
        }
    }

    /// <summary>
    /// Actualiza un documento existente
    /// </summary>
    [HttpPut("{idDocumentos}")]
    [ProducesResponseType(typeof(RespuestaApi<ActualizarDocumentoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarDocumento(
        int idVentas,
        Guid idDocumentos,
        [FromBody] ActualizarDocumentoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdDocumentos != idDocumentos)
            {
                return this.BadRequest("El ID del documento en la ruta no coincide con el del body");
            }

            if (request.IdVentas != idVentas)
            {
                return this.BadRequest("El ID de la venta en la ruta no coincide con el del body");
            }

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Documento no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al actualizar documento", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Documento actualizado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar documento", ex);
            _logger.LogError(ex, "Error al actualizar documento: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar documento");
        }
    }

    /// <summary>
    /// Elimina (soft delete) un documento
    /// </summary>
    [HttpDelete("{idDocumentos}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarDocumentoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EliminarDocumento(
        int idVentas,
        Guid idDocumentos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new EliminarDocumentoRequest(IdDocumentos: idDocumentos);

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _eliminarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Documento no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar documento", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Documento eliminado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al eliminar documento", ex);
            _logger.LogError(ex, "Error al eliminar documento: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar documento");
        }
    }
}
