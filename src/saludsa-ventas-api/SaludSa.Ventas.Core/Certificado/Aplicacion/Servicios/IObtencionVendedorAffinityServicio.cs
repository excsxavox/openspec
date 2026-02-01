namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener el ID del vendedor de Affinity con fallback
/// </summary>
public interface IObtencionVendedorAffinityServicio
{
    /// <summary>
    /// Obtiene el ID del vendedor de Affinity, usando un valor de fallback si no está disponible
    /// </summary>
    Task<int> ObtenerVendedorIdAffinityConFallbackAsync(CancellationToken cancellationToken = default);
}
