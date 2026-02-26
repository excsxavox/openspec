namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener el ID de un lugar y todos los IDs de sus descendientes (para filtro de ventas por lugar y sucursales hijas).
/// </summary>
public interface IObtenerIdsLugaresIncluyendoHijosCasoDeUso
{
    /// <summary>
    /// Obtiene el idLugar y todos los IDs de lugares hijos (recursivo).
    /// </summary>
    /// <param name="idLugar">ID del lugar raíz.</param>
    /// <param name="idCompania">IdTenant de CompaniaNegocio (opcional); si se envía, se valida que el lugar pertenezca a la compañía.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista con idLugar y todos los descendientes activos; vacía si el lugar no existe o no pertenece a la compañía.</returns>
    Task<IReadOnlyList<Guid>> EjecutarAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default);
}
