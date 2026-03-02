using System.Linq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el contexto de zona del usuario (jerarquía para filtrado de ventas).
/// La zona se obtiene desde el lugar activo del usuario (UsuarioLugares Activo=1); se usa la zona de mayor Nivel (más profunda).
/// Si el usuario tiene el rol que oculta la empresa en el header, se devuelve IgnorarZonificacion = true.
/// </summary>
public class ObtenerContextoZonaUsuarioCasoDeUso : IObtenerContextoZonaUsuarioCasoDeUso
{
    private const string RolQueIgnoraZonificacion = "Administrador de Servicios";

    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;

    public ObtenerContextoZonaUsuarioCasoDeUso(
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        IUsuarioRepositorio usuarioRepositorio,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        ILugarRepositorio lugarRepositorio)
    {
        _usuarioZonaRepositorio = usuarioZonaRepositorio ?? throw new ArgumentNullException(nameof(usuarioZonaRepositorio));
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
        _companiaNegocioRepositorio = companiaNegocioRepositorio ?? throw new ArgumentNullException(nameof(companiaNegocioRepositorio));
        _usuarioLugarRepositorio = usuarioLugarRepositorio ?? throw new ArgumentNullException(nameof(usuarioLugarRepositorio));
        _lugarRepositorio = lugarRepositorio ?? throw new ArgumentNullException(nameof(lugarRepositorio));
    }

    /// <inheritdoc />
    public async Task<ContextoZonaUsuarioDto> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[ContextoZona] EjecutarAsync idUsuario={idUsuario}");
        var ignorarZonificacion = await ObtenerIgnorarZonificacionAsync(idUsuario, cancellationToken);

        if (idUsuario == Guid.Empty)
        {
            return CrearContextoVacio(ignorarZonificacion);
        }

        var (idZona, esUltimoNivel) = await ObtenerZonaUltimoNivelDesdeLugaresActivosAsync(idUsuario, cancellationToken);
        Console.WriteLine($"[ContextoZona] EjecutarAsync resultado idZona={idZona}, esUltimoNivel={esUltimoNivel}");
        if (!idZona.HasValue)
        {
            return CrearContextoVacio(ignorarZonificacion);
        }

        var idsZonasVisibles = await ConstruirIdsZonasVisiblesAsync(idZona.Value, esUltimoNivel, cancellationToken);
        var idsLugaresVisibles = esUltimoNivel
            ? null
            : await ObtenerIdsLugaresVisiblesSegunMiLugarYZonificacionAsync(idUsuario, cancellationToken);

        return new ContextoZonaUsuarioDto(idZona.Value, esUltimoNivel, idsZonasVisibles, ignorarZonificacion, idsLugaresVisibles);
    }

    /// <summary>
    /// Obtiene la zona de último nivel del usuario a partir únicamente de sus UsuarioLugar con Activo=1.
    /// Se considera "último nivel" la zona con mayor Nivel (más profunda en la jerarquía) entre los lugares activos.
    /// </summary>
    private async Task<(Guid? idZona, bool esUltimoNivel)> ObtenerZonaUltimoNivelDesdeLugaresActivosAsync(
        Guid idUsuario,
        CancellationToken cancellationToken)
    {
        var lugaresActivos = await _usuarioLugarRepositorio.ObtenerPorUsuarioSoloActivosAsync(idUsuario, cancellationToken);
        Console.WriteLine($"[ContextoZona] idUsuario={idUsuario}, lugaresActivos count={lugaresActivos?.Count ?? 0}");

        if (lugaresActivos == null || lugaresActivos.Count == 0)
        {
            Console.WriteLine("[ContextoZona] Sin lugares activos, retorno (null, true)");
            return (null, true);
        }

        Guid? idZonaSeleccionada = null;
        int nivelMaximo = -1;

        foreach (var usuarioLugar in lugaresActivos)
        {
            var lugar = await _lugarRepositorio.ObtenerPorIdAsync(usuarioLugar.IdLugar, cancellationToken);
            Console.WriteLine($"[ContextoZona] UsuarioLugar IdLugar={usuarioLugar.IdLugar}, Lugar={(lugar != null ? "OK" : "NULL")}, Lugar.IdZona={(lugar?.IdZona ?? Guid.Empty)}");

            if (lugar == null)
            {
                continue;
            }

            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(lugar.IdZona, cancellationToken);
            Console.WriteLine($"[ContextoZona] Zona IdZona={lugar.IdZona}, Zona={(zona != null ? "OK" : "NULL")}, Nivel={zona?.Nivel ?? -1}, Activo={zona?.Activo}");

            if (zona == null || !zona.Activo)
            {
                Console.WriteLine("[ContextoZona] Zona null o inactiva, skip");
                continue;
            }

            if (zona.Nivel > nivelMaximo)
            {
                nivelMaximo = zona.Nivel;
                idZonaSeleccionada = lugar.IdZona;
                Console.WriteLine($"[ContextoZona] Nueva zona seleccionada: IdZona={lugar.IdZona}, Nivel={zona.Nivel} (nivelMaximo={nivelMaximo})");
            }
            else
            {
                Console.WriteLine($"[ContextoZona] Zona no supera nivelMaximo: Nivel={zona.Nivel}, nivelMaximo={nivelMaximo}, no se actualiza");
            }
        }

        Console.WriteLine($"[ContextoZona] Resultado: idZonaSeleccionada={idZonaSeleccionada}, nivelMaximo={nivelMaximo}");

        if (!idZonaSeleccionada.HasValue)
        {
            Console.WriteLine("[ContextoZona] idZonaSeleccionada null, retorno (null, true)");
            return (null, true);
        }

        var hijos = await _jerarquiaZonaRepositorio.ObtenerHijosAsync(idZonaSeleccionada.Value, cancellationToken);
        var esUltimoNivel = hijos == null || hijos.Count == 0;
        Console.WriteLine($"[ContextoZona] Hijos de {idZonaSeleccionada}: count={hijos?.Count ?? 0}, esUltimoNivel={esUltimoNivel}");
        return (idZonaSeleccionada, esUltimoNivel);
    }

    /// <summary>
    /// Construye la lista de IDs de zonas visibles: solo la zona si es último nivel, o zona + descendientes.
    /// </summary>
    private async Task<IReadOnlyList<Guid>> ConstruirIdsZonasVisiblesAsync(
        Guid idZona,
        bool esUltimoNivel,
        CancellationToken cancellationToken)
    {
        if (esUltimoNivel)
        {
            return new List<Guid> { idZona };
        }

        var idsVisibles = new List<Guid> { idZona };
        await AgregarIdsZonasDescendientesAsync(idZona, idsVisibles, cancellationToken);
        return idsVisibles;
    }

    private static ContextoZonaUsuarioDto CrearContextoVacio(bool ignorarZonificacion)
    {
        return new ContextoZonaUsuarioDto(Guid.Empty, true, Array.Empty<Guid>(), ignorarZonificacion, IdsLugaresVisibles: null);
    }

    /// <summary>
    /// Obtiene los IDs de lugares que el usuario puede consultar: únicamente sus lugares (UsuarioLugar) y sus hijos por IdLugarPadre.
    /// No se cruza con la zonificación para evitar incluir "todas las del nivel inferior"; solo mi lugar y sus sucursales hijas.
    /// </summary>
    private async Task<IReadOnlyList<Guid>> ObtenerIdsLugaresVisiblesSegunMiLugarYZonificacionAsync(
        Guid idUsuario,
        CancellationToken cancellationToken)
    {
        var usuarioLugares = await _usuarioLugarRepositorio.ObtenerPorUsuarioSoloActivosAsync(idUsuario, cancellationToken);
        // Sin UsuarioLugar activo no se puede restringir a "mi lugar": se devuelve lista vacía
        if (usuarioLugares == null || usuarioLugares.Count == 0)
        {
            return new List<Guid>();
        }

        var idsMisLugaresYHijos = new HashSet<Guid>(usuarioLugares.Select(ul => ul.IdLugar));
        foreach (var ul in usuarioLugares)
        {
            await AgregarIdsLugaresDescendientesAsync(ul.IdLugar, idsMisLugaresYHijos, cancellationToken);
        }

        // Solo mi lugar y sus hijas (por IdLugarPadre), sin añadir otros lugares del nivel inferior de la zona
        return idsMisLugaresYHijos.ToList();
    }

    /// <summary>
    /// Agrega recursivamente los IDs de todos los lugares hijos (por IdLugarPadre) al conjunto.
    /// </summary>
    private async Task AgregarIdsLugaresDescendientesAsync(
        Guid idLugarPadre,
        HashSet<Guid> acumulado,
        CancellationToken cancellationToken)
    {
        var hijos = await _lugarRepositorio.ObtenerHijosAsync(idLugarPadre, cancellationToken);
        if (hijos == null || hijos.Count == 0)
        {
            return;
        }

        acumulado.UnionWith(hijos.Select(hijo => hijo.IdLugar));
        foreach (var hijo in hijos)
        {
            await AgregarIdsLugaresDescendientesAsync(hijo.IdLugar, acumulado, cancellationToken);
        }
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
