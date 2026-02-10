namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Servicio para obtener nombre y logo del sponsor para el reporte Excel.
/// Obtiene la LogoUrl desde la tabla Compania mediante gRPC (usuarios-api).
/// Obtiene la imagen desde Azure Blob Storage usando el gRPC de digitalización (digitalizacion-api).
/// </summary>
public interface IObtenerDatosSponsorParaReporteServicio
{
    /// <summary>
    /// Obtiene el nombre de la compañía y los bytes del logo.
    /// La LogoUrl se obtiene desde la tabla Compania vía gRPC, y luego se usa esa URL para obtener
    /// la imagen desde Azure Blob Storage mediante el gRPC de digitalización.
    /// </summary>
    /// <param name="sponsorId">ID del sponsor (GUID idCompania/IdTenant o identificador numérico).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Tupla (NombreCompania, LogoBytes). Ambos pueden ser null si no se encuentra o no hay logo.</returns>
    Task<(string? NombreCompania, byte[]? LogoBytes)> ObtenerNombreYLogoAsync(string? sponsorId, CancellationToken cancellationToken = default);
}
