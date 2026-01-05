using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Cancelaciones
/// </summary>
public class ReporteCancelacionesDataProvider : IReporteDataProvider<ReporteCancelacionesExportarRequest, ReporteCancelacionesItemDto>
{
    private readonly ConsultarCancelacionesCasoDeUso _consultarCancelacionesCasoDeUso;
    private readonly ILogger<ReporteCancelacionesDataProvider> _logger;

    public string NombreReporte => "REPORTE DE CANCELACIONES";

    public ReporteCancelacionesDataProvider(
        ConsultarCancelacionesCasoDeUso consultarCancelacionesCasoDeUso,
        ILogger<ReporteCancelacionesDataProvider> logger)
    {
        _consultarCancelacionesCasoDeUso = consultarCancelacionesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCancelacionesCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteCancelacionesItemDto>> ObtenerDatosAsync(
        ReporteCancelacionesExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteCancelacionesConsultaRequest(
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes,
            Sponsors: request.Sponsors,
            Vendedores: request.Vendedores,
            TipoReporte: request.TipoReporte
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarCancelacionesCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

