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

    /// <summary>Código ROL_COMPANIA para Administrador de Servicios (catálogo maestro-detalles).</summary>
    private const string CodigoRolAdministradorServicios = "1";

    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;

    public ObtenerContextoZonaUsuarioCasoDeUso(
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        IUsuarioRepositorio usuarioRepositorio,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        ILugarRepositorio lugarRepositorio)
    {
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
        var ignorarZonificacion = await ObtenerIgnorarZonificacionAsync(idUsuario, cancellationToken);
        IReadOnlyList<Guid>? idsTenantsVentasJerarquia = null;
        if (ignorarZonificacion)
        {
            idsTenantsVentasJerarquia = await ObtenerIdsTenantsVentasJerarquiaAsync(idUsuario, cancellationToken);
        }

        if (idUsuario == Guid.Empty)
        {
            return CrearContextoVacio(ignorarZonificacion, idsTenantsVentasJerarquia);
        }

        var (idZona, esUltimoNivel) = await ObtenerZonaUltimoNivelDesdeLugaresActivosAsync(idUsuario, cancellationToken);
        if (!idZona.HasValue)
        {
            return CrearContextoVacio(ignorarZonificacion, idsTenantsVentasJerarquia);
        }

        var idsZonasVisibles = await ConstruirIdsZonasVisiblesAsync(idZona.Value, esUltimoNivel, cancellationToken);
        var idsLugaresVisibles = esUltimoNivel
            ? null
            : await ObtenerIdsLugaresVisiblesSegunMiLugarYZonificacionAsync(idUsuario, cancellationToken);

        return new ContextoZonaUsuarioDto(
            idZona.Value,
            esUltimoNivel,
            idsZonasVisibles,
            ignorarZonificacion,
            idsLugaresVisibles,
            idsTenantsVentasJerarquia);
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

        if (lugaresActivos == null || lugaresActivos.Count == 0)
        {
            return (null, true);
        }

        Guid? idZonaSeleccionada = null;
        int nivelMaximo = -1;

        foreach (var usuarioLugar in lugaresActivos)
        {
            var lugar = await _lugarRepositorio.ObtenerPorIdAsync(usuarioLugar.IdLugar, cancellationToken);

            if (lugar == null)
            {
                continue;
            }

            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(lugar.IdZona, cancellationToken);

            if (zona == null || !zona.Activo)
            {
                continue;
            }

            if (zona.Nivel > nivelMaximo)
            {
                nivelMaximo = zona.Nivel;
                idZonaSeleccionada = lugar.IdZona;
            }
        }

        if (!idZonaSeleccionada.HasValue)
        {
            return (null, true);
        }

        var hijos = await _jerarquiaZonaRepositorio.ObtenerHijosAsync(idZonaSeleccionada.Value, cancellationToken);
        var esUltimoNivel = hijos == null || hijos.Count == 0;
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

    private static ContextoZonaUsuarioDto CrearContextoVacio(
        bool ignorarZonificacion,
        IReadOnlyList<Guid>? idsTenantsVentasJerarquia = null)
    {
        return new ContextoZonaUsuarioDto(
            Guid.Empty,
            true,
            Array.Empty<Guid>(),
            ignorarZonificacion,
            IdsLugaresVisibles: null,
            idsTenantsVentasJerarquia);
    }

    /// <summary>
    /// IdTenant de negocios hijos (CompaniaNegocios donde IdCompaniaRelacionada = tenant del usuario).
    /// Invocar solo si el usuario ya es Administrador de Servicios (ignorar zonificación).
    /// </summary>
    private async Task<IReadOnlyList<Guid>> ObtenerIdsTenantsVentasJerarquiaAsync(
        Guid idUsuario,
        CancellationToken cancellationToken)
    {
        if (idUsuario == Guid.Empty)
        {
            return Array.Empty<Guid>();
        }

        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);
        if (usuario == null)
        {
            return Array.Empty<Guid>();
        }

        var hijos = await _companiaNegocioRepositorio.ObtenerPorCompaniaRelacionadaAsync(usuario.IdCompania, cancellationToken);
        return hijos
            .Select(n => n.IdTenant)
            .Distinct()
            .ToList();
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
        if (negocio == null)
        {
            return false;
        }

        var porCodigo = !string.IsNullOrWhiteSpace(negocio.CodigoRol) &&
            string.Equals(negocio.CodigoRol.Trim(), CodigoRolAdministradorServicios, StringComparison.OrdinalIgnoreCase);
        var porNombre = !string.IsNullOrWhiteSpace(negocio.NombreRol) &&
            string.Equals(negocio.NombreRol.Trim(), RolQueIgnoraZonificacion, StringComparison.OrdinalIgnoreCase);
        return porCodigo || porNombre;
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
