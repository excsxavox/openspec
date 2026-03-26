using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad JerarquiaZona
/// </summary>
public interface IJerarquiaZonaRepositorio
{
    /// <summary>
    /// Obtiene una zona por su ID
    /// </summary>
    Task<JerarquiaZona?> ObtenerPorIdAsync(Guid idZona, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe una zona con el ID especificado y está activa
    /// </summary>
    Task<bool> ExisteYEstaActivaAsync(Guid idZona, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las zonas de un tenant (relación de negocio)
    /// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
    /// </summary>
    Task<List<JerarquiaZona>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las zonas hijas de una zona padre
    /// </summary>
    Task<List<JerarquiaZona>> ObtenerHijosAsync(Guid idZonaPadre, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las zonas raíz de un tenant (relación de negocio) (sin padre)
    /// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
    /// </summary>
    Task<List<JerarquiaZona>> ObtenerRaicesPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una zona por su IdAffinity.
    /// </summary>
    Task<JerarquiaZona?> ObtenerPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);
}

