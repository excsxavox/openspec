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
    private const string NombreReporteSiniestros = "REPORTE DE SINIESTROS";

    private readonly ConsultarSiniestrosCasoDeUso _consultarSiniestrosCasoDeUso;

    public string NombreReporte => NombreReporteSiniestros;

    public ReporteSiniestrosDataProvider(
        ConsultarSiniestrosCasoDeUso consultarSiniestrosCasoDeUso)
    {
        _consultarSiniestrosCasoDeUso = consultarSiniestrosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarSiniestrosCasoDeUso));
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
            EstadoSiniestro: request.EstadoSiniestro,
            GrupoEstado: request.GrupoEstado,
            Transaccion: request.Transaccion,
            SeleccionadoTodos: request.SeleccionadoTodos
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
