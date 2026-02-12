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

    /// <summary>
    /// Constructor del caso de uso para obtener usuario por ID
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio para acceso a usuarios</param>
    /// <param name="usuarioZonaRepositorio">Repositorio para acceso a relaciones usuario-zona</param>
    /// <param name="usuarioLugarRepositorio">Repositorio para acceso a relaciones usuario-lugar</param>
    /// <param name="jerarquiaZonaRepositorio">Repositorio para acceso a jerarquía de zonas</param>
    /// <param name="lugarRepositorio">Repositorio para acceso a lugares</param>
    /// <param name="servicioPerfilUsuario">Servicio para obtener información de perfiles de usuarios</param>
    /// <param name="jerarquiaHelper">Helper para construcción de jerarquías</param>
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

    /// <summary>
    /// Ejecuta el caso de uso para obtener un usuario por su ID con toda su información
    /// </summary>
    /// <param name="idUsuario">ID del usuario a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con la información completa del usuario</returns>
    /// <exception cref="UsuarioNoEncontradoException">Si el usuario no existe</exception>
    public async Task<UsuarioRespuesta> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);

        if (usuario == null)
        {
            throw new UsuarioNoEncontradoException(idUsuario);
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
            usuario.NombreUsuario,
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
