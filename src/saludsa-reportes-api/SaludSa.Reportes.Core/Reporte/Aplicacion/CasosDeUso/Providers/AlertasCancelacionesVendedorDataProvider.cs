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
    private readonly ILogger<AlertasCancelacionesVendedorDataProvider> _logger;

    public string NombreReporte => "REPORTE DE ALERTAS - CANCELACIONES POR VENDEDOR";

    public AlertasCancelacionesVendedorDataProvider(
        ConsultarAlertasCancelacionesVendedorCasoDeUso consultarCasoDeUso,
        ILogger<AlertasCancelacionesVendedorDataProvider> logger)
    {
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<ReporteAlertasCancelacionesVendedorItemDto>> ObtenerDatosAsync(
        ReporteAlertasCancelacionesVendedorExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            FechaDesde: request.FechaDesde,
            FechaHasta: request.FechaHasta,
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

