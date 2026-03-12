namespace Reportes.Aplicacion.DTOs;

/// <summary>
/// DTO de respuesta con los datos necesarios para embeber un reporte de Power BI en el frontend.
/// </summary>
public class PowerBiEmbedDto
{
    /// <summary>URL de embed generada por Power BI para este reporte.</summary>
    public string EmbedUrl { get; init; } = string.Empty;

    /// <summary>Token de embed temporal. Expira según <see cref="Expiration"/>.</summary>
    public string EmbedToken { get; init; } = string.Empty;

    /// <summary>GUID del reporte en Power BI / Fabric.</summary>
    public string ReportId { get; init; } = string.Empty;

    /// <summary>Fecha y hora UTC en que expira el embed token.</summary>
    public DateTime Expiration { get; init; }

    /// <summary>URL directa para visualizar el reporte en el navegador sin necesidad de token adicional.</summary>
    public string? ViewUrl { get; init; }
}
