using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Alertas - Cancelaciones Cuota 0 y 1
/// </summary>
public class AlertasCancelacionesCuota01DataProvider : IReporteDataProvider<ReporteAlertasCancelacionesCuota01ExportarRequest, ReporteAlertasCancelacionesCuota01ItemDto>
{
    private readonly ConsultarAlertasCancelacionesCuota01CasoDeUso _consultarCasoDeUso;

    public string NombreReporte => "REPORTE DE ALERTAS - CANCELACIONES CUOTA 0 Y 1";

    public AlertasCancelacionesCuota01DataProvider(
        ConsultarAlertasCancelacionesCuota01CasoDeUso consultarCasoDeUso)
    {
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
    }

    public async Task<List<ReporteAlertasCancelacionesCuota01ItemDto>> ObtenerDatosAsync(
        ReporteAlertasCancelacionesCuota01ExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: request.TipoReporte,
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,  // Puede ser null
            Sponsors: request.Sponsors,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

