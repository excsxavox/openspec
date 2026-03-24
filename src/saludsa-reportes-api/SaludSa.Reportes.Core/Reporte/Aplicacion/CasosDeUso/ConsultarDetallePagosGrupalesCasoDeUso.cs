using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para el reporte Detalle de Pagos Grupales (agregación por producto/plan sobre sl_rp_detalle_pagos_por_producto).
/// Solo <see cref="ReporteDetallePagosConsultaRequest.FechaDesde"/> define el mes de consulta (se normaliza siempre al día 1 de ese mes); <see cref="ReporteDetallePagosConsultaRequest.FechaHasta"/> no se utiliza en este reporte.
/// </summary>
public class ConsultarDetallePagosGrupalesCasoDeUso
{
    private const string MensajeErrorConsultarDetallePagosGrupales = "Error al consultar Detalle de Pagos Grupales";

    private readonly IDetallePagosRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarDetallePagosGrupalesCasoDeUso(
        IDetallePagosRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta. Si se indican pagina y tamanoPagina, devuelve datos paginados; si no, todos los datos.
    /// </summary>
    public async Task<RespuestaConsultaRepositorio<ReporteDetallePagosGrupalesItemDto>> EjecutarAsync(
        ReporteDetallePagosConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaDesdeObligatoria(request.FechaDesde, nameof(request));
        var fechaDesde = FechaHelper.NormalizarPrimerDiaDelMes(
            FechaHelper.ConvertirFecha(request.FechaDesde!, nameof(ReporteDetallePagosConsultaRequest.FechaDesde)));

        try
        {
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, total) = await _repositorio.ConsultarDetallePagosGrupalesAsync(
                    request, fechaDesde, pagina, tamanoPagina, cancellationToken);
                return RespuestaConsultaRepositorio<ReporteDetallePagosGrupalesItemDto>.ConPaginacion(
                    datos, total, pagina.Value, tamanoPagina.Value);
            }

            var (todos, _) = await _repositorio.ConsultarDetallePagosGrupalesAsync(
                request, fechaDesde, null, null, cancellationToken);
            return RespuestaConsultaRepositorio<ReporteDetallePagosGrupalesItemDto>.SinPaginacion(todos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorConsultarDetallePagosGrupales, ex);
            throw new ErrorOperacionException(MensajeErrorConsultarDetallePagosGrupales, ex);
        }
    }

    /// <summary>
    /// Obtiene las filas al detalle por titular para la segunda hoja del Excel de exportación (mismos filtros y fecha que el resumen).
    /// </summary>
    /// <param name="request">Request de exportación con criterios y <c>FiltrosDinamicos</c>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Filas ordenadas por identificación.</returns>
    public async Task<List<ReporteDetallePagosGrupalesDetalleFilaDto>> ObtenerFilasDetalleExportacionAsync(
        ReporteDetallePagosExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaDesdeObligatoria(request.FechaDesde, nameof(request));
        var fechaDesde = FechaHelper.NormalizarPrimerDiaDelMes(
            FechaHelper.ConvertirFecha(request.FechaDesde!, nameof(ReporteDetallePagosConsultaRequest.FechaDesde)));

        var consultaRequest = new ReporteDetallePagosConsultaRequest(
            request.FechaHasta,
            request.FechaDesde,
            request.TipoReporte,
            request.Sponsors,
            request.Perfiles,
            request.NombreUsuario,
            request.SeleccionadoTodos,
            request.Zona,
            request.Sucursal,
            request.Agencia,
            request.GruposProducto,
            request.Productos,
            request.Planes)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        try
        {
            return await _repositorio.ConsultarDetallePagosGrupalesFilasDetalleAsync(consultaRequest, fechaDesde, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorConsultarDetallePagosGrupales, ex);
            throw new ErrorOperacionException(MensajeErrorConsultarDetallePagosGrupales, ex);
        }
    }
}
