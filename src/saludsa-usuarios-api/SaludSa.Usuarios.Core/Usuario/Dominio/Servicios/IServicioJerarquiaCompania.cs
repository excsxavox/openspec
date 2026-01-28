using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para construir la jerarquía de compañías usando el patrón Composite
/// </summary>
public interface IServicioJerarquiaCompania
{
    /// <summary>
    /// Construye la jerarquía de compañías desde un tenant raíz hacia abajo
    /// </summary>
    /// <param name="idCompaniaRaiz">ID del tenant raíz (IdTenant de CompaniaNegocio)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Componente Composite con la jerarquía completa</returns>
    Task<ICompaniaComponente> ConstruirJerarquiaAsync(Guid idCompaniaRaiz, CancellationToken cancellationToken = default);
}

