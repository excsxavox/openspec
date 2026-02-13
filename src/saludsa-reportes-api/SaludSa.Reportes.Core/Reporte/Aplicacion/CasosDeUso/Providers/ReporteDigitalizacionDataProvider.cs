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

    public async Task<List<ReporteDigitalizacionItemDto>> ObtenerDatosAsync(
        ReporteDigitalizacionExportarRequest request,
        CancellationToken cancellationToken = default)
    {
        var consultaRequest = new ReporteDigitalizacionConsultaRequest(
            FechaHasta: request.FechaHasta,
            FechaDesde: request.FechaDesde,
            Productos: request.Productos,
            Planes: request.Planes,
            Sponsors: request.Sponsors,
            Estado: request.Estado
        )
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };

        var respuesta = await _consultarDigitalizacionCasoDeUso.EjecutarAsync(
            consultaRequest,
            pagina: null,
            tamanoPagina: null,
            cancellationToken);

        return respuesta.Datos;
    }
}
