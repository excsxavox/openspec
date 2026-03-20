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

    public string NombreReporte => "REPORTE DE VENTAS Y DESEMPEÑO";

    public VentasDesempenoDataProvider(
        ConsultarVentasDesempenoCasoDeUso consultarVentasDesempenoCasoDeUso)
    {
        _consultarVentasDesempenoCasoDeUso = consultarVentasDesempenoCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasDesempenoCasoDeUso));
    }

    public async Task<List<ReporteVentasDesempenoItemDto>> ObtenerDatosAsync(
        ReporteVentasDesempenoExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteVentasDesempenoConsultaRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,
            Productos: request.Productos,
            Planes: request.Planes,
            Sponsors: request.Sponsors,
            Vendedores: request.Vendedores,
            GruposProducto: request.GruposProducto,
            Zonificaciones: request.Zonificaciones,
            SeleccionadoTodos: request.SeleccionadoTodos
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

