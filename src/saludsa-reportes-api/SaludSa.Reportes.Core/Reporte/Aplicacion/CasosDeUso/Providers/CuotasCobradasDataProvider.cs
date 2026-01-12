using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Cuotas Cobradas
/// </summary>
public class CuotasCobradasDataProvider : IReporteDataProvider<ReporteCuotasCobradasExportarRequest, ReporteCuotasCobradasItemDto>
{
    private readonly ConsultarCuotasCobradasCasoDeUso _consultarCuotasCobradasCasoDeUso;
    private readonly ILogger<CuotasCobradasDataProvider> _logger;

    public string NombreReporte => "REPORTE DE CUOTAS COBRADAS";

    public CuotasCobradasDataProvider(
        ConsultarCuotasCobradasCasoDeUso consultarCuotasCobradasCasoDeUso,
        ILogger<CuotasCobradasDataProvider> logger)
    {
        _consultarCuotasCobradasCasoDeUso = consultarCuotasCobradasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCuotasCobradasCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteCuotasCobradasItemDto>> ObtenerDatosAsync(
        ReporteCuotasCobradasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteCuotasCobradasConsultaRequest(
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta,
            Sponsors: request.Sponsors,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes,
            Zonificaciones: request.Zonificaciones
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarCuotasCobradasCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

