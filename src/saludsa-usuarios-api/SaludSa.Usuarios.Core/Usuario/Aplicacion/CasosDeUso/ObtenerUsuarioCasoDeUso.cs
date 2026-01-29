using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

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
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly JerarquiaHelper _jerarquiaHelper;

    public ObtenerUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario,
        JerarquiaHelper jerarquiaHelper)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _usuarioZonaRepositorio = usuarioZonaRepositorio;
        _usuarioLugarRepositorio = usuarioLugarRepositorio;
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
        _lugarRepositorio = lugarRepositorio;
        _servicioPerfilUsuario = servicioPerfilUsuario;
        _jerarquiaHelper = jerarquiaHelper;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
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
            zonaJerarquia = await _jerarquiaHelper.ConstruirJerarquiaZonaHaciaArribaAsync(usuarioZona.IdZona, cancellationToken);
        }

        // Obtener lugares asignados al usuario y construir jerarquías desde la raíz hacia la hoja
        var lugaresJerarquia = new List<LugarJerarquiaDto>();
        var usuarioLugares = await _usuarioLugarRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        var lugaresActivos = usuarioLugares.Where(ul => ul.Activo).ToList();
        
        foreach (var usuarioLugar in lugaresActivos)
        {
            var lugarJerarquia = await _jerarquiaHelper.ConstruirJerarquiaLugarDesdeRaizAsync(usuarioLugar.IdLugar, usuarioLugar.FechaCreacion, cancellationToken);
            if (lugarJerarquia != null)
            {
                lugaresJerarquia.Add(lugarJerarquia);
            }
        }

        // Obtener el ID del perfil activo del usuario
        var idPerfil = await _servicioPerfilUsuario.ObtenerIdPerfilAsync(idUsuario, cancellationToken);

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            usuario.Correo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Documento,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            idPerfil,
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            zonaJerarquia,
            lugaresJerarquia,
            usuario.TipoIdentificacion,
            usuario.CodigoIdentificacion,
            usuario.IdAffinity
        );
    }

}
