using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Requerimientos
/// </summary>
public class ReporteRequerimientosDataProvider : IReporteDataProvider<ReporteRequerimientosExportarRequest, ReporteRequerimientosItemDto>
{
    private readonly ConsultarRequerimientosCasoDeUso _consultarRequerimientosCasoDeUso;

    public string NombreReporte => "REPORTE DE REQUERIMIENTOS";

    /// <summary>
    /// Inicializa el proveedor con el caso de uso de consultar requerimientos.
    /// </summary>
    public ReporteRequerimientosDataProvider(
        ConsultarRequerimientosCasoDeUso consultarRequerimientosCasoDeUso)
    {
        _consultarRequerimientosCasoDeUso = consultarRequerimientosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarRequerimientosCasoDeUso));
    }

    public async Task<List<ReporteRequerimientosItemDto>> ObtenerDatosAsync(
        ReporteRequerimientosExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteRequerimientosConsultaRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,
            Estados: request.Estados,
            TiposSolicitud: request.TiposSolicitud,
            Sponsors: request.Sponsors,
            NombreOIdentificacionSolicitante: request.NombreOIdentificacionSolicitante
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarRequerimientosCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}
