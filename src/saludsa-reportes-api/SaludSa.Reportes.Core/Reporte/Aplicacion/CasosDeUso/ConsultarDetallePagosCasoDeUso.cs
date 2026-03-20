using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar el Reporte de Detalle de Pagos.
/// Respeta la arquitectura hexagonal: usa el puerto IDetallePagosRepositorio.
/// </summary>
public class ConsultarDetallePagosCasoDeUso
{
    private readonly IDetallePagosRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarDetallePagosCasoDeUso(
        IDetallePagosRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de detalle de pagos. Si se indican pagina y tamanoPagina, devuelve datos paginados; si no, todos los datos.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas)</param>
    /// <param name="pagina">Página (opcional). Si se indica, tamanoPagina es obligatorio.</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con datos y, si aplica, paginación</returns>
    public async Task<RespuestaConsultaRepositorio<ReporteDetallePagosItemDto>> EjecutarAsync(
        ReporteDetallePagosConsultaRequest request,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        var (fechaDesde, fechaHasta) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                return await ConsultarConPaginacion(
                    request, fechaDesde, fechaHasta, pagina.Value, tamanoPagina.Value, cancellationToken);
            }

            return await ConsultarSinPaginacion(request, fechaDesde, fechaHasta, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar Detalle de Pagos", ex);
            throw new ErrorOperacionException("Error al consultar Detalle de Pagos", ex);
        }
    }

    private async Task<RespuestaConsultaRepositorio<ReporteDetallePagosItemDto>> ConsultarConPaginacion(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken)
    {
        var (datos, totalRegistros) = await _repositorio.ConsultarDetallePagosAsync(
            request, fechaDesde, fechaHasta, pagina, tamanoPagina, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteDetallePagosItemDto>.ConPaginacion(
            datos, totalRegistros, pagina, tamanoPagina);
    }

    private async Task<RespuestaConsultaRepositorio<ReporteDetallePagosItemDto>> ConsultarSinPaginacion(
        ReporteDetallePagosConsultaRequest request,
        DateTime? fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken)
    {
        var exportRequest = new ReporteDetallePagosExportarRequest(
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

        var datos = await _repositorio.ConsultarDetallePagosParaExportarAsync(
            exportRequest, fechaDesde, fechaHasta, cancellationToken);

        return RespuestaConsultaRepositorio<ReporteDetallePagosItemDto>.SinPaginacion(datos);
    }
}
