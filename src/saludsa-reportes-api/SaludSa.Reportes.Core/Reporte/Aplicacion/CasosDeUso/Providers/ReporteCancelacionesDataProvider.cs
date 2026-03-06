using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Cancelaciones
/// </summary>
public class ReporteCancelacionesDataProvider : IReporteDataProvider<ReporteCancelacionesFiltrosRequest, ReporteCancelacionesItemDto>
{
    private readonly ConsultarCancelacionesCasoDeUso _consultarCancelacionesCasoDeUso;

    public string NombreReporte => "REPORTE DE CANCELACIONES";

    /// <summary>
    /// Inicializa el proveedor con el caso de uso de consultar cancelaciones.
    /// </summary>
    public ReporteCancelacionesDataProvider(
        ConsultarCancelacionesCasoDeUso consultarCancelacionesCasoDeUso)
    {
        _consultarCancelacionesCasoDeUso = consultarCancelacionesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCancelacionesCasoDeUso));
    }

    /// <summary>
    /// Obtiene los datos del reporte de cancelaciones para exportación según los filtros del request.
    /// </summary>
    /// <param name="request">Criterios de la consulta (fechas, tipo, zonificación, etc.)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems para el Excel</returns>
    public async Task<List<ReporteCancelacionesItemDto>> ObtenerDatosAsync(
        ReporteCancelacionesFiltrosRequest request,
        CancellationToken cancellationToken = default)
    {
        var respuesta = await _consultarCancelacionesCasoDeUso.EjecutarAsync(
            request,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

