using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un usuario por correo (usado por Autenticación)
/// </summary>
public class ObtenerPorCorreoCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly ILogger<ObtenerPorCorreoCasoDeUso> _logger;

    public ObtenerPorCorreoCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioEncriptacion servicioEncriptacion,
        ILogger<ObtenerPorCorreoCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioEncriptacion = servicioEncriptacion;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        ObtenerPorCorreoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Buscando usuario por correo");

        var correo = solicitud.Correo.Trim();

        var usuario = await _usuarioRepositorio.ObtenerPorCorreoAsync(
            correo, 
            cancellationToken);

        if (usuario == null)
        {
            _logger.LogWarning("Usuario no encontrado con correo: {Correo}", correo);
            throw new UsuarioNoEncontradoExcepcion(correo);
        }

        if (!usuario.Activo)
        {
            _logger.LogWarning("Usuario encontrado pero está inactivo: {IdUsuario}", usuario.IdUsuario);
            throw new ValidacionDominioExcepcion("El usuario no está activo");
        }

        _logger.LogInformation("Usuario encontrado: {IdUsuario}", usuario.IdUsuario);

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
            IdPerfil: null, // No se obtiene perfil en este caso de uso (usado por autenticación)
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            ZonaJerarquia: null, // No se construye jerarquía en este caso de uso (usado por autenticación)
            Lugares: new List<LugarJerarquiaDto>() // No se construyen lugares en este caso de uso
        );
    }
}
