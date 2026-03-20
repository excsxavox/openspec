using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para el reporte Detalle de Pagos Grupales (agregación por producto/plan sobre sl_rp_detalle_pagos_por_producto).
/// La fecha de corte del script coincide con <see cref="ReporteDetallePagosConsultaRequest.FechaHasta"/>; <see cref="ReporteDetallePagosConsultaRequest.FechaDesde"/> no aplica a este reporte.
/// </summary>
public class ConsultarDetallePagosGrupalesCasoDeUso
{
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
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        var (_, fechaHasta) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);
        var fechaCorte = fechaHasta.Date;

        try
        {
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var (datos, total) = await _repositorio.ConsultarDetallePagosGrupalesAsync(
                    request, fechaCorte, pagina, tamanoPagina, cancellationToken);
                return RespuestaConsultaRepositorio<ReporteDetallePagosGrupalesItemDto>.ConPaginacion(
                    datos, total, pagina.Value, tamanoPagina.Value);
            }

            var (todos, totalSinPag) = await _repositorio.ConsultarDetallePagosGrupalesAsync(
                request, fechaCorte, null, null, cancellationToken);
            return RespuestaConsultaRepositorio<ReporteDetallePagosGrupalesItemDto>.SinPaginacion(todos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar Detalle de Pagos Grupales", ex);
            throw new ErrorOperacionException("Error al consultar Detalle de Pagos Grupales", ex);
        }
    }
}
