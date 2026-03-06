using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para el Reporte de Liquidación Mensual por Producto.
/// </summary>
public class ReporteLiquidacionMensualProductoDataProvider : IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>
{
    private const string NombreReporteLiquidacionMensualProducto = "REPORTE DE LIQUIDACIÓN MENSUAL POR PRODUCTO";

    private readonly ConsultarLiquidacionMensualProductoCasoDeUso _consultarCasoDeUso;

    /// <inheritdoc />
    public string NombreReporte => NombreReporteLiquidacionMensualProducto;

    /// <summary>
    /// Inicializa el proveedor con el caso de uso de consulta.
    /// </summary>
    public ReporteLiquidacionMensualProductoDataProvider(
        ConsultarLiquidacionMensualProductoCasoDeUso consultarCasoDeUso)
    {
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
    }

    /// <inheritdoc />
    public async Task<List<ReporteLiquidacionMensualProductoItemDto>> ObtenerDatosAsync(
        ReporteLiquidacionMensualProductoExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteLiquidacionMensualProductoConsultaRequest(request.FechaAnioMes);
        var respuesta = await _consultarCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);
        return respuesta.Datos;
    }
}
