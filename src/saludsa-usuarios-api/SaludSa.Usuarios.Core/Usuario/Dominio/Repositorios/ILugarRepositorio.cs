using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad Lugar
/// </summary>
public interface ILugarRepositorio
{
    /// <summary>
    /// Obtiene un lugar por su ID
    /// </summary>
    Task<Lugar?> ObtenerPorIdAsync(Guid idLugar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe un lugar con el ID especificado y está activo
    /// </summary>
    Task<bool> ExisteYEstaActivoAsync(Guid idLugar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si varios lugares existen y están activos
    /// </summary>
    Task<bool> ExistenYEstanActivosAsync(List<Guid> idLugares, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los lugares de un tenant (relación de negocio)
    /// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
    /// </summary>
    Task<List<Lugar>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los lugares hijos de un lugar padre
    /// </summary>
    Task<List<Lugar>> ObtenerHijosAsync(Guid idLugarPadre, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los lugares raíz de un tenant (relación de negocio) (sin padre)
    /// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
    /// </summary>
    Task<List<Lugar>> ObtenerRaicesPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los lugares por zona
    /// </summary>
    Task<List<Lugar>> ObtenerPorZonaAsync(Guid idZona, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los IDs de lugares activos cuya zona está en la lista dada y opcionalmente por compañía (ej. "hijos" de la zonificación: Agencias bajo Región/Zona).
    /// </summary>
    /// <param name="idsZonas">Zonas visibles del usuario (su zona + zonas hijas en la jerarquía).</param>
    /// <param name="idCompania">Opcional: filtrar por compañía del usuario para no mezclar tenants.</param>
    Task<List<Guid>> ObtenerIdsPorZonasAsync(IReadOnlyList<Guid> idsZonas, Guid? idCompania = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un lugar por su IdAffinity
    /// </summary>
    Task<Lugar?> ObtenerPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);
}

