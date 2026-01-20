using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Alertas - Cancelaciones por Vendedor
/// </summary>
public class AlertasCancelacionesVendedorDataProvider : IReporteDataProvider<ReporteAlertasCancelacionesVendedorExportarRequest, ReporteAlertasCancelacionesVendedorItemDto>
{
    private readonly ConsultarAlertasCancelacionesVendedorCasoDeUso _consultarCasoDeUso;

    public string NombreReporte => "REPORTE DE ALERTAS - CANCELACIONES POR VENDEDOR";

    public AlertasCancelacionesVendedorDataProvider(
        ConsultarAlertasCancelacionesVendedorCasoDeUso consultarCasoDeUso)
    {
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
    }

    public async Task<List<ReporteAlertasCancelacionesVendedorItemDto>> ObtenerDatosAsync(
        ReporteAlertasCancelacionesVendedorExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: request.TipoReporte,
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,  // Puede ser null
            Sponsors: request.Sponsors,
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes,
            Vendedores: request.Vendedores
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

