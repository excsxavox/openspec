using Reportes.Aplicacion.DTOs;

namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtención del embed token de Power BI.
/// </summary>
public interface IObtenerEmbedTokenPowerBiCasoDeUso
{
    /// <summary>
    /// Genera el embed token para el reporte indicado por su clave de configuración.
    /// </summary>
    /// <param name="reporteKey">
    /// Clave del reporte en PowerBi:Reportes.
    /// Valores válidos: adm_indicadores, grc_indicadores, ven_indicadores.
    /// </param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>DTO con los datos de embed listos para el cliente.</returns>
    Task<PowerBiEmbedDto> EjecutarAsync(string reporteKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera la página HTML con el reporte Power BI embebido.
    /// </summary>
    /// <param name="dto">DTO con los datos de embed.</param>
    /// <returns>HTML completo listo para servir al navegador.</returns>
    string GenerarPaginaHtml(PowerBiEmbedDto dto);
}
