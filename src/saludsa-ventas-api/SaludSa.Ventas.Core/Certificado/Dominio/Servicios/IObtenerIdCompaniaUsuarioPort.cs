namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Puerto para obtener el IdCompania (IdTenant) del usuario actual desde el contexto de la petición.
/// La implementación suele resolverlo desde el token (claims) en el controlador/API.
/// </summary>
public interface IObtenerIdCompaniaUsuarioPort
{
    /// <summary>
    /// Obtiene el IdCompania del usuario actual (p. ej. desde el token).
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>IdCompania si está disponible; null en caso contrario.</returns>
    Task<Guid?> ObtenerAsync(CancellationToken cancellationToken = default);
}
