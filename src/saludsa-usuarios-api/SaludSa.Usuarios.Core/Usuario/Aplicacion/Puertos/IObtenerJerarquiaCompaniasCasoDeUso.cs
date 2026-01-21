using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto (interfaz) para el caso de uso de obtener jerarquía de compañías
/// </summary>
public interface IObtenerJerarquiaCompaniasCasoDeUso
{
    /// <summary>
    /// Obtiene todas las compañías de la jerarquía desde el IdTenant del usuario autenticado
    /// </summary>
    /// <param name="idTenant">IdTenant del usuario autenticado (obtenido del token JWT)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de todas las compañías de la jerarquía</returns>
    Task<List<CompaniaItemDto>> EjecutarAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default);
}
