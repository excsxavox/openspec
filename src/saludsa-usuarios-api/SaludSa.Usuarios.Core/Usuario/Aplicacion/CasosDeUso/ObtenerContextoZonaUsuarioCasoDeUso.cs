using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el contexto de zona del usuario (jerarquía para filtrado de ventas).
/// Determina si el usuario está en el último nivel (solo ve sus ventas) o puede ver ventas de su zona y subzonas.
/// Si el usuario tiene el rol que oculta la empresa en el header, se devuelve IgnorarZonificacion = true para mostrar todas las ventas.
/// </summary>
public class ObtenerContextoZonaUsuarioCasoDeUso : IObtenerContextoZonaUsuarioCasoDeUso
{
    /// <summary>
    /// Nombre del rol que oculta la empresa en el header y debe ignorar el filtro de zonificación en Ventas Pendientes/Realizadas.
    /// </summary>
    private const string RolQueIgnoraZonificacion = "Administrador de Servicios";

    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    public ObtenerContextoZonaUsuarioCasoDeUso(
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        IUsuarioRepositorio usuarioRepositorio,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio)
    {
        _usuarioZonaRepositorio = usuarioZonaRepositorio ?? throw new ArgumentNullException(nameof(usuarioZonaRepositorio));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
    }

    /// <summary>
    /// Obtiene el contexto de zona del usuario: id_zona, es_ultimo_nivel, ids_zonas_visibles e ignorar_zonificacion.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contexto con IdZona (Empty si no tiene), EsUltimoNivel, IdsZonasVisibles e IgnorarZonificacion</returns>
    public async Task<ContextoZonaUsuarioDto> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        var ignorarZonificacion = await ObtenerIgnorarZonificacionAsync(idUsuario, cancellationToken);

        if (idUsuario == Guid.Empty)
        {
            return new ContextoZonaUsuarioDto(Guid.Empty, true, Array.Empty<Guid>(), ignorarZonificacion);
        }

        var usuarioZona = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        if (usuarioZona == null)
        {
            return new ContextoZonaUsuarioDto(Guid.Empty, true, Array.Empty<Guid>(), ignorarZonificacion);
        }

        var idZona = usuarioZona.IdZona;
        var hijos = await _jerarquiaZonaRepositorio.ObtenerHijosAsync(idZona, cancellationToken);
        var esUltimoNivel = hijos == null || hijos.Count == 0;

        if (esUltimoNivel)
        {
            return new ContextoZonaUsuarioDto(idZona, true, new List<Guid> { idZona }, ignorarZonificacion);
        }

        var idsVisibles = new List<Guid> { idZona };
        await AgregarIdsZonasDescendientesAsync(idZona, idsVisibles, cancellationToken);

        return new ContextoZonaUsuarioDto(idZona, false, idsVisibles, ignorarZonificacion);
    }

    /// <summary>
    /// Determina si se debe ignorar el filtro de zonificación (mismo rol que oculta la empresa en el header).
    /// </summary>
    private async Task<bool> ObtenerIgnorarZonificacionAsync(Guid idUsuario, CancellationToken cancellationToken)
    {
        if (idUsuario == Guid.Empty)
        {
            return false;
        }

        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);
        if (usuario == null)
        {
            return false;
        }

        var negocio = await _companiaNegocioRepositorio.ObtenerPorIdAsync(usuario.IdCompania, cancellationToken);
        if (negocio == null || string.IsNullOrWhiteSpace(negocio.NombreRol))
        {
            return false;
        }

        return string.Equals(negocio.NombreRol.Trim(), RolQueIgnoraZonificacion, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Agrega recursivamente los IDs de todas las zonas hijas a la lista.
    /// </summary>
    private async Task AgregarIdsZonasDescendientesAsync(
        Guid idZonaPadre,
        List<Guid> acumulado,
        CancellationToken cancellationToken)
    {
        var hijos = await _jerarquiaZonaRepositorio.ObtenerHijosAsync(idZonaPadre, cancellationToken);
        if (hijos == null || hijos.Count == 0)
        {
            return;
        }

        var idsHijos = hijos.Select(hijo => hijo.IdZona).ToList();
        acumulado.AddRange(idsHijos);
        foreach (var idHijo in idsHijos)
        {
            await AgregarIdsZonasDescendientesAsync(idHijo, acumulado, cancellationToken);
        }
    }
}
