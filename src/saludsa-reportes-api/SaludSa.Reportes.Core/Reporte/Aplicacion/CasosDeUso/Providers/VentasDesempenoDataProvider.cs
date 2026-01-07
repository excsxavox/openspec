using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Ventas y Desempeño
/// </summary>
public class VentasDesempenoDataProvider : IReporteDataProvider<ReporteVentasDesempenoExportarRequest, ReporteVentasDesempenoItemDto>
{
    private readonly ConsultarVentasDesempenoCasoDeUso _consultarVentasDesempenoCasoDeUso;
    private readonly ILogger<VentasDesempenoDataProvider> _logger;

    public string NombreReporte => "REPORTE DE VENTAS Y DESEMPEÑO";

    public VentasDesempenoDataProvider(
        ConsultarVentasDesempenoCasoDeUso consultarVentasDesempenoCasoDeUso,
        ILogger<VentasDesempenoDataProvider> logger)
    {
        _consultarVentasDesempenoCasoDeUso = consultarVentasDesempenoCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasDesempenoCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteVentasDesempenoItemDto>> ObtenerDatosAsync(
        ReporteVentasDesempenoExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteVentasDesempenoConsultaRequest(
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta,
            Productos: request.Productos,
            Planes: request.Planes,
            Sponsors: request.Sponsors,
            Vendedores: request.Vendedores
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarVentasDesempenoCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

