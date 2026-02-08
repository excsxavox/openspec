namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Servicio para obtener el nombre del sponsor a partir del ID (ej. idcompania / sponsorId).
/// </summary>
public interface INombreSponsorServicio
{
    /// <summary>
    /// Obtiene el nombre del sponsor por su ID.
    /// </summary>
    /// <param name="sponsorId">ID del sponsor (idcompania).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre del sponsor o null si no se encuentra.</returns>
    Task<string?> ObtenerNombrePorIdAsync(string? sponsorId, CancellationToken cancellationToken = default);
}
