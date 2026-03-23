using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para el reporte Detalle de Pagos Grupales (exportación a Excel).
/// El caso de uso usa solo <see cref="ReporteDetallePagosConsultaRequest.FechaDesde"/> (normalizado al día 1 del mes indicado).
/// </summary>
public class DetallePagosGrupalesDataProvider : IReporteDataProvider<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>
{
    private readonly ConsultarDetallePagosGrupalesCasoDeUso _consultarDetallePagosGrupalesCasoDeUso;

    /// <summary>
    /// Nombre del reporte para cabeceras y auditoría.
    /// </summary>
    public string NombreReporte => "REPORTE DE DETALLE DE PAGOS GRUPALES";

    /// <summary>
    /// Inicializa el proveedor con el caso de uso de consulta grupales.
    /// </summary>
    /// <param name="consultarDetallePagosGrupalesCasoDeUso">Caso de uso de consulta sin paginación para exportación</param>
    public DetallePagosGrupalesDataProvider(
        ConsultarDetallePagosGrupalesCasoDeUso consultarDetallePagosGrupalesCasoDeUso)
    {
        _consultarDetallePagosGrupalesCasoDeUso = consultarDetallePagosGrupalesCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarDetallePagosGrupalesCasoDeUso));
    }

    /// <inheritdoc />
    public async Task<List<ReporteDetallePagosGrupalesItemDto>> ObtenerDatosAsync(
        ReporteDetallePagosExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteDetallePagosConsultaRequest(
            request.FechaHasta,
            request.FechaDesde,
            request.TipoReporte,
            request.Sponsors,
            request.Perfiles,
            request.NombreUsuario,
            request.SeleccionadoTodos,
            request.Zona,
            request.Sucursal,
            request.Agencia,
            request.GruposProducto,
            request.Productos,
            request.Planes)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarDetallePagosGrupalesCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}
