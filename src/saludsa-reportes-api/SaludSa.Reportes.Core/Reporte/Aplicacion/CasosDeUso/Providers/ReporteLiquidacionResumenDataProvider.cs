using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para el Reporte de Liquidación Resumen.
/// </summary>
public class ReporteLiquidacionResumenDataProvider : IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>
{
    private const string NombreReporteLiquidacionResumen = "REPORTE DE LIQUIDACIÓN RESUMEN";

    private readonly ConsultarLiquidacionResumenCasoDeUso _consultarLiquidacionResumenCasoDeUso;

    /// <inheritdoc />
    public string NombreReporte => NombreReporteLiquidacionResumen;

    /// <summary>
    /// Inicializa el proveedor con el caso de uso de consulta.
    /// </summary>
    public ReporteLiquidacionResumenDataProvider(
        ConsultarLiquidacionResumenCasoDeUso consultarLiquidacionResumenCasoDeUso)
    {
        _consultarLiquidacionResumenCasoDeUso = consultarLiquidacionResumenCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarLiquidacionResumenCasoDeUso));
    }

    /// <inheritdoc />
    public async Task<List<ReporteLiquidacionResumenItemDto>> ObtenerDatosAsync(
        ReporteLiquidacionResumenExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteLiquidacionResumenConsultaRequest(request.FechaAnioMes);
        var respuesta = await _consultarLiquidacionResumenCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);
        return respuesta.Datos;
    }
}
