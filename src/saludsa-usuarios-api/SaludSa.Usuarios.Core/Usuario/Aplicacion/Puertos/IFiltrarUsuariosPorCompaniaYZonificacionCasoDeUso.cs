using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para expandir lugares con sus hijos en la jerarquía.
/// Recibe una lista de IDs de lugar y retorna esos IDs más todos los descendientes (para filtrar ventas por lugar).
/// </summary>
public interface IFiltrarUsuariosPorCompaniaYZonificacionCasoDeUso
{
    /// <summary>
    /// Expande la lista de lugares con todos sus descendientes en la jerarquía (idTenant para contexto).
    /// </summary>
    /// <param name="idTenant">IdTenant de CompaniaNegocio (compañía).</param>
    /// <param name="idLugares">Lista de IDs de lugares raíz; se expande con sus descendientes.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con lista de IDs de lugares (los enviados más sus hijos).</returns>
    Task<FiltrarUsuariosPorCompaniaYZonificacionResponse> EjecutarAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default);
}
