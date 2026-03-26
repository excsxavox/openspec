using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Helpers;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Utilities.Fecha;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para consultar solo los totales del Reporte de Detalle de Pagos (endpoint de totales).
/// </summary>
public class ConsultarTotalesDetallePagosCasoDeUso
{
    private const string MensajeErrorConsultarTotalesDetallePagos = "Error al consultar totales de detalle de pagos";

    private readonly IDetallePagosRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio y el logger.
    /// </summary>
    public ConsultarTotalesDetallePagosCasoDeUso(
        IDetallePagosRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de totales para el período indicado.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con totales como texto (miles y decimales, es-EC).</returns>
    public async Task<ReporteDetallePagosTotalesDto> EjecutarAsync(
        ReporteDetallePagosConsultaRequest request,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        var (fechaDesde, fechaHasta) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            var agregados = await _repositorio.ObtenerTotalesDetallePagosAsync(
                request, fechaDesde, fechaHasta, cancellationToken);
            var resultado = DetallePagosTotalesPresentacionHelper.MapearAgregadosAPresentacion(agregados);
            resultado.FechaDesde = Formato.DateToIsoDateString(fechaDesde);
            resultado.FechaHasta = Formato.DateToIsoDateString(fechaHasta);
            return resultado;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorConsultarTotalesDetallePagos, ex);
            throw new ErrorOperacionException(MensajeErrorConsultarTotalesDetallePagos, ex);
        }
    }

    /// <summary>
    /// Obtiene los totales numéricos para la exportación Excel (sin formato de cadenas de la API).
    /// </summary>
    public async Task<ReporteDetallePagosTotalesAgregadosDto> ObtenerAgregadosParaExportacionAsync(
        ReporteDetallePagosConsultaRequest request,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        var (fechaDesde, fechaHasta) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            return await _repositorio.ObtenerTotalesDetallePagosAsync(
                request, fechaDesde, fechaHasta, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorConsultarTotalesDetallePagos, ex);
            throw new ErrorOperacionException(MensajeErrorConsultarTotalesDetallePagos, ex);
        }
    }
}
