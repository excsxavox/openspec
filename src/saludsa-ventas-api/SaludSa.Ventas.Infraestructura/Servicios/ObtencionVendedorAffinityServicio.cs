using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para obtener el ID del vendedor de Affinity con fallback
/// </summary>
public class ObtencionVendedorAffinityServicio : IObtencionVendedorAffinityServicio
{
    public async Task<int> ObtenerVendedorIdAffinityConFallbackAsync(CancellationToken cancellationToken = default)
    {
        var vendedorIdAffinityNullable = await ObtenerIdAffinityVendedorAsync();
        
        if (!vendedorIdAffinityNullable.HasValue)
        {
            return ValoresAdicionales.VendedorIdAffinityFallback;
        }

        return vendedorIdAffinityNullable.Value;
    }

    private static Task<int?> ObtenerIdAffinityVendedorAsync()
    {
        // Por ahora retorna null para usar el fallback
        // La lógica real se implementará cuando se tenga acceso al catálogo de vendedores
        return Task.FromResult<int?>(null);
    }
}
