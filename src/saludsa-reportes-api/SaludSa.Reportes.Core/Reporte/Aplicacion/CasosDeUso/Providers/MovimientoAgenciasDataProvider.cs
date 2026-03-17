using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Movimiento de Agencias
/// </summary>
public class MovimientoAgenciasDataProvider : IReporteDataProvider<ReporteMovimientoAgenciasExportarRequest, ReporteMovimientoAgenciasItemDto>
{
    private readonly ConsultarMovimientoAgenciasCasoDeUso _consultarMovimientoAgenciasCasoDeUso;

    public string NombreReporte => "REPORTE DE MOVIMIENTO DE AGENCIAS";

    public MovimientoAgenciasDataProvider(
        ConsultarMovimientoAgenciasCasoDeUso consultarMovimientoAgenciasCasoDeUso)
    {
        _consultarMovimientoAgenciasCasoDeUso = consultarMovimientoAgenciasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarMovimientoAgenciasCasoDeUso));
    }

    public async Task<List<ReporteMovimientoAgenciasItemDto>> ObtenerDatosAsync(
        ReporteMovimientoAgenciasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: request.FechaHasta,
            Sponsors: request.Sponsors,
            FechaDesde: request.FechaDesde,  // Puede ser null
            Perfiles: request.Perfiles,
            NombreUsuario: request.NombreUsuario,
            SeleccionadoTodos: request.SeleccionadoTodos
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarMovimientoAgenciasCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}
