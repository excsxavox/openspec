using Reportes.Aplicacion.DTOs;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida para obtener los datos de embed de un reporte Power BI.
/// </summary>
public interface IPowerBiEmbedServicio
{
    /// <summary>
    /// Genera el embed token y la URL para incrustar el reporte indicado.
    /// </summary>
    /// <param name="reporteKey">
    /// Clave del reporte según la configuración PowerBi:Reportes.
    /// Valores válidos: adm_indicadores, grc_indicadores, ven_indicadores.
    /// </param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>DTO con EmbedUrl, EmbedToken, ReportId y Expiration.</returns>
    Task<PowerBiEmbedDto> ObtenerEmbedAsync(string reporteKey, CancellationToken cancellationToken = default);
}
