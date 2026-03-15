using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Proveedor de datos para Reporte de Digitalización
/// </summary>
public class ReporteDigitalizacionDataProvider : IReporteDataProvider<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>
{
    private readonly ConsultarDigitalizacionCasoDeUso _consultarDigitalizacionCasoDeUso;

    public string NombreReporte => "REPORTE DE DIGITALIZACIÓN";

    /// <summary>
    /// Inicializa el proveedor con el caso de uso de consultar digitalización.
    /// </summary>
    public ReporteDigitalizacionDataProvider(
        ConsultarDigitalizacionCasoDeUso consultarDigitalizacionCasoDeUso)
    {
        _consultarDigitalizacionCasoDeUso = consultarDigitalizacionCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDigitalizacionCasoDeUso));
    }

    /// <summary>
    /// Obtiene los datos del reporte de digitalización para exportación
    /// </summary>
    /// <param name="request">Request con los filtros de exportación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de items de digitalización</returns>
    public async Task<List<ReporteDigitalizacionItemDto>> ObtenerDatosAsync(
        ReporteDigitalizacionExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var filtrosDinamicos = ConsultarDigitalizacionCasoDeUso.ConsolidarZonificacionEnFiltrosDinamicos(request);

        var consultaRequest = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,
            Productos: request.Productos,
            Planes: request.Planes,
            Sponsors: request.Sponsors,
            Estado: request.Estado,
            IdentificacionTitular: request.IdentificacionTitular,
            Documentos: request.Documentos,
            GruposProducto: request.GruposProducto,
            SeleccionadoTodos: request.SeleccionadoTodos
        )
        {
            FiltrosDinamicos = filtrosDinamicos
        };

        var respuesta = await _consultarDigitalizacionCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}
