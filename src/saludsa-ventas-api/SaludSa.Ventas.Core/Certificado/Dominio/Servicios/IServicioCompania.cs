namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para obtener información de compañías
/// </summary>
public interface IServicioCompania
{
    /// <summary>
    /// Obtiene el nombre (RazonSocial) de una compañía por su IdTenant
    /// </summary>
    /// <param name="idTenant">IdTenant de CompaniaNegocio (viene de Interviniente.IdCompania)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Nombre de la compañía (RazonSocial) o null si no se encuentra</returns>
    Task<string?> ObtenerNombreCompaniaAsync(Guid idTenant, CancellationToken cancellationToken = default);
}
