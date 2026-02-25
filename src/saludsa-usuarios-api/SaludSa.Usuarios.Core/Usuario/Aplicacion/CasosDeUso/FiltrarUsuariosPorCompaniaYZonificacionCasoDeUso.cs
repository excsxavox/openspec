using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que filtra usuarios por compañía (idTenant) y zonificación (lugares + jerarquía).
/// Expande la lista de lugares con todos sus descendientes y retorna usuarios que tengan al menos un lugar en esa lista.
/// </summary>
public class FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso : IFiltrarUsuariosPorCompaniaYZonificacionCasoDeUso
{
    private readonly IObtenerIdsLugaresIncluyendoHijosCasoDeUso _obtenerIdsLugaresIncluyendoHijosCasoDeUso;
    private readonly IUsuarioRepositorio _usuarioRepositorio;

    /// <summary>
    /// Inicializa el caso de uso con el caso de uso de jerarquía de lugares y el repositorio de usuarios.
    /// </summary>
    /// <param name="obtenerIdsLugaresIncluyendoHijosCasoDeUso">Caso de uso para obtener lugar y sus descendientes.</param>
    /// <param name="usuarioRepositorio">Repositorio de usuarios para filtrar por compañía y lugares.</param>
    public FiltrarUsuariosPorCompaniaYZonificacionCasoDeUso(
        IObtenerIdsLugaresIncluyendoHijosCasoDeUso obtenerIdsLugaresIncluyendoHijosCasoDeUso,
        IUsuarioRepositorio usuarioRepositorio)
    {
        _obtenerIdsLugaresIncluyendoHijosCasoDeUso = obtenerIdsLugaresIncluyendoHijosCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerIdsLugaresIncluyendoHijosCasoDeUso));
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
    }

    /// <inheritdoc />
    public async Task<FiltrarUsuariosPorCompaniaYZonificacionResponse> EjecutarAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default)
    {
        if (idTenant == Guid.Empty)
        {
            return new FiltrarUsuariosPorCompaniaYZonificacionResponse(Usuarios: Array.Empty<UsuarioJerarquiaItemResponse>());
        }

        if (idLugares == null || idLugares.Count == 0)
        {
            return new FiltrarUsuariosPorCompaniaYZonificacionResponse(Usuarios: Array.Empty<UsuarioJerarquiaItemResponse>());
        }

        var idsLugaresExpandidos = new HashSet<Guid>();
        foreach (var idLugar in idLugares)
        {
            if (idLugar == Guid.Empty)
            {
                continue;
            }

            var idsConHijos = await _obtenerIdsLugaresIncluyendoHijosCasoDeUso.EjecutarAsync(
                idLugar,
                idTenant,
                cancellationToken);

            idsLugaresExpandidos.UnionWith(idsConHijos);
        }

        if (idsLugaresExpandidos.Count == 0)
        {
            return new FiltrarUsuariosPorCompaniaYZonificacionResponse(Usuarios: Array.Empty<UsuarioJerarquiaItemResponse>());
        }

        var listaExpandida = idsLugaresExpandidos.ToList();
        var usuarios = await _usuarioRepositorio.ObtenerPorLugaresAsync(
            idTenant,
            listaExpandida,
            cancellationToken);

        var usuariosRespuesta = usuarios
            .DistinctBy(u => u.IdUsuario)
            .Select(u => new UsuarioJerarquiaItemResponse(
                IdUsuario: u.IdUsuario.ToString(),
                IdAffinity: u.IdAffinity ?? 0,
                Nombres: u.Nombre ?? string.Empty,
                Apellidos: u.Apellido ?? string.Empty))
            .ToList();

        return new FiltrarUsuariosPorCompaniaYZonificacionResponse(Usuarios: usuariosRespuesta);
    }
}
