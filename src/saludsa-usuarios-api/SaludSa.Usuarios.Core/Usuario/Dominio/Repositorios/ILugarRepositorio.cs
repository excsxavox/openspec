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
    /// Obtiene un lugar por su IdAffinity
    /// </summary>
    Task<Lugar?> ObtenerPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);
}

