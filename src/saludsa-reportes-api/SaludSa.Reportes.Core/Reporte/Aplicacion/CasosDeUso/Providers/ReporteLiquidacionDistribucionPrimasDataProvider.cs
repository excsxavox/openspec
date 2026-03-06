using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para el Reporte de Liquidación Distribución de Primas.
/// </summary>
public class ReporteLiquidacionDistribucionPrimasDataProvider : IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>
{
    private const string NombreReporteLiquidacionDistribucionPrimas = "REPORTE DE LIQUIDACIÓN DISTRIBUCIÓN DE PRIMAS";

    private readonly ConsultarLiquidacionDistribucionPrimasCasoDeUso _consultarCasoDeUso;

    /// <inheritdoc />
    public string NombreReporte => NombreReporteLiquidacionDistribucionPrimas;

    /// <summary>
    /// Inicializa el proveedor con el caso de uso de consulta.
    /// </summary>
    public ReporteLiquidacionDistribucionPrimasDataProvider(
        ConsultarLiquidacionDistribucionPrimasCasoDeUso consultarCasoDeUso)
    {
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
    }

    /// <inheritdoc />
    public async Task<List<ReporteLiquidacionDistribucionPrimasItemDto>> ObtenerDatosAsync(
        ReporteLiquidacionDistribucionPrimasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteLiquidacionDistribucionPrimasConsultaRequest(request.FechaAnioMes);
        var respuesta = await _consultarCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);
        return respuesta.Datos;
    }
}
