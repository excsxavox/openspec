using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un usuario por su ID
/// </summary>
public class ObtenerUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly ILogger<ObtenerUsuarioCasoDeUso> _logger;

    public ObtenerUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        IServicioEncriptacion servicioEncriptacion,
        ILogger<ObtenerUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _usuarioZonaRepositorio = usuarioZonaRepositorio;
        _usuarioLugarRepositorio = usuarioLugarRepositorio;
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
        _lugarRepositorio = lugarRepositorio;
        _servicioEncriptacion = servicioEncriptacion;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Obteniendo usuario con ID: {IdUsuario}", idUsuario);

        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);

        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(idUsuario);
        }

        // Obtener zona asignada al usuario y construir jerarquía hacia arriba
        ZonaJerarquiaDto? zonaJerarquia = null;
        var usuarioZona = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        if (usuarioZona != null && usuarioZona.Activo)
        {
            zonaJerarquia = await ConstruirJerarquiaZonaHaciaArribaAsync(usuarioZona.IdZona, cancellationToken);
        }

        // Obtener lugares asignados al usuario y construir jerarquías hacia arriba
        var lugaresJerarquia = new List<LugarJerarquiaDto>();
        var usuarioLugares = await _usuarioLugarRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        var lugaresActivos = usuarioLugares.Where(ul => ul.Activo).ToList();
        
        foreach (var usuarioLugar in lugaresActivos)
        {
            var lugarJerarquia = await ConstruirJerarquiaLugarHaciaArribaAsync(usuarioLugar.IdLugar, cancellationToken);
            if (lugarJerarquia != null)
            {
                lugaresJerarquia.Add(lugarJerarquia);
            }
        }

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            usuario.Correo,
            usuario.HashCorreo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            zonaJerarquia,
            lugaresJerarquia
        );
    }

    /// <summary>
    /// Construye la jerarquía de zona hacia arriba desde la hoja hasta la raíz
    /// </summary>
    private async Task<ZonaJerarquiaDto?> ConstruirJerarquiaZonaHaciaArribaAsync(
        Guid idZona,
        CancellationToken cancellationToken)
    {
        var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(idZona, cancellationToken);
        
        if (zona == null || !zona.Activo)
        {
            return null;
        }

        var dto = new ZonaJerarquiaDto(
            IdZona: zona.IdZona,
            TipoZona: zona.TipoZona,
            NombreZona: zona.NombreZona,
            RutaZona: zona.RutaZona,
            Nivel: zona.Nivel,
            ZonaPadre: null
        );

        // Si tiene padre, construir recursivamente hacia arriba
        if (zona.IdZonaPadre.HasValue)
        {
            dto = dto with { ZonaPadre = await ConstruirJerarquiaZonaHaciaArribaAsync(zona.IdZonaPadre.Value, cancellationToken) };
        }

        return dto;
    }

    /// <summary>
    /// Construye la jerarquía de lugar hacia arriba desde la hoja hasta la raíz
    /// </summary>
    private async Task<LugarJerarquiaDto?> ConstruirJerarquiaLugarHaciaArribaAsync(
        Guid idLugar,
        CancellationToken cancellationToken)
    {
        var lugar = await _lugarRepositorio.ObtenerPorIdAsync(idLugar, cancellationToken);
        
        if (lugar == null || !lugar.Activo)
        {
            return null;
        }

        var dto = new LugarJerarquiaDto(
            IdLugar: lugar.IdLugar,
            IdZona: lugar.IdZona,
            CodigoLugar: lugar.CodigoLugar,
            NombreLugar: lugar.NombreLugar,
            LugarPadre: null
        );

        // Si tiene padre, construir recursivamente hacia arriba
        if (lugar.IdLugarPadre.HasValue)
        {
            dto = dto with { LugarPadre = await ConstruirJerarquiaLugarHaciaArribaAsync(lugar.IdLugarPadre.Value, cancellationToken) };
        }

        return dto;
    }
}
