using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para filtrar usuarios por compañía (idTenant) y zonificación (lugares + jerarquía).
/// Retorna usuarios que tengan los lugares enviados o lugares bajo la jerarquía de los seleccionados.
/// </summary>
public interface IFiltrarUsuariosPorCompaniaYZonificacionCasoDeUso
{
    /// <summary>
    /// Filtra usuarios por idTenant y lista de lugares; incluye usuarios con esos lugares o con lugares descendientes en la jerarquía.
    /// </summary>
    /// <param name="idTenant">IdTenant de CompaniaNegocio (compañía).</param>
    /// <param name="idLugares">Lista de IDs de lugares; se expande con sus descendientes antes de filtrar usuarios.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con lista de usuarios en formato de salida (IdUsuario, IdAffinity, Nombres, Apellidos como string/int); el adaptador solo copia a gRPC.</returns>
    Task<FiltrarUsuariosPorCompaniaYZonificacionResponse> EjecutarAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default);
}
