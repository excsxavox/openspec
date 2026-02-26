using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener la jerarquía de lugares de un tenant (relación de negocio) usando el patrón Composite
/// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
/// </summary>
public class ObtenerJerarquiaLugaresCasoDeUso : IObtenerJerarquiaLugaresCasoDeUso
{
    private readonly IServicioJerarquiaLugar _servicioJerarquiaLugar;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;
    private readonly IObtenerJerarquiaZonasCasoDeUso _obtenerJerarquiaZonasCasoDeUso;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;

    /// <summary>
    /// Constructor del caso de uso para obtener jerarquía de lugares
    /// </summary>
    public ObtenerJerarquiaLugaresCasoDeUso(
        IServicioJerarquiaLugar servicioJerarquiaLugar,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio,
        IObtenerJerarquiaZonasCasoDeUso obtenerJerarquiaZonasCasoDeUso,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio)
    {
        _servicioJerarquiaLugar = servicioJerarquiaLugar ?? throw new ArgumentNullException(nameof(servicioJerarquiaLugar));
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
        _obtenerJerarquiaZonasCasoDeUso = obtenerJerarquiaZonasCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerJerarquiaZonasCasoDeUso));
        _usuarioLugarRepositorio = usuarioLugarRepositorio ?? throw new ArgumentNullException(nameof(usuarioLugarRepositorio));
        _usuarioZonaRepositorio = usuarioZonaRepositorio ?? throw new ArgumentNullException(nameof(usuarioZonaRepositorio));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _lugarRepositorio = lugarRepositorio ?? throw new ArgumentNullException(nameof(lugarRepositorio));
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener la jerarquía de lugares de un tenant.
    /// Si idUsuario tiene valor, solo se devuelven los lugares del usuario (UsuarioLugar) y sus hijos.
    /// </summary>
    /// <param name="idCompania">ID del tenant (IdTenant de CompaniaNegocio)</param>
    /// <param name="idUsuario">Opcional: si tiene valor, se filtra a solo mi lugar y sus hijos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con la jerarquía de lugares y zonas</returns>
    /// <exception cref="ArgumentException">Si el ID del tenant es inválido</exception>
    /// <exception cref="EntidadNoEncontradaException">Si no se encuentran lugares para la compañía</exception>
    public async Task<JerarquiaLugaresRespuesta> EjecutarAsync(
        Guid idCompania,
        Guid? idUsuario = null,
        CancellationToken cancellationToken = default)
    {
        if (idCompania == Guid.Empty)
        {
            throw new ArgumentException("El ID del tenant (IdTenant) es requerido", nameof(idCompania));
        }

        try
        {
            var lugaresDto = idUsuario.HasValue && idUsuario.Value != Guid.Empty
                ? await ObtenerLugaresFiltradosPorUsuarioAsync(idUsuario.Value, cancellationToken)
                : await ObtenerJerarquiaCompletaCompaniaAsync(idCompania, cancellationToken);

            var jerarquiaZonasRespuesta = await _obtenerJerarquiaZonasCasoDeUso.EjecutarAsync(idCompania, cancellationToken);
            var companiaNegocio = await _companiaNegocioRepositorio.ObtenerPorIdAsync(idCompania, cancellationToken);
            var idAffinity = companiaNegocio?.IdAffinity;

            return new JerarquiaLugaresRespuesta(
                IdCompania: idCompania,
                IdAffinity: idAffinity,
                Lugares: lugaresDto,
                Zonas: jerarquiaZonasRespuesta.Zonas
            );
        }
        catch (InvalidOperationException)
        {
            throw new EntidadNoEncontradaException("Lugares", $"No se encontraron lugares para la compañía {idCompania}");
        }
    }

    /// <summary>
    /// Obtiene la jerarquía de lugares filtrada por el usuario (sus lugares y zonificación).
    /// </summary>
    private async Task<List<JerarquiaLugarDto>> ObtenerLugaresFiltradosPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken)
    {
        var usuarioLugares = await _usuarioLugarRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        if (usuarioLugares == null || usuarioLugares.Count == 0)
            return new List<JerarquiaLugarDto>();

        var idsZonasVisibles = await ObtenerIdsZonasVisiblesUsuarioAsync(idUsuario, cancellationToken);
        var idsLugares = usuarioLugares.Select(ul => ul.IdLugar).ToList();
        var lista = new List<JerarquiaLugarDto>();

        foreach (var idLugar in idsLugares)
        {
            var lugar = await _lugarRepositorio.ObtenerPorIdAsync(idLugar, cancellationToken);
            if (lugar == null)
                continue;
            if (idsZonasVisibles != null && idsZonasVisibles.Count > 0 && !idsZonasVisibles.Contains(lugar.IdZona))
                continue;
            var componente = await _servicioJerarquiaLugar.ConstruirJerarquiaDesdeLugarAsync(idLugar, cancellationToken);
            lista.Add(MapearComponenteADto(componente));
        }

        return lista;
    }

    /// <summary>
    /// Obtiene la jerarquía completa de lugares de la compañía.
    /// </summary>
    private async Task<List<JerarquiaLugarDto>> ObtenerJerarquiaCompletaCompaniaAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        var componentesLugar = await _servicioJerarquiaLugar.ConstruirJerarquiaPorCompaniaAsync(idCompania, cancellationToken);
        return componentesLugar.Select(c => MapearComponenteADto(c)).ToList();
    }

    /// <summary>
    /// Obtiene los IDs de zonas que el usuario puede ver (su zona + zonas hijas en la jerarquía).
    /// Si no tiene UsuarioZona, devuelve lista vacía.
    /// </summary>
    private async Task<HashSet<Guid>> ObtenerIdsZonasVisiblesUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken)
    {
        var usuarioZona = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        if (usuarioZona == null)
            return new HashSet<Guid>();

        var ids = new HashSet<Guid> { usuarioZona.IdZona };
        await AgregarIdsZonasDescendientesAsync(usuarioZona.IdZona, ids, cancellationToken);
        return ids;
    }

    private async Task AgregarIdsZonasDescendientesAsync(Guid idZonaPadre, HashSet<Guid> acumulado, CancellationToken cancellationToken)
    {
        var hijos = await _jerarquiaZonaRepositorio.ObtenerHijosAsync(idZonaPadre, cancellationToken);
        if (hijos == null || hijos.Count == 0)
            return;
        acumulado.UnionWith(hijos.Select(h => h.IdZona));
        foreach (var h in hijos)
        {
            await AgregarIdsZonasDescendientesAsync(h.IdZona, acumulado, cancellationToken);
        }
    }

    private static JerarquiaLugarDto MapearComponenteADto(ILugarComponente componente)
    {
        var hijos = new List<JerarquiaLugarDto>();

        // Si es un composite, mapear los hijos recursivamente
        if (componente is LugarComposite composite)
        {
            hijos = composite.ObtenerHijos()
                .Select(hijo => MapearComponenteADto(hijo))
                .ToList();
        }

        return new JerarquiaLugarDto(
            IdLugar: componente.IdLugar,
            IdCompania: componente.IdCompania,
            IdZona: componente.IdZona,
            IdLugarPadre: componente.IdLugarPadre,
            CodigoLugar: componente.CodigoLugar,
            NombreLugar: componente.NombreLugar,
            Activo: componente.Activo,
            IdAffinity: componente.IdAffinity,
            Hijos: hijos.Count > 0 ? hijos : null // null si no tiene hijos para mantener el JSON limpio
        );
    }
}

