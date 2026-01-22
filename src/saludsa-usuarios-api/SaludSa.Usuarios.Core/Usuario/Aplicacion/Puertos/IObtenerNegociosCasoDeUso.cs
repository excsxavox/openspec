using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto (interfaz) para el caso de uso de obtener negocios con filtros opcionales
/// </summary>
public interface IObtenerNegociosCasoDeUso
{
    /// <summary>
    /// Obtiene las relaciones de negocio activas con filtros opcionales (rol y Affinity)
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <param name="idTenant">IdTenant del usuario autenticado (obtenido del token JWT)</param>
    /// <param name="idCodigoRol">Filtro opcional por ID de código de rol</param>
    /// <param name="idAffinity">Filtro opcional por ID de Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones de negocio activas con información de compañía</returns>
    Task<List<CompaniaNegocioConCompaniaDto>> EjecutarAsync(
        Guid idTenant,
        Guid? idCodigoRol = null,
        int? idAffinity = null,
        CancellationToken cancellationToken = default);
}
