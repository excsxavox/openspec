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
    private readonly ILogger<MovimientoAgenciasDataProvider> _logger;

    public string NombreReporte => "REPORTE DE MOVIMIENTO DE AGENCIAS";

    public MovimientoAgenciasDataProvider(
        ConsultarMovimientoAgenciasCasoDeUso consultarMovimientoAgenciasCasoDeUso,
        ILogger<MovimientoAgenciasDataProvider> logger)
    {
        _consultarMovimientoAgenciasCasoDeUso = consultarMovimientoAgenciasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarMovimientoAgenciasCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteMovimientoAgenciasItemDto>> ObtenerDatosAsync(
        ReporteMovimientoAgenciasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteMovimientoAgenciasConsultaRequest(
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta,
            Sponsors: request.Sponsors,
            Perfiles: request.Perfiles,
            NombreUsuario: request.NombreUsuario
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
