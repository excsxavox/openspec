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
    /// <returns>DTO con los totales agregados</returns>
    public async Task<ReporteDetallePagosTotalesDto> EjecutarAsync(
        ReporteDetallePagosConsultaRequest request,
        CancellationToken cancellationToken = default)
    {
        FechaHelper.ValidarFechaHastaObligatoria(request.FechaHasta, nameof(request));
        var (fechaDesde, fechaHasta) = FechaHelper.ConvertirYValidarFechas(request.FechaDesde, request.FechaHasta);

        try
        {
            var totales = await _repositorio.ObtenerTotalesDetallePagosAsync(
                request, fechaDesde, fechaHasta, cancellationToken);
            totales.FechaDesde = Formato.DateToIsoDateString(fechaDesde);
            totales.FechaHasta = Formato.DateToIsoDateString(fechaHasta);
            return totales;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar totales de detalle de pagos", ex);
            throw new ErrorOperacionException("Error al consultar totales de detalle de pagos", ex);
        }
    }
}
