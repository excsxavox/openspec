namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener un usuario por su IdAffinity (vendedor/asesor).
/// Se usa para resolver nombres de vendedores en reportes.
/// </summary>
public interface IObtenerUsuarioPorIdAffinityCasoDeUso
{
    /// <summary>
    /// Obtiene un usuario por su IdAffinity.
    /// </summary>
    /// <param name="idAffinity">IdAffinity del usuario (vendedor/asesor).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Usuario encontrado o null si no existe.</returns>
    Task<Dominio.Entidades.Usuario?> EjecutarAsync(int idAffinity, CancellationToken cancellationToken = default);
}
