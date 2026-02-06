namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener datos de empresa (IdAffinity)
/// </summary>
public interface IObtencionDatosEmpresaServicio
{
    /// <summary>
    /// Obtiene el IdEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
    /// </summary>
    Task<int?> ObtenerIdEmpresaDesdeCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el IdEmpresa con valor por defecto si no se puede obtener
    /// </summary>
    Task<int> ObtenerIdEmpresaConFallbackAsync(Guid idCompania, Guid idVentas, CancellationToken cancellationToken = default);
}
