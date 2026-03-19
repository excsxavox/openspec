using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para el Reporte de Detalle de Pagos (exportación).
/// </summary>
public class DetallePagosDataProvider : IReporteDataProvider<ReporteDetallePagosFiltrosRequest, ReporteDetallePagosItemDto>
{
    private readonly ConsultarDetallePagosCasoDeUso _consultarDetallePagosCasoDeUso;

    /// <summary>
    /// Nombre del reporte para cabeceras y auditoría.
    /// </summary>
    public string NombreReporte => "REPORTE DE DETALLE DE PAGOS";

    /// <summary>
    /// Inicializa el proveedor con el caso de uso de consulta.
    /// </summary>
    public DetallePagosDataProvider(
        ConsultarDetallePagosCasoDeUso consultarDetallePagosCasoDeUso)
    {
        _consultarDetallePagosCasoDeUso = consultarDetallePagosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarDetallePagosCasoDeUso));
    }

    /// <inheritdoc />
    public async Task<List<ReporteDetallePagosItemDto>> ObtenerDatosAsync(
        ReporteDetallePagosFiltrosRequest request,
        CancellationToken cancellationToken = default)
    {
        var respuesta = await _consultarDetallePagosCasoDeUso.EjecutarAsync(
            request,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}
