using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Infraestructura.CasosDeUso;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para operaciones CRUD de ventas completas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
public class VentasCompletasControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string UsuarioSistema = "sistema";
    private const string MensajeErrorAutorizacion = "Error de autorización";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly GuardarVentaCompletaCasoDeUso _guardarVentaCompletaCasoDeUso;
    private readonly ActualizarVentaCompletaCasoDeUso _actualizarVentaCompletaCasoDeUso;
    private readonly ConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;
    private readonly ExcelExportVentasService _excelExportService;

    public VentasCompletasControlador(
        ILoggerPort loggerEventGrid,
        GuardarVentaCompletaCasoDeUso guardarVentaCompletaCasoDeUso,
        ActualizarVentaCompletaCasoDeUso actualizarVentaCompletaCasoDeUso,
        ConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso,
        ExcelExportVentasService excelExportService)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _guardarVentaCompletaCasoDeUso = guardarVentaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(guardarVentaCompletaCasoDeUso));
        _actualizarVentaCompletaCasoDeUso = actualizarVentaCompletaCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarVentaCompletaCasoDeUso));
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
        _excelExportService = excelExportService ?? throw new ArgumentNullException(nameof(excelExportService));
    }

    /// <summary>
    /// Crea una venta completa con todas sus relaciones
    /// </summary>
    [HttpPost("ventas")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearVentaCompleta(
        [FromBody] GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de venta completa", new Dictionary<string, string>
            {
                { ClaveLogAccion, "CrearVentaCompleta" }
            });

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _guardarVentaCompletaCasoDeUso.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al guardar venta completa", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Venta completa creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al guardar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al guardar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al guardar venta completa");
        }
    }

    /// <summary>
    /// Actualiza una venta completa con actualización parcial
    /// </summary>
    [HttpPut("ventas/{idVenta}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarVentaCompleta(
        Guid idVenta,
        [FromBody] ActualizarVentaCompletaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Actualización parcial de venta completa", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ActualizarVentaCompleta" },
                { "IdVentas", idVenta.ToString() }
            });

            request.IdVentas = idVenta;

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _actualizarVentaCompletaCasoDeUso.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al actualizar venta completa", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Venta completa actualizada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al actualizar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar venta completa");
        }
    }

    /// <summary>
    /// Consulta ventas completas con todas sus relaciones
    /// </summary>
    [HttpPost("ventas/consultar")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<VentaCompletaDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de ventas completas", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ConsultarVentas" },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() },
                { "NumeroIdentificacion", request?.NumeroIdentificacion ?? "null" },
                { "Pagina", pagina?.ToString() ?? "null" },
                { "TamanoPagina", tamanoPagina?.ToString() ?? "null" }
            });

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            request = NormalizarRequest(request, idCompania);

            _loggerEventGrid.Info("Request normalizado", new Dictionary<string, string>
            {
                { "NumeroIdentificacion", request.NumeroIdentificacion ?? "null" },
                { "IdCompania", request.IdCompania.ToString() }
            });

            var respuestaRepositorio = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
                request, pagina, tamanoPagina, cancellationToken);

            _loggerEventGrid.Info("Respuesta del caso de uso obtenida", new Dictionary<string, string>
            {
                { "TotalRegistros", respuestaRepositorio.TotalRegistros?.ToString() ?? "null" },
                { "CantidadDatos", respuestaRepositorio.Datos?.Count.ToString() ?? "null" },
                { "EsPaginada", respuestaRepositorio.EsPaginada.ToString() }
            });

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al consultar ventas completas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas completas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar ventas completas");
        }
    }

    private static ConsultarVentasCompletasRequest NormalizarRequest(
        ConsultarVentasCompletasRequest? request,
        Guid idCompania)
    {
        if (request == null)
        {
            return new ConsultarVentasCompletasRequest(IdCompania: idCompania);
        }

        // Normalizar NumeroIdentificacion: trim y verificar si está vacío
        var numeroIdentificacionNormalizado = string.IsNullOrWhiteSpace(request.NumeroIdentificacion) 
            ? null 
            : request.NumeroIdentificacion.Trim();

        if (request.IdCompania == Guid.Empty)
        {
            return new ConsultarVentasCompletasRequest(
                IdCompania: idCompania,
                IdVentas: request.IdVentas,
                IdInterviniente: request.IdInterviniente,
                NumeroIdentificacion: numeroIdentificacionNormalizado,
                IdClienteTipoContratante: request.IdClienteTipoContratante,
                IdClienteTipoTitular: request.IdClienteTipoTitular,
                IdCatEtapa: request.IdCatEtapa,
                IdCatEstado: request.IdCatEstado,
                IdCatTipoVenta: request.IdCatTipoVenta,
                IdVendedor: request.IdVendedor,
                IdGrupoProducto: request.IdGrupoProducto,
                IdProducto: request.IdProducto,
                IdPlan: request.IdPlan,
                MontoMinimo: request.MontoMinimo,
                MontoMaximo: request.MontoMaximo,
                FechaCreacionDesde: request.FechaCreacionDesde,
                FechaCreacionHasta: request.FechaCreacionHasta,
                IdCatTipoMetodoPago: request.IdCatTipoMetodoPago,
                IdCatTipoDocumento: request.IdCatTipoDocumento,
                IdCatEstadoDocumento: request.IdCatEstadoDocumento,
                NumeroCertificado: request.NumeroCertificado,
                IdGeneradoPorUsuario: request.IdGeneradoPorUsuario,
                FechaGeneracionDesde: request.FechaGeneracionDesde,
                FechaGeneracionHasta: request.FechaGeneracionHasta,
                IdCatTipoBien: request.IdCatTipoBien,
                IdCatProvincia: request.IdCatProvincia,
                IdCatCiudad: request.IdCatCiudad,
                Sector: request.Sector,
                CumpleValidaciones: request.CumpleValidaciones);
        }

        return request;
    }

    /// <summary>
    /// Exporta ventas a Excel con filtros aplicados
    /// </summary>
    /// <param name="request">Filtros de búsqueda (mismos que ConsultarVentas)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con las ventas filtradas</returns>
    [HttpPost("ventas/exportar")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarVentas(
        [FromBody] ConsultarVentasCompletasRequest? request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de ventas a Excel", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ExportarVentas" }
            });

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            request = NormalizarRequest(request, idCompania);

            // Consultar todas las ventas sin paginación para exportar
            var respuestaRepositorio = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
                request,
                pagina: null,
                tamanoPagina: null,
                cancellationToken);

            var ventas = respuestaRepositorio.Datos ?? new List<VentaCompletaDto>();

            if (ventas.Count == 0)
            {
                _loggerEventGrid.Info("No se encontraron ventas para exportar", new Dictionary<string, string>
                {
                    { ClaveLogAccion, "ExportarVentas" },
                    { "Error", "No hay datos" }
                });
                return this.BadRequest("No se encontraron ventas para exportar", "No hay datos");
            }

            // Generar archivo Excel
            var excelBytes = _excelExportService.ExportarVentas(ventas);

            // Generar nombre de archivo con fecha y hora
            var nombreArchivo = $"Ventas_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            _loggerEventGrid.Info("Exportación completada", new Dictionary<string, string>
            {
                { ClaveLogAccion, "ExportarVentas" },
                { "CantidadVentas", ventas.Count.ToString() }
            });

            return new FileContentResult(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            {
                FileDownloadName = nombreArchivo
            };
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error(
                $"{MensajeErrorAutorizacion} al exportar ventas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al exportar ventas a Excel",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar ventas a Excel");
        }
    }
}
