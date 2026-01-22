using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Siniestros
/// </summary>
public class ReporteSiniestrosDataProvider : IReporteDataProvider<ReporteSiniestrosExportarRequest, ReporteSiniestrosItemDto>
{
    private readonly ConsultarSiniestrosCasoDeUso _consultarSiniestrosCasoDeUso;
    private readonly ILogger<ReporteSiniestrosDataProvider> _logger;

    public string NombreReporte => "REPORTE DE SINIESTROS";

    public ReporteSiniestrosDataProvider(
        ConsultarSiniestrosCasoDeUso consultarSiniestrosCasoDeUso,
        ILogger<ReporteSiniestrosDataProvider> logger)
    {
        _consultarSiniestrosCasoDeUso = consultarSiniestrosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarSiniestrosCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteSiniestrosItemDto>> ObtenerDatosAsync(
        ReporteSiniestrosExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteSiniestrosConsultaRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,
            Sponsors: request.Sponsors,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes,
            IdentificacionTitular: request.IdentificacionTitular,
            NombreTitular: request.NombreTitular,
            GrupoEstado: request.GrupoEstado,
            Transaccion: request.Transaccion,
            EstadoTransaccion: request.EstadoTransaccion
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarSiniestrosCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}
