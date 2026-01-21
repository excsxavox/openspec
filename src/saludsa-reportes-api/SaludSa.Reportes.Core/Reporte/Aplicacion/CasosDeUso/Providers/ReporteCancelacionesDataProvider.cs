using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Cancelaciones
/// </summary>
public class ReporteCancelacionesDataProvider : IReporteDataProvider<ReporteCancelacionesExportarRequest, ReporteCancelacionesItemDto>
{
    private readonly ConsultarCancelacionesCasoDeUso _consultarCancelacionesCasoDeUso;

    public string NombreReporte => "REPORTE DE CANCELACIONES";

    public ReporteCancelacionesDataProvider(
        ConsultarCancelacionesCasoDeUso consultarCancelacionesCasoDeUso)
    {
        _consultarCancelacionesCasoDeUso = consultarCancelacionesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCancelacionesCasoDeUso));
    }

    public async Task<List<ReporteCancelacionesItemDto>> ObtenerDatosAsync(
        ReporteCancelacionesExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteCancelacionesConsultaRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,  // Puede ser null
            GruposProducto: request.GruposProducto,
            Productos: request.Productos,
            Planes: request.Planes,
            Sponsors: request.Sponsors,
            Vendedores: request.Vendedores,
            TipoCancelacion: request.TipoCancelacion  // Campo renombrado para evitar conflicto
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarCancelacionesCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}

