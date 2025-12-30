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
}

