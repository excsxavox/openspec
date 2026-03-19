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

    public string NombreReporte => "REPORTE DE VENTAS";

    public ReporteVentasDataProvider(
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso)
    {
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
    }

    public async Task<List<ReporteVentasItemDto>> ObtenerDatosAsync(
        ReporteVentasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        // ReporteVentasExportarRequest hereda de ReporteVentasConsultaRequest (mismos filtros)
        var respuesta = await _consultarVentasCasoDeUso.EjecutarAsync(
            request,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

