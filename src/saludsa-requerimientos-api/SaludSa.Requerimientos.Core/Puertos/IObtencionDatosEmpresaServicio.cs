namespace SaludSa.Requerimientos.Core.Puertos;

/// <summary>
/// Puerto de salida para obtener datos de empresa (IdAffinity)
/// </summary>
public interface IObtencionDatosEmpresaServicio
{
    /// <summary>
    /// Obtiene el IdAffinity (IdEmpresa) desde CompaniaNegocio usando el IdTenant
    /// </summary>
    /// <param name="idTenant">IdTenant de CompaniaNegocio (viene del token JWT)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>IdAffinity de la compañía</returns>
    /// <exception cref="InvalidOperationException">Si no se encuentra el IdAffinity para el IdTenant</exception>
    Task<int> ObtenerIdAffinityAsync(Guid idTenant, CancellationToken cancellationToken = default);
}
