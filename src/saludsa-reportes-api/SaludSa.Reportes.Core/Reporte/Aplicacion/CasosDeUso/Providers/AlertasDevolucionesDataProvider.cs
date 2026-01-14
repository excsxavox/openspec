using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Alertas - Devoluciones
/// </summary>
public class AlertasDevolucionesDataProvider : IReporteDataProvider<ReporteAlertasDevolucionesExportarRequest, ReporteAlertasDevolucionesItemDto>
{
    private readonly ConsultarAlertasDevolucionesCasoDeUso _consultarCasoDeUso;
    private readonly ILogger<AlertasDevolucionesDataProvider> _logger;

    public string NombreReporte => "REPORTE DE ALERTAS - DEVOLUCIONES";

    public AlertasDevolucionesDataProvider(
        ConsultarAlertasDevolucionesCasoDeUso consultarCasoDeUso,
        ILogger<AlertasDevolucionesDataProvider> logger)
    {
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteAlertasDevolucionesItemDto>> ObtenerDatosAsync(
        ReporteAlertasDevolucionesExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteAlertasDevolucionesConsultaRequest(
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

