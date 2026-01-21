using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto (interfaz) para el caso de uso de obtener negocios por rol
/// </summary>
public interface IObtenerNegociosPorRolCasoDeUso
{
    /// <summary>
    /// Obtiene las relaciones de negocio activas filtradas por ID de código de rol
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <param name="idTenant">IdTenant del usuario autenticado (obtenido del token JWT)</param>
    /// <param name="idCodigoRol">ID del código de rol para filtrar las relaciones de negocio</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones de negocio activas para el rol especificado con información de compañía</returns>
    Task<List<CompaniaNegocioConCompaniaDto>> EjecutarAsync(
        Guid idTenant,
        Guid idCodigoRol,
        CancellationToken cancellationToken = default);
}
