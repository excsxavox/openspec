namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Servicio para obtener nombre y logo del sponsor para el reporte Excel.
/// Cuando el sponsorId es un GUID (idCompania/IdTenant), obtiene nombre y LogoUrl por gRPC y descarga la imagen desde la URL del blob.
/// </summary>
public interface IObtenerDatosSponsorParaReporteServicio
{
    /// <summary>
    /// Obtiene el nombre de la compañía y los bytes del logo (imagen descargada desde LogoUrl cuando aplica).
    /// </summary>
    /// <param name="sponsorId">ID del sponsor (GUID idCompania/IdTenant o identificador numérico).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Tupla (NombreCompania, LogoBytes). Ambos pueden ser null si no se encuentra o no hay logo.</returns>
    Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerNombreYLogoAsync(string? sponsorId, CancellationToken cancellationToken = default);
}
