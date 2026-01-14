using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Alertas - Re-ventas
/// </summary>
public class AlertasReventasDataProvider : IReporteDataProvider<ReporteAlertasReventasExportarRequest, ReporteAlertasReventasItemDto>
{
    private readonly ConsultarAlertasReventasCasoDeUso _consultarCasoDeUso;
    private readonly ILogger<AlertasReventasDataProvider> _logger;

    public string NombreReporte => "REPORTE DE ALERTAS - RE-VENTAS";

    public AlertasReventasDataProvider(
        ConsultarAlertasReventasCasoDeUso consultarCasoDeUso,
        ILogger<AlertasReventasDataProvider> logger)
    {
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteAlertasReventasItemDto>> ObtenerDatosAsync(
        ReporteAlertasReventasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteAlertasReventasConsultaRequest(
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta,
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

