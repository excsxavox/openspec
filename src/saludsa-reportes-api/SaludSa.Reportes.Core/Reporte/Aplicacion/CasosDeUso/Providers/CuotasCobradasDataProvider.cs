using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Cuotas Cobradas
/// </summary>
public class CuotasCobradasDataProvider : IReporteDataProvider<ReporteCuotasCobradasExportarRequest, ReporteCuotasCobradasItemDto>
{
    private readonly ConsultarCuotasCobradasCasoDeUso _consultarCuotasCobradasCasoDeUso;

    public string NombreReporte => "REPORTE DE CUOTAS COBRADAS";

    public CuotasCobradasDataProvider(
        ConsultarCuotasCobradasCasoDeUso consultarCuotasCobradasCasoDeUso)
    {
        _consultarCuotasCobradasCasoDeUso = consultarCuotasCobradasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCuotasCobradasCasoDeUso));
    }

    public async Task<List<ReporteCuotasCobradasItemDto>> ObtenerDatosAsync(
        ReporteCuotasCobradasExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteCuotasCobradasConsultaRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,  // Puede ser null
            Sponsors: request.Sponsors,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes,
            Zonificaciones: request.Zonificaciones,
            SeleccionadoTodos: request.SeleccionadoTodos
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarCuotasCobradasCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

