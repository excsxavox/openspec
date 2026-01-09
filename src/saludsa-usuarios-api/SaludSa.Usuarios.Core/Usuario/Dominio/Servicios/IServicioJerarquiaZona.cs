using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para construir jerarquía de zonas usando el patrón Composite
/// </summary>
public interface IServicioJerarquiaZona
{
    /// <summary>
    /// Construye la jerarquía completa de zonas de un tenant (relación de negocio)
    /// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
    /// </summary>
    /// <param name="idCompania">ID del tenant (IdTenant de CompaniaNegocio)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes de zona (raíces) con sus jerarquías</returns>
    Task<List<IZonaComponente>> ConstruirJerarquiaPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Construye la jerarquía desde una zona raíz específica
    /// </summary>
    /// <param name="idZonaRaiz">ID de la zona raíz</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Componente de zona con su jerarquía</returns>
    Task<IZonaComponente> ConstruirJerarquiaDesdeZonaAsync(Guid idZonaRaiz, CancellationToken cancellationToken = default);
}

