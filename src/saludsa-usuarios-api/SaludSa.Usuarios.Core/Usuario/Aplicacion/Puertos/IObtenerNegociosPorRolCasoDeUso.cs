using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto (interfaz) para el caso de uso de obtener negocios por rol
/// </summary>
public interface IObtenerNegociosPorRolCasoDeUso
{
    /// <summary>
    /// Obtiene las relaciones de negocio activas filtradas por ID de código de rol con paginación
    /// Solo retorna las relaciones de negocio que pertenecen a la jerarquía del usuario autenticado
    /// </summary>
    /// <param name="idTenant">IdTenant del usuario autenticado (obtenido del token JWT)</param>
    /// <param name="solicitud">Solicitud con parámetros de filtro y paginación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta paginada de relaciones de negocio activas para el rol especificado con información de compañía</returns>
    Task<NegociosPorRolPaginadosRespuesta> EjecutarAsync(
        Guid idTenant,
        ListarNegociosPorRolSolicitud solicitud,
        CancellationToken cancellationToken = default);
}
