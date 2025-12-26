using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Ventas
/// </summary>
public class ReporteVentasDataProvider : IReporteDataProvider<ReporteVentasExportarRequest, ReporteVentasItemDto>
{
    private readonly ConsultarVentasCasoDeUso _consultarVentasCasoDeUso;
    private readonly ILogger<ReporteVentasDataProvider> _logger;

    public string NombreReporte => "REPORTE DE VENTAS";

    public ReporteVentasDataProvider(
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso,
        ILogger<ReporteVentasDataProvider> logger)
    {
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteVentasItemDto>> ObtenerDatosAsync(
        ReporteVentasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Obteniendo datos para exportación de Reporte de Ventas");

        // Convertir ReporteVentasExportarRequest a ReporteVentasConsultaRequest
        var consultaRequest = new ReporteVentasConsultaRequest(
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

        // Ejecutar consulta SIN paginación (para exportación)
        var respuesta = await _consultarVentasCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        var datos = respuesta.Datos;
        _logger.LogInformation("Datos obtenidos para exportación: {Count} registros", datos.Count);

        return datos;
    }
}

