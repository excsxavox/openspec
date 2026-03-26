namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener el catálogo de variables de certificados
/// </summary>
public interface ICatalogoCertificadosServicio
{
    /// <summary>
    /// Obtiene el catálogo completo de variables para certificados
    /// </summary>
    Task<CatalogoCompleto?> ObtenerCatalogoAsync(
        CancellationToken cancellationToken = default);
}




