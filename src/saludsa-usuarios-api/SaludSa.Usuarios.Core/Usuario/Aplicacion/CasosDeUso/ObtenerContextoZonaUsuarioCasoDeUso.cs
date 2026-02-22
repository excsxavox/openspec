using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el contexto de zona del usuario (jerarquía para filtrado de ventas).
/// Determina si el usuario está en el último nivel (solo ve sus ventas) o puede ver ventas de su zona y subzonas.
/// </summary>
public class ObtenerContextoZonaUsuarioCasoDeUso
{
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILogger<ObtenerContextoZonaUsuarioCasoDeUso> _logger;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    public ObtenerContextoZonaUsuarioCasoDeUso(
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILogger<ObtenerContextoZonaUsuarioCasoDeUso> logger)
    {
        _usuarioZonaRepositorio = usuarioZonaRepositorio ?? throw new ArgumentNullException(nameof(usuarioZonaRepositorio));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Obtiene el contexto de zona del usuario: id_zona, es_ultimo_nivel e ids_zonas_visibles (zona + hijas recursivas).
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contexto con IdZona (Empty si no tiene), EsUltimoNivel e IdsZonasVisibles</returns>
    public async Task<ContextoZonaUsuarioDto> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        if (idUsuario == Guid.Empty)
        {
            return new ContextoZonaUsuarioDto(Guid.Empty, true, Array.Empty<Guid>());
        }

        var usuarioZona = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        if (usuarioZona == null)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Usuario {IdUsuario} no tiene zona asignada; se considera último nivel", idUsuario);
            }
            return new ContextoZonaUsuarioDto(Guid.Empty, true, Array.Empty<Guid>());
        }

        var idZona = usuarioZona.IdZona;
        var hijos = await _jerarquiaZonaRepositorio.ObtenerHijosAsync(idZona, cancellationToken);
        var esUltimoNivel = hijos == null || hijos.Count == 0;

        if (esUltimoNivel)
        {
            return new ContextoZonaUsuarioDto(idZona, true, new List<Guid> { idZona });
        }

        var idsVisibles = new List<Guid> { idZona };
        await AgregarIdsZonasDescendientesAsync(idZona, idsVisibles, cancellationToken);

        return new ContextoZonaUsuarioDto(idZona, false, idsVisibles);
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
